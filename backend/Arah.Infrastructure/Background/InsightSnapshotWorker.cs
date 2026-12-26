using Arah.Application.Interfaces;
using Arah.Application.Services.Insights;
using Arah.Domain.Territories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Background;

/// <summary>Atualiza o retrato do mês da Visão de cada território ativo (FASE67), duas vezes por dia.</summary>
public sealed class InsightSnapshotWorker : BackgroundService, IRecurringJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InsightSnapshotWorker> _logger;

    public InsightSnapshotWorker(IServiceScopeFactory scopeFactory, ILogger<InsightSnapshotWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "insight-snapshots";

    /// <inheritdoc />
    public TimeSpan Interval => TimeSpan.FromHours(12);

    /// <inheritdoc />
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Territory> territories;
        using (var scope = _scopeFactory.CreateScope())
        {
            territories = await scope.ServiceProvider.GetRequiredService<ITerritoryRepository>()
                .ListByStatusAsync(TerritoryStatus.Active, cancellationToken);
        }

        foreach (var territory in territories)
        {
            try
            {
                // Um escopo por território: uma falha não contamina os próximos.
                using var scope = _scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<TerritoryInsightsService>()
                    .RecordSnapshotAsync(territory.Id, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Insight snapshot failed for territory {TerritoryId}", territory.Id);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in InsightSnapshotWorker");
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }
}
