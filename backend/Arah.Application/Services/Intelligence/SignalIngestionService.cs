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
    bool QuotaAlarm);

/// <summary>
/// Busca sinais nos provedores ligados, normaliza, descarta repetidos e grava. Antes de cada chamada
/// confere o desligamento de emergência e a cota do dia (bloqueia antes de passar do teto; alarme a
/// partir de <see cref="IntelligenceOptions.QuotaAlarmRatio"/>). Nada aqui publica: os sinais só ficam
/// guardados para a revisão humana (TI-2).
/// </summary>
public sealed class SignalIngestionService
{
    private readonly IReadOnlyList<ISignalProvider> _providers;
    private readonly IIntelligenceStore _store;
    private readonly IntelligenceOptions _options;
    private readonly IAuditLogger? _audit;
    private readonly ILogger<SignalIngestionService>? _logger;

    public SignalIngestionService(
        IEnumerable<ISignalProvider> providers,
        IIntelligenceStore store,
        IntelligenceOptions options,
        IAuditLogger? audit = null,
        ILogger<SignalIngestionService>? logger = null)
    {
        _providers = providers.ToList();
        _store = store;
        _options = options;
        _audit = audit;
        _logger = logger;
    }

    /// <summary>Desligado pela configuração ou pelo botão de emergência gravado.</summary>
    public async Task<bool> IsEmergencyOffAsync(CancellationToken ct) =>
        _options.EmergencyOff || await _store.IsEmergencyOffAsync(ct);

    /// <summary>Uma passada: cada provedor ligado, um de cada vez.</summary>
    public async Task<IReadOnlyList<IngestResult>> IngestAllAsync(DateTime nowUtc, CancellationToken ct)
    {
        var results = new List<IngestResult>();
        foreach (var provider in _providers)
            results.Add(await IngestAsync(provider.Key, nowUtc, ct));
        return results;
    }

    public async Task<IngestResult> IngestAsync(string providerKey, DateTime nowUtc, CancellationToken ct)
    {
        var limit = _options.DailyQuotaFor(providerKey);
        var day = DateOnly.FromDateTime(nowUtc);
        var provider = _providers.FirstOrDefault(p => string.Equals(p.Key, providerKey, StringComparison.OrdinalIgnoreCase));

        if (!_options.Enabled || provider is null || !IsProviderEnabled(providerKey))
            return Skipped(providerKey, IngestOutcome.Disabled, 0, limit);

        if (await IsEmergencyOffAsync(ct))
            return Skipped(providerKey, IngestOutcome.EmergencyOff, await _store.GetQuotaUsageAsync(providerKey, day, ct), limit);

        // Bloqueio preventivo: a próxima busca passaria do teto.
        var calls = Math.Max(1, provider.CallsPerFetch);
        var used = await _store.GetQuotaUsageAsync(providerKey, day, ct);
        if (used + calls > limit)
        {
            _logger?.LogWarning("Inteligência: cota do dia esgotada para {Provider} ({Used}/{Limit})", providerKey, used, limit);
            return Skipped(providerKey, IngestOutcome.QuotaExhausted, used, limit) with { QuotaAlarm = true };
        }

        used = await _store.AddQuotaUsageAsync(providerKey, day, calls, ct);
        var alarm = used >= Math.Ceiling(limit * _options.QuotaAlarmRatio);
        if (alarm)
            _logger?.LogWarning("Inteligência: {Provider} usou {Used} de {Limit} chamadas hoje", providerKey, used, limit);

        SignalBatch batch;
        try
        {
            batch = await provider.FetchAsync(Area(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogError(ex, "Inteligência: falha ao buscar sinais em {Provider}", providerKey);
            await _store.RecordProviderHealthAsync(providerKey, new ProviderHealth(ProviderHealthStatus.Unhealthy, ex.Message, nowUtc), ct);
            return new IngestResult(providerKey, IngestOutcome.ProviderFailed, 0, 0, 0, 0, used, limit, alarm);
        }

        int stored = 0, duplicates = 0, rejected = 0;
        foreach (var draft in batch.Signals)
        {
            // O botão de emergência corta no meio da gravação também.
            if (await IsEmergencyOffAsync(ct))
                return new IngestResult(providerKey, IngestOutcome.EmergencyOff, batch.Signals.Count, stored, duplicates, rejected, used, limit, alarm);

            var signal = SignalNormalizer.Normalize(providerKey, draft, batch.Attribution, nowUtc, out var reason);
            if (signal is null)
            {
                rejected++;
                _logger?.LogInformation("Inteligência: sinal {Id} de {Provider} descartado ({Reason})", draft.ExternalId, providerKey, reason);
                continue;
            }

            if (await _store.TryAddSignalAsync(signal, ct)) stored++;
            else duplicates++;
        }

        return new IngestResult(providerKey, IngestOutcome.Done, batch.Signals.Count, stored, duplicates, rejected, used, limit, alarm);
    }

    /// <summary>Confere a saúde de cada provedor ligado e grava (não conta na cota).</summary>
    public async Task<IReadOnlyDictionary<string, ProviderHealth>> ProbeHealthAsync(DateTime nowUtc, CancellationToken ct)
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
                health = new ProviderHealth(ProviderHealthStatus.Unhealthy, ex.Message, nowUtc);
            }

            await _store.RecordProviderHealthAsync(provider.Key, health, ct);
            result[provider.Key] = health;
        }

        return result;
    }

    /// <summary>Liga ou desliga o botão de emergência (fica gravado e vale para todas as instâncias).</summary>
    public async Task SetEmergencyOffAsync(bool off, Guid actorUserId, DateTime nowUtc, CancellationToken ct)
    {
        await _store.SetEmergencyOffAsync(off, actorUserId, ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry(off ? "intelligence.emergency_off" : "intelligence.emergency_on", actorUserId, Guid.Empty, Guid.Empty, nowUtc), ct);
        _logger?.LogWarning("Inteligência: emergência {State} por {User}", off ? "LIGADA (ingestão parada)" : "desligada", actorUserId);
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
