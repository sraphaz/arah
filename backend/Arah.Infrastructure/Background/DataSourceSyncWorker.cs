using Arah.Application.Services.DataSources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Background;

/// <summary>
/// Agendador único das fontes de dados abertos: a cada <see cref="DataSourcesOptions.TickMinutes"/>
/// roda as fontes ligadas e vencidas (território × fonte), poucas por passada. Um território novo
/// é semeado na primeira passada depois de criado.
/// </summary>
public sealed class DataSourceSyncWorker : BackgroundService, IRecurringJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DataSourcesOptions _options;
    private readonly ILogger<DataSourceSyncWorker> _logger;

    public DataSourceSyncWorker(IServiceScopeFactory scopeFactory, DataSourcesOptions options, ILogger<DataSourceSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "data-sources";

    /// <inheritdoc />
    public TimeSpan Interval => TimeSpan.FromMinutes(_options.TickMinutes);

    /// <inheritdoc />
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TerritoryDataSourceService>();
        var ran = await service.RunDueAsync(DateTime.UtcNow, cancellationToken);
        if (ran > 0)
        {
            _logger.LogInformation("Data sources: {Count} territory source runs", ran);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Espera a API subir antes da primeira passada.
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error running territory data sources");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
