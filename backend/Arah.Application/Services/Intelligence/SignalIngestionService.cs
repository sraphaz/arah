using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;
using Microsoft.Extensions.Logging;

namespace Arah.Application.Services.Intelligence;

/// <summary>Como terminou uma ingestão de um provedor.</summary>
public enum IngestOutcome
{
    Done,
    Disabled,
    EmergencyOff,
    QuotaExhausted,
    ProviderFailed,
}

public sealed record IngestResult(
    string ProviderKey,
    IngestOutcome Outcome,
    int Fetched,
    int Stored,
    int Duplicates,
    int Rejected,
    int QuotaUsed,
    int QuotaLimit,
    bool QuotaAlarm,
    int ReviewsOpened = 0)
{
    /// <summary>TI-701: a resposta do provedor saiu do formato combinado nesta busca.</summary>
    public bool ContractDrift { get; init; }
}

/// <summary>
/// Busca sinais nos provedores ligados, normaliza, descarta repetidos e grava. Antes de cada busca
/// confere o desligamento de emergência e reserva a cota do dia numa operação só (nunca passa do
/// teto; alarme a partir de <see cref="IntelligenceOptions.QuotaAlarmRatio"/>). Nada aqui publica: os
/// sinais só ficam guardados para a revisão humana (TI-2).
/// </summary>
public sealed class SignalIngestionService
{
    private readonly IReadOnlyList<ISignalProvider> _providers;
    private readonly IIntelligenceStore _store;
    private readonly IntelligenceOptions _options;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly ILogger<SignalIngestionService>? _logger;
    private readonly Func<DateTime> _clock;
    private readonly SignalAssessmentService? _assessment;

    public SignalIngestionService(
        IEnumerable<ISignalProvider> providers,
        IIntelligenceStore store,
        IntelligenceOptions options,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        ILogger<SignalIngestionService>? logger = null,
        Func<DateTime>? clock = null,
        SignalAssessmentService? assessment = null)
    {
        _assessment = assessment;
        _providers = providers.ToList();
        _store = store;
        _options = options;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>Desligado pela configuração ou pelo botão de emergência gravado.</summary>
    public async Task<bool> IsEmergencyOffAsync(CancellationToken ct) =>
        _options.EmergencyOff || await _store.IsEmergencyOffAsync(ct);

    /// <summary>Uma passada: cada provedor ligado, um de cada vez.</summary>
    public async Task<IReadOnlyList<IngestResult>> IngestAllAsync(CancellationToken ct)
    {
        var results = new List<IngestResult>();
        foreach (var provider in _providers)
            results.Add(await IngestAsync(provider.Key, ct));
        return results;
    }

    public async Task<IngestResult> IngestAsync(string providerKey, CancellationToken ct)
    {
        var limit = _options.DailyQuotaFor(providerKey);
        var provider = _providers.FirstOrDefault(p => string.Equals(p.Key, providerKey, StringComparison.OrdinalIgnoreCase));
        if (!_options.Enabled || provider is null || !IsProviderEnabled(providerKey))
            return Skipped(providerKey, IngestOutcome.Disabled, 0, limit);

        // O dia da cota é lido aqui, na hora da decisão (não no começo da passada).
        var day = DateOnly.FromDateTime(_clock());
        if (await IsEmergencyOffAsync(ct))
            return Skipped(providerKey, IngestOutcome.EmergencyOff, await _store.GetQuotaUsageAsync(providerKey, day, ct), limit);

        var quota = await ReserveQuotaAsync(provider, day, limit, ct);
        if (!quota.Reserved)
            return Skipped(providerKey, IngestOutcome.QuotaExhausted, quota.Used, limit) with { QuotaAlarm = true };

        var batch = await FetchAsync(provider, ct);
        if (batch is null)
            return new IngestResult(providerKey, IngestOutcome.ProviderFailed, 0, 0, 0, 0, quota.Used, limit, quota.Alarm);

        return await StoreAsync(provider.Key, batch, ct) with { QuotaUsed = quota.Used, QuotaLimit = limit, QuotaAlarm = quota.Alarm };
    }

    /// <summary>Confere a saúde de cada provedor ligado e grava (não conta na cota).</summary>
    public async Task<IReadOnlyDictionary<string, ProviderHealth>> ProbeHealthAsync(CancellationToken ct)
    {
        var result = new Dictionary<string, ProviderHealth>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in _providers.Where(p => IsProviderEnabled(p.Key)))
        {
            ProviderHealth health;
            try
            {
                health = await provider.CheckHealthAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                health = new ProviderHealth(ProviderHealthStatus.Unhealthy, ex.Message, _clock());
            }

            await _store.RecordProviderHealthAsync(provider.Key, health, ct);
            result[provider.Key] = health;
        }

        return result;
    }

    /// <summary>
    /// Liga ou desliga o botão de emergência e grava a auditoria (com commit: a decisão nunca fica sem
    /// registro). Com o Postgres vale para todas as instâncias.
    /// </summary>
    public async Task SetEmergencyOffAsync(bool off, Guid actorUserId, CancellationToken ct)
    {
        await _store.SetEmergencyOffAsync(off, actorUserId, ct);
        if (_audit is not null)
        {
            await _audit.LogAsync(new AuditEntry(off ? "intelligence.emergency_off" : "intelligence.emergency_on", actorUserId, Guid.Empty, Guid.Empty, _clock()), ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        }

        _logger?.LogWarning("Inteligência: emergência {State} por {User}", off ? "LIGADA (ingestão parada)" : "desligada", actorUserId);
    }

    private async Task<(bool Reserved, int Used, bool Alarm)> ReserveQuotaAsync(ISignalProvider provider, DateOnly day, int limit, CancellationToken ct)
    {
        var (reserved, used) = await _store.TryReserveQuotaAsync(provider.Key, day, Math.Max(1, provider.CallsPerFetch), limit, ct);
        var alarm = !reserved || used >= Math.Ceiling(limit * _options.QuotaAlarmRatio);
        if (!reserved)
            _logger?.LogWarning("Inteligência: cota do dia esgotada para {Provider} ({Used}/{Limit})", provider.Key, used, limit);
        else if (alarm)
            _logger?.LogWarning("Inteligência: {Provider} usou {Used} de {Limit} chamadas hoje", provider.Key, used, limit);
        return (reserved, used, alarm);
    }

    /// <summary>A busca no provedor; falha vira saúde ruim gravada e resultado <c>null</c>.</summary>
    private async Task<SignalBatch?> FetchAsync(ISignalProvider provider, CancellationToken ct)
    {
        try
        {
            return await provider.FetchAsync(Area(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogError(ex, "Inteligência: falha ao buscar sinais em {Provider}", provider.Key);
            await _store.RecordProviderHealthAsync(provider.Key, new ProviderHealth(ProviderHealthStatus.Unhealthy, ex.Message, _clock()), ct);
            return null;
        }
    }

    /// <summary>Normaliza e grava um por um; o botão de emergência corta antes do próximo sinal.</summary>
    private async Task<IngestResult> StoreAsync(string providerKey, SignalBatch batch, CancellationToken ct)
    {
        int stored = 0, duplicates = 0, rejected = 0;
        var outcome = IngestOutcome.Done;
        var added = new List<ExternalSignal>();
        foreach (var draft in batch.Signals)
        {
            if (await IsEmergencyOffAsync(ct)) { outcome = IngestOutcome.EmergencyOff; break; }

            var signal = SignalNormalizer.Normalize(providerKey, draft, batch.Attribution, _clock(), out var reason);
            if (signal is null)
            {
                rejected++;
                _logger?.LogInformation("Inteligência: sinal {Id} de {Provider} descartado ({Reason})", draft.ExternalId, providerKey, reason);
            }
            else if (await _store.TryAddSignalAsync(signal, ct)) { stored++; added.Add(signal); }
            else duplicates++;
        }

        // Sinais novos vão para a correlação com os territórios (TI-2): os relevantes abrem item na fila.
        var opened = _assessment is null || added.Count == 0 ? 0 : await _assessment.AssessAsync(added, ct);

        // TI-701: formato da resposta mudou (aviso do adaptador) ou a maior parte veio ilegível. Se a
        // leitura parou no meio (emergência), só o aviso do adaptador conta: sem ele, não grava nada,
        // para não apagar um aviso anterior com uma leitura incompleta.
        var complete = outcome == IngestOutcome.Done;
        var drift = batch.ContractWarning is not null || (complete && ProviderContract.IsDrift(batch.Signals.Count, rejected));
        var detail = batch.ContractWarning
            ?? (drift ? $"{rejected} de {batch.Signals.Count} itens não puderam ser lidos" : null);
        if (complete || drift)
            await _store.RecordProviderRunAsync(new ProviderRun(providerKey, _clock(), batch.Signals.Count, stored, duplicates, rejected, drift, detail), ct);
        if (drift)
        {
            _logger?.LogWarning("Inteligência: contrato de {Provider} parece ter mudado ({Detail})", providerKey, detail);
            if (_audit is not null)
            {
                await _audit.LogAsync(new AuditEntry("intelligence.provider.drift", IntelligenceOptions.SystemUserId, Guid.Empty, Guid.Empty, _clock()), ct);
                if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
            }
        }

        return new IngestResult(providerKey, outcome, batch.Signals.Count, stored, duplicates, rejected, 0, 0, false, opened) { ContractDrift = drift };
    }

    private bool IsProviderEnabled(string key) =>
        _options.Providers.TryGetValue(key, out var p) && p.Enabled;

    private GeoBoundingBox Area()
    {
        var a = _options.Area is { Length: 4 } configured ? configured : IntelligenceOptions.PilotArea;
        return new GeoBoundingBox(a[0], a[1], a[2], a[3]);
    }

    private static IngestResult Skipped(string key, IngestOutcome outcome, int used, int limit) =>
        new(key, outcome, 0, 0, 0, 0, used, limit, false);
}
