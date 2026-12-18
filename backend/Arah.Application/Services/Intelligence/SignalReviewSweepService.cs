using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;
using Microsoft.Extensions.Logging;

namespace Arah.Application.Services.Intelligence;

public sealed record SignalSweepResult(int Expired, int Overdue, int AlertsEnded = 0, int PublicationsResumed = 0);

/// <summary>
/// Varredura da fila de sinais (TI-2): o sinal que venceu antes da decisão sai da fila (item
/// cancelado, situação <c>Expired</c>); o que passou do prazo da curadoria é marcado como atrasado
/// uma vez (log e auditoria); o alerta publicado que venceu sai do feed e do mapa.
/// </summary>
public sealed class SignalReviewSweepService
{
    private readonly IIntelligenceStore _store;
    private readonly IWorkItemRepository _workItems;
    private readonly IntelligenceOptions _options;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly ILogger<SignalReviewSweepService>? _logger;
    private readonly Func<DateTime> _clock;
    private readonly IntelligencePublisher? _publisher;
    private readonly IntelligencePolicyService _policies;

    public SignalReviewSweepService(
        IIntelligenceStore store,
        IWorkItemRepository workItems,
        IntelligenceOptions options,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        ILogger<SignalReviewSweepService>? logger = null,
        Func<DateTime>? clock = null,
        IntelligencePublisher? publisher = null,
        IntelligencePolicyService? policies = null)
    {
        _policies = policies ?? new IntelligencePolicyService(store, options);
        _publisher = publisher;
        _store = store;
        _workItems = workItems;
        _options = options;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public async Task<SignalSweepResult> SweepAsync(CancellationToken ct)
    {
        int expired = 0, overdue = 0;
        var now = _clock();
        // Por páginas: os itens ainda válidos no começo da fila não escondem os de trás.
        (DateTime, Guid)? cursor = null;
        var slaByTerritory = new Dictionary<Guid, TimeSpan>(); // prazo da curadoria de cada território (política)
        for (var page = 0; page < 40; page++)
        {
            var batch = await _store.ListMatchesInReviewAsync(cursor, 250, ct);
            if (batch.Count == 0) break;
            cursor = (batch[^1].CreatedAtUtc, batch[^1].Id);
            foreach (var match in batch)
            {
                if (!slaByTerritory.TryGetValue(match.TerritoryId, out var sla))
                    slaByTerritory[match.TerritoryId] = sla = TimeSpan.FromMinutes((await _policies.GetAsync(match.TerritoryId, ct)).ReviewSlaMinutes);
                var signal = await _store.GetSignalAsync(match.SignalId, ct);
                var freshness = signal is null
                    ? SignalFreshness.Expired
                    : SignalReviewRules.Freshness(signal, now, TimeSpan.FromHours(_options.StaleAfterHours));

                if (freshness != SignalFreshness.Fresh)
                {
                    if (await ExpireAsync(match, now, ct)) expired++;
                }
                else if (match.SlaAlertedAtUtc is null && now - match.CreatedAtUtc > sla)
                {
                    if (await _store.TryUpdateMatchAsync(match with { SlaAlertedAtUtc = now }, SignalMatchStatus.InReview, ct))
                    {
                        overdue++;
                        _logger?.LogWarning("Inteligência: sinal {Match} no território {Territory} sem decisão há mais de {Minutes} min",
                            match.Id, match.TerritoryId, (int)sla.TotalMinutes);
                        if (_audit is not null)
                            await _audit.LogAsync(new AuditEntry("intelligence.review.overdue", IntelligenceOptions.SystemUserId, match.TerritoryId, match.Id, now), ct);
                    }
                }
            }

            if (batch.Count < 250) break;
        }

        if (_unitOfWork is not null && (expired > 0 || overdue > 0)) await _unitOfWork.CommitAsync(ct);
        // Alertas publicados que venceram saem do feed e do mapa (TI-3).
        var ended = _publisher is null ? 0 : await _publisher.EndExpiredAsync(ct);
        // Publicações que pararam no meio (decisão gravada, post não) são retomadas sem duplicar.
        var resumed = _publisher is null ? 0 : await _publisher.ResumeStrandedAsync(TimeSpan.FromMinutes(2), ct);
        return new SignalSweepResult(expired, overdue, ended, resumed);
    }

    private async Task<bool> ExpireAsync(SignalTerritoryMatch match, DateTime now, CancellationToken ct)
    {
        if (!await _store.TryUpdateMatchAsync(match with { Status = SignalMatchStatus.Expired }, SignalMatchStatus.InReview, ct))
            return false;
        if (match.WorkItemId is { } id && await _workItems.GetByIdAsync(id, ct) is { Status: not (WorkItemStatus.Completed or WorkItemStatus.Cancelled) } item)
        {
            item.Cancel(IntelligenceOptions.SystemUserId, "O sinal venceu antes da decisão.", now);
            await _workItems.UpdateAsync(item, ct);
        }

        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry("intelligence.review.expired", IntelligenceOptions.SystemUserId, match.TerritoryId, match.Id, now), ct);
        return true;
    }
}
