using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;

namespace Arah.Application.Services.Intelligence;

public enum ScenarioStatus { Done, Forbidden, NotFound, FeatureOff }

public sealed record ScenarioResult(ScenarioStatus Status, int SignalsCreated, int ReviewsOpened, int AutoPublished);

/// <summary>
/// Cenário de demonstração (TI-3, cenário Socorro passos 1–7): cria sinais fictícios em cima do
/// território e os passa pela mesma correlação, fila e política dos sinais reais, para a curadoria ver o
/// fluxo inteiro sem depender do provedor. A fonte diz que são dados fictícios. Só a administração roda.
/// </summary>
public sealed class IntelligenceScenarioService
{
    public const string ProviderKey = "demonstracao";
    public const string Attribution = "dados fictícios de demonstração · fonte: Arah";

    private readonly IIntelligenceStore _store;
    private readonly ITerritoryRepository _territories;
    private readonly IFeatureFlagService _flags;
    private readonly SignalAssessmentService _assessment;
    private readonly AccessEvaluator? _access;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly Func<DateTime> _clock;

    public IntelligenceScenarioService(
        IIntelligenceStore store,
        ITerritoryRepository territories,
        IFeatureFlagService flags,
        SignalAssessmentService assessment,
        AccessEvaluator? access = null,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        Func<DateTime>? clock = null)
    {
        _store = store;
        _territories = territories;
        _flags = flags;
        _assessment = assessment;
        _access = access;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>Território de um sinal de demonstração (está no id), ou null para os sinais de verdade.</summary>
    public static Guid? TargetTerritory(ExternalSignal signal) =>
        signal.ProviderKey == ProviderKey && signal.ExternalId.StartsWith("demo-", StringComparison.Ordinal)
        && signal.ExternalId.Length >= 37 && Guid.TryParseExact(signal.ExternalId.Substring(5, 32), "N", out var id)
            ? id
            : null;

    public async Task<bool> CanRunAsync(Guid userId, CancellationToken ct) =>
        _access is not null && await _access.IsSystemAdminAsync(userId, ct);

    public async Task<ScenarioResult> RunAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        if (!await CanRunAsync(userId, ct)) return new ScenarioResult(ScenarioStatus.Forbidden, 0, 0, 0);
        var territory = await _territories.GetByIdAsync(territoryId, ct);
        if (territory is null) return new ScenarioResult(ScenarioStatus.NotFound, 0, 0, 0);
        if (!_flags.IsEnabled(territoryId, FeatureFlag.IntelligenceEnabled)) return new ScenarioResult(ScenarioStatus.FeatureOff, 0, 0, 0);

        var now = _clock();
        // O território vai no id: qualquer avaliação desses sinais (inclusive a refeita pela rotina) só os
        // correlaciona com ele. O resto do id é único por execução.
        var run = $"{territoryId:N}-{Guid.NewGuid():N}";
        var (lat, lon) = (territory.Latitude, territory.Longitude);
        double[] Box(double half) => new[] { lon - half, lat - half, lon + half, lat + half };
        var place = territory.Name;

        // 1. Chuva forte (clima, atenção): vale 6 h. 2. Enchente (desastre, alerta): vale 12 h.
        // 3. Deslizamento (desastre, emergência) SEM validade: a curadoria precisa informar até quando vale.
        var drafts = new[]
        {
            new SignalDraft($"demo-{run}-chuva", "clima", "heavy_rain", "watch",
                $"[Demonstração] Chuva forte prevista em {place}", "Acumulado alto nas próximas horas; fique atento a alagamentos.",
                "Arah (demonstração)", null, 0.7, Box(0.08), null, new[] { place }, now, now, now.AddHours(6), Attribution),
            new SignalDraft($"demo-{run}-enchente", "desastre", "flood", "warning",
                $"[Demonstração] Rio pode transbordar em {place}", "Nível do rio subindo; áreas baixas podem alagar.",
                "Arah (demonstração)", null, 0.8, Box(0.04), null, new[] { place }, now, now, now.AddHours(12), Attribution),
            new SignalDraft($"demo-{run}-deslizamento", "desastre", "landslide", "emergency",
                $"[Demonstração] Risco de deslizamento em {place}", "Solo encharcado em encostas; evite áreas de risco.",
                "Arah (demonstração)", null, 0.6, Box(0.02), null, new[] { place }, now, now, null, Attribution),
        };

        var signals = new List<ExternalSignal>();
        foreach (var draft in drafts)
            if (SignalNormalizer.Normalize(ProviderKey, draft, Attribution, now, out _) is { } signal && await _store.TryAddSignalAsync(signal, ct))
                signals.Add(signal);

        var opened = await _assessment.AssessAsync(signals, ct, onlyTerritoryId: territoryId);
        var auto = 0;
        foreach (var s in signals)
            if (await _store.GetMatchByPairAsync(s.Id, territoryId, ct) is { Status: SignalMatchStatus.Published or SignalMatchStatus.Approved })
                auto++;

        if (_audit is not null)
        {
            await _audit.LogAsync(new AuditEntry("intelligence.scenario.run", userId, territoryId, territoryId, now), ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        }

        return new ScenarioResult(ScenarioStatus.Done, signals.Count, opened, auto);
    }
}
