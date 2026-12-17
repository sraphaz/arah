using Arah.Application.Services.Intelligence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Background;

/// <summary>
/// Rotina da inteligência territorial: a cada <see cref="IntelligenceOptions.IngestMinutes"/> confere a
/// saúde dos provedores ligados e busca sinais (respeitando cota e desligamento de emergência).
/// Com <c>Intelligence:Enabled=false</c> (padrão) não faz nada.
/// </summary>
public sealed class IntelligenceIngestionWorker : BackgroundService, IRecurringJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IntelligenceOptions _options;
    private readonly ILogger<IntelligenceIngestionWorker> _logger;

    public IntelligenceIngestionWorker(IServiceScopeFactory scopeFactory, IntelligenceOptions options, ILogger<IntelligenceIngestionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "intelligence-ingest";

    /// <inheritdoc />
    public TimeSpan Interval => TimeSpan.FromMinutes(Math.Max(1, _options.IngestMinutes));

    /// <inheritdoc />
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled) return;
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<SignalIngestionService>();
        var now = DateTime.UtcNow;
        await service.ProbeHealthAsync(now, cancellationToken);
        foreach (var r in await service.IngestAllAsync(now, cancellationToken))
        {
            if (r.Outcome == IngestOutcome.Disabled) continue;
            _logger.LogInformation(
                "Inteligência {Provider}: {Outcome}, {Fetched} recebidos, {Stored} novos, {Dup} repetidos, {Rejected} descartados, cota {Used}/{Limit}",
                r.ProviderKey, r.Outcome, r.Fetched, r.Stored, r.Duplicates, r.Rejected, r.QuotaUsed, r.QuotaLimit);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled) return;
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
                _logger.LogError(ex, "Error running intelligence ingestion");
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
