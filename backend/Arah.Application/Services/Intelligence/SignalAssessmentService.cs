using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;

namespace Arah.Application.Services.Intelligence;

/// <summary>
/// Correlaciona um sinal novo com os territórios que têm a inteligência ligada, calcula a nota em
/// parcelas e, se passa do corte da política e ainda vale, abre um item <c>SignalReview</c> na fila da
/// curadoria do território (TI-2). Nada é publicado aqui.
/// </summary>
public sealed class SignalAssessmentService
{
    public const string SubjectType = "SIGNAL_MATCH";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IIntelligenceStore _store;
    private readonly ITerritoryRepository _territories;
    private readonly IFeatureFlagService _flags;
    private readonly IWorkItemRepository _workItems;
    private readonly IntelligenceOptions _options;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly Func<DateTime> _clock;
    private readonly ISignalPublisher? _publisher;
    private readonly IntelligencePolicyService _policies;

    public SignalAssessmentService(
        IIntelligenceStore store,
        ITerritoryRepository territories,
        IFeatureFlagService flags,
        IWorkItemRepository workItems,
        IntelligenceOptions options,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        Func<DateTime>? clock = null,
        ISignalPublisher? publisher = null,
        IntelligencePolicyService? policies = null)
    {
        _policies = policies ?? new IntelligencePolicyService(store, options);
        _publisher = publisher;
        _store = store;
        _territories = territories;
        _flags = flags;
        _workItems = workItems;
        _options = options;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>
    /// Avalia os sinais; devolve quantos itens de revisão abriu. Só marca o sinal como avaliado
    /// depois de gravar os itens da fila: se algo parar no meio, <see cref="AssessPendingAsync"/>
    /// refaz a avaliação (a correlação não duplica e o item que faltou é recriado com o mesmo id).
    /// </summary>
    /// <param name="onlyTerritoryId">Só este território (cenário de demonstração); sem ele, todos os que têm a função ligada.</param>
    public async Task<int> AssessAsync(IReadOnlyList<ExternalSignal> signals, CancellationToken ct, Guid? onlyTerritoryId = null)
    {
        if (signals.Count == 0) return 0;
        var territories = (await _territories.ListByStatusAsync(TerritoryStatus.Active, ct))
            .Where(t => _flags.IsEnabled(t.Id, FeatureFlag.IntelligenceEnabled))
            .Where(t => onlyTerritoryId is null || t.Id == onlyTerritoryId)
            .ToList();

        // A política de cada território (categorias, nota mínima, publicação automática), lida uma vez.
        var policies = new Dictionary<Guid, TerritoryIntelligencePolicy>();
        foreach (var t in territories) policies[t.Id] = await _policies.GetAsync(t.Id, ct);

        var opened = 0;
        foreach (var signal in signals)
            foreach (var territory in territories)
                if (await AssessAsync(signal, territory, policies[territory.Id], ct)) opened++;

        if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        var now = _clock();
        foreach (var signal in signals)
            await _store.MarkSignalAssessedAsync(signal.Id, now, ct);
        return opened;
    }

    /// <summary>Refaz a avaliação de sinais recentes que ficaram sem avaliação concluída (varredura).</summary>
    public async Task<int> AssessPendingAsync(CancellationToken ct)
    {
        var pending = await _store.ListUnassessedSignalsAsync(_clock().AddHours(-48), 200, ct);
        return pending.Count == 0 ? 0 : await AssessAsync(pending, ct);
    }

    private async Task<bool> AssessAsync(ExternalSignal signal, Territory territory, TerritoryIntelligencePolicy policy, CancellationToken ct)
    {
        // Sinal de demonstração só vale para o território que o pediu (está no id), mesmo na avaliação refeita.
        if (IntelligenceScenarioService.TargetTerritory(signal) is { } target && target != territory.Id) return false;

        // Correlação que já existe (avaliação refeita): só conserta o que ficou pela metade, antes de
        // olhar a política de hoje (que pode ter mudado desde a primeira avaliação).
        if (await _store.GetMatchByPairAsync(signal.Id, territory.Id, ct) is { } existing)
            return await RepairAsync(signal, territory, existing, ct);

        // Categoria desligada na política do território: o sinal não entra (nem na fila).
        if (!policy.IsCategoryEnabled(signal.Category)) return false;

        var area = SignalReviewRules.TerritoryArea(territory.Latitude, territory.Longitude,
            territory.BoundaryPolygon?.Select(p => (p.Latitude, p.Longitude)).ToList(), territory.RadiusKm);
        if (SignalReviewRules.Coverage(signal.Area, area) is not { } coverage) return false;

        var now = _clock();
        var parts = SignalReviewRules.Score(signal, coverage);
        var score = SignalReviewRules.Total(parts);
        var fresh = SignalReviewRules.Freshness(signal, now, TimeSpan.FromHours(_options.StaleAfterHours)) == SignalFreshness.Fresh;
        var review = fresh && score >= policy.ReviewThreshold;

        var match = new SignalTerritoryMatch(Guid.NewGuid(), signal.Id, territory.Id, score, parts,
            review ? SignalMatchStatus.InReview : SignalMatchStatus.BelowThreshold, null, now);

        // Allowlist objetiva (desligada por padrão): publica sem revisão, com selo, se o sinal tem validade.
        if (review && _publisher is not null && signal.ExpiresAtUtc is not null && policy.AutoPublishes(signal.Category))
        {
            var approved = match with
            {
                Status = SignalMatchStatus.Approved,
                DecidedByUserId = IntelligenceOptions.SystemUserId,
                DecidedAtUtc = now,
                Justification = "Categoria na lista de publicação automática da política.",
                PolicySnapshotJson = JsonSerializer.Serialize(new { autoPublishCategories = policy.AutoPublishCategories, reviewThreshold = policy.ReviewThreshold, score }),
                ValidUntilUtc = signal.ExpiresAtUtc,
            };
            // Se a publicação parar no meio, a varredura retoma (o alerta fica Approved até publicar).
            if (!await _store.TryAddMatchAsync(approved, ct)) return false;
            await _publisher.PublishAsync(approved, signal, IntelligenceOptions.SystemUserId, ct);
            return false;
        }

        WorkItem? item = null;
        if (review)
        {
            item = new WorkItem(Guid.NewGuid(), WorkItemType.SignalReview, WorkItemStatus.RequiresHumanReview, territory.Id,
                IntelligenceOptions.SystemUserId, now, requiredSystemPermission: null, requiredCapability: MembershipCapabilityType.Curator,
                subjectType: SubjectType, subjectId: match.Id, payloadJson: Payload(signal, score, parts), outcome: WorkItemOutcome.None,
                completedAtUtc: null, completedByUserId: null, completionNotes: null);
            match = match with { WorkItemId = item.Id };
        }

        // O mesmo sinal para o mesmo território só entra uma vez (outra avaliação ao mesmo tempo ganhou).
        if (!await _store.TryAddMatchAsync(match, ct)) return false;
        if (item is null) return false;

        await _workItems.AddAsync(item, ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry("intelligence.review.opened", IntelligenceOptions.SystemUserId, territory.Id, match.Id, now), ct);
        return true;
    }

    /// <summary>
    /// Correlação já gravada: se está na fila mas o item não chegou a ser gravado (avaliação
    /// interrompida), recria o item com o mesmo id. Publicação parada no meio é retomada pela varredura.
    /// </summary>
    private async Task<bool> RepairAsync(ExternalSignal signal, Territory territory, SignalTerritoryMatch existing, CancellationToken ct)
    {
        if (existing is not { Status: SignalMatchStatus.InReview, WorkItemId: { } missingId }
            || await _workItems.GetByIdAsync(missingId, ct) is not null)
            return false;

        var item = new WorkItem(missingId, WorkItemType.SignalReview, WorkItemStatus.RequiresHumanReview, territory.Id,
            IntelligenceOptions.SystemUserId, existing.CreatedAtUtc, requiredSystemPermission: null, requiredCapability: MembershipCapabilityType.Curator,
            subjectType: SubjectType, subjectId: existing.Id, payloadJson: Payload(signal, existing.Score, existing.ScoreParts), outcome: WorkItemOutcome.None,
            completedAtUtc: null, completedByUserId: null, completionNotes: null);
        await _workItems.AddAsync(item, ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry("intelligence.review.opened", IntelligenceOptions.SystemUserId, territory.Id, existing.Id, _clock()), ct);
        return true;
    }

    /// <summary>O que a curadoria vê no item: o sinal, a fonte e a nota em parcelas.</summary>
    private static string Payload(ExternalSignal s, int score, IReadOnlyList<ScorePart> parts) =>
        JsonSerializer.Serialize(new
        {
            signalId = s.Id,
            title = s.Title,
            summary = s.Summary,
            category = s.Category,
            hazard = s.Hazard,
            severity = s.Severity,
            attribution = s.Attribution,
            sourceName = s.SourceName,
            sourceUrl = s.SourceUrl,
            confidence = s.Confidence,
            score,
            scoreParts = parts,
            startsAtUtc = s.StartsAtUtc,
            expiresAtUtc = s.ExpiresAtUtc,
            placeHints = s.PlaceHints,
        }, Json);
}
