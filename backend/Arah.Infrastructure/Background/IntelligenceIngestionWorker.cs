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
        // Validade e prazo da fila da curadoria (TI-2) antes de buscar sinais novos.
        var sweep = await scope.ServiceProvider.GetRequiredService<SignalReviewSweepService>().SweepAsync(cancellationToken);
        if (sweep.Expired > 0 || sweep.Overdue > 0 || sweep.AlertsEnded > 0 || sweep.PublicationsResumed > 0)
            _logger.LogInformation("Inteligência: {Expired} itens vencidos saíram da fila, {Overdue} atrasados, {Ended} alertas encerrados, {Resumed} publicações retomadas",
                sweep.Expired, sweep.Overdue, sweep.AlertsEnded, sweep.PublicationsResumed);
        // Sinais que ficaram sem avaliação concluída (ciclo interrompido) voltam a ser avaliados.
        var reassessed = await scope.ServiceProvider.GetRequiredService<SignalAssessmentService>().AssessPendingAsync(cancellationToken);
        if (reassessed > 0)
            _logger.LogInformation("Inteligência: {Reviews} itens de revisão abertos ao refazer avaliações interrompidas", reassessed);
        var service = scope.ServiceProvider.GetRequiredService<SignalIngestionService>();
        await service.ProbeHealthAsync(cancellationToken);
        foreach (var r in await service.IngestAllAsync(cancellationToken))
        {
            if (r.Outcome == IngestOutcome.Disabled) continue;
            _logger.LogInformation(
                "Inteligência {Provider}: {Outcome}, {Fetched} recebidos, {Stored} novos, {Dup} repetidos, {Rejected} descartados, {Reviews} na fila, cota {Used}/{Limit}",
                r.ProviderKey, r.Outcome, r.Fetched, r.Stored, r.Duplicates, r.Rejected, r.ReviewsOpened, r.QuotaUsed, r.QuotaLimit);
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
