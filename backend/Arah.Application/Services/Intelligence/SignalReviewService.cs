using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;

namespace Arah.Application.Services.Intelligence;

public enum SignalReviewStatus
{
    Done,
    NotFound,
    Forbidden,
    AlreadyReviewed,
    Invalid,
}

public sealed record SignalReviewResult(SignalReviewStatus Status, string? Message = null, SignalTerritoryMatch? Match = null);

/// <summary>
/// Decisão da curadoria sobre um sinal (TI-2): aprovar, ajustar ou recusar. Ajustar e recusar exigem
/// justificativa; sinal vencido ou velho demais não pode ser aprovado; decide uma vez só (a segunda
/// decisão volta <see cref="SignalReviewStatus.AlreadyReviewed"/>). Fica auditada com o retrato da
/// política. Com a decisão de aprovar, o publicador (TI-3) leva o alerta ao território.
/// </summary>
public sealed class SignalReviewService
{
    private readonly IIntelligenceStore _store;
    private readonly IWorkItemRepository _workItems;
    private readonly AccessEvaluator _access;
    private readonly IntelligenceOptions _options;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly ISignalPublisher? _publisher;
    private readonly Func<DateTime> _clock;
    private readonly IntelligencePolicyService _policies;

    public SignalReviewService(
        IIntelligenceStore store,
        IWorkItemRepository workItems,
        AccessEvaluator access,
        IntelligenceOptions options,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        ISignalPublisher? publisher = null,
        Func<DateTime>? clock = null,
        IntelligencePolicyService? policies = null)
    {
        _policies = policies ?? new IntelligencePolicyService(store, options);
        _store = store;
        _workItems = workItems;
        _access = access;
        _options = options;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public async Task<SignalReviewResult> DecideAsync(
        Guid curatorUserId,
        Guid territoryId,
        Guid workItemId,
        SignalReviewOutcome outcome,
        string? justification,
        SignalAdjustment? adjustment,
        CancellationToken ct)
    {
        var item = await _workItems.GetByIdAsync(workItemId, ct);
        if (item is null || item.Type != WorkItemType.SignalReview || item.TerritoryId != territoryId)
            return new SignalReviewResult(SignalReviewStatus.NotFound);
        if (!await _access.HasCapabilityAsync(curatorUserId, territoryId, MembershipCapabilityType.Curator, ct))
            return new SignalReviewResult(SignalReviewStatus.Forbidden);

        var match = await _store.GetMatchByWorkItemAsync(workItemId, ct);
        var signal = match is null ? null : await _store.GetSignalAsync(match.SignalId, ct);
        if (match is null || signal is null)
            return new SignalReviewResult(SignalReviewStatus.NotFound);
        if (match.IsDecided || item.Status is WorkItemStatus.Completed or WorkItemStatus.Cancelled)
        {
            // A primeira decisão vale. Se ela parou no meio (decisão gravada, item ainda aberto ou
            // alerta não publicado), conserta agora, para o item não ficar preso na fila.
            await RepairAsync(match, item, signal, ct);
            return new SignalReviewResult(SignalReviewStatus.AlreadyReviewed, "already_reviewed", match);
        }

        var now = _clock();
        var freshness = SignalReviewRules.Freshness(signal, now, TimeSpan.FromHours(_options.StaleAfterHours));
        if (SignalReviewRules.Validate(outcome, justification, adjustment, freshness, signal.ExpiresAtUtc is not null, now) is { } why)
            return new SignalReviewResult(SignalReviewStatus.Invalid, why, match);

        var decided = Decided(match, outcome, curatorUserId, justification, adjustment, freshness, now, await _policies.GetAsync(territoryId, ct)) with
        {
            ValidUntilUtc = (outcome == SignalReviewOutcome.Adjust ? adjustment?.ValidUntilUtc : null) ?? signal.ExpiresAtUtc,
        };
        // Duas decisões ao mesmo tempo: só a primeira grava.
        if (!await _store.TryUpdateMatchAsync(decided, SignalMatchStatus.InReview, ct))
            return new SignalReviewResult(SignalReviewStatus.AlreadyReviewed, "already_reviewed", match);

        item.Complete(outcome == SignalReviewOutcome.Reject ? WorkItemOutcome.Rejected : WorkItemOutcome.Approved,
            curatorUserId, decided.Justification, now);
        await _workItems.UpdateAsync(item, ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry($"intelligence.review.{outcome.ToString().ToLowerInvariant()}", curatorUserId, territoryId, match.Id, now), ct);
        if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);

        // Aprovar ou ajustar é a decisão humana de publicar (PublicationDecision).
        if (outcome != SignalReviewOutcome.Reject && _publisher is not null)
        {
            if (await _publisher.PublishAsync(decided, signal, curatorUserId, ct) is { } published)
                return new SignalReviewResult(SignalReviewStatus.Done, null, published);

            // Não publicou: a validade acabou no meio do caminho (o alerta não vai ao ar) ou outra
            // tentativa concluiu. Diz o que houve em vez de devolver sucesso sem post.
            var current = await _store.GetMatchAsync(match.Id, ct) ?? decided;
            if (current.Status is SignalMatchStatus.Approved or SignalMatchStatus.Adjusted
                && current.ValidUntilUtc is { } until && until <= _clock())
            {
                await _store.TryUpdateMatchAsync(current with { Status = SignalMatchStatus.Expired }, current.Status, ct);
                return new SignalReviewResult(SignalReviewStatus.Invalid, "a validade terminou antes de publicar", current);
            }

            return new SignalReviewResult(SignalReviewStatus.Done, null, current);
        }

        return new SignalReviewResult(SignalReviewStatus.Done, null, decided);
    }

    /// <summary>Fecha o item da fila conforme a decisão já gravada e retoma a publicação pendente.</summary>
    private async Task RepairAsync(SignalTerritoryMatch match, WorkItem item, ExternalSignal signal, CancellationToken ct)
    {
        if (!match.IsDecided) return;
        var now = _clock();
        if (item.Status is not (WorkItemStatus.Completed or WorkItemStatus.Cancelled))
        {
            var by = match.DecidedByUserId ?? IntelligenceOptions.SystemUserId;
            if (match.Status == SignalMatchStatus.Expired)
                item.Cancel(by, "O sinal venceu antes da decisão.", now);
            else
                item.Complete(match.Status == SignalMatchStatus.Rejected ? WorkItemOutcome.Rejected : WorkItemOutcome.Approved,
                    by, match.Justification, now);
            await _workItems.UpdateAsync(item, ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        }

        if (match.Status is SignalMatchStatus.Approved or SignalMatchStatus.Adjusted && _publisher is not null)
            await _publisher.PublishAsync(match, signal, match.DecidedByUserId ?? IntelligenceOptions.SystemUserId, ct);
    }

    private SignalTerritoryMatch Decided(
        SignalTerritoryMatch match, SignalReviewOutcome outcome, Guid curatorUserId, string? justification,
        SignalAdjustment? adjustment, SignalFreshness freshness, DateTime now, TerritoryIntelligencePolicy territoryPolicy)
    {
        // Retrato da política na hora da decisão: mudanças depois não retroagem sobre ela.
        var policy = JsonSerializer.Serialize(new
        {
            reviewThreshold = territoryPolicy.ReviewThreshold,
            enabledCategories = territoryPolicy.EnabledCategories,
            autoPublishCategories = territoryPolicy.AutoPublishCategories,
            staleAfterHours = _options.StaleAfterHours,
            scoringVersion = SignalReviewRules.ScoringVersion,
            score = match.Score,
            freshness = freshness.ToString(),
        });
        var adjusted = outcome == SignalReviewOutcome.Adjust ? adjustment : null;
        return match with
        {
            Status = outcome switch
            {
                SignalReviewOutcome.Approve => SignalMatchStatus.Approved,
                SignalReviewOutcome.Adjust => SignalMatchStatus.Adjusted,
                _ => SignalMatchStatus.Rejected,
            },
            DecidedByUserId = curatorUserId,
            DecidedAtUtc = now,
            Justification = string.IsNullOrWhiteSpace(justification) ? null : justification.Trim(),
            AdjustedTitle = Clean(adjusted?.Title),
            AdjustedSummary = Clean(adjusted?.Summary),
            AdjustedSeverity = Clean(adjusted?.Severity)?.ToLowerInvariant(),
            PolicySnapshotJson = policy,
        };
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

/// <summary>
/// Leva ao território um sinal aprovado pela curadoria (TI-3). Devolve a correlação atualizada
/// (publicada) ou null se não publicou.
/// </summary>
public interface ISignalPublisher
{
    Task<SignalTerritoryMatch?> PublishAsync(SignalTerritoryMatch decided, ExternalSignal signal, Guid decidedByUserId, CancellationToken ct);
}
