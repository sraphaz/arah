using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Membership;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;

namespace Arah.Application.Events;

/// <summary>
/// Enfileira um WorkItem de moderação quando um report é criado.
/// Nesta fase, direciona para Curator (que já recebe notificações de report).
/// </summary>
public sealed class ReportCreatedWorkItemHandler : IEventHandler<ReportCreatedEvent>
{
    private readonly IWorkItemRepository _workItemRepository;
    private readonly IAuditLogger _auditLogger;

    public ReportCreatedWorkItemHandler(
        IWorkItemRepository workItemRepository,
        IAuditLogger auditLogger)
    {
        _workItemRepository = workItemRepository;
        _auditLogger = auditLogger;
    }

    public async Task HandleAsync(ReportCreatedEvent appEvent, CancellationToken cancellationToken)
    {
        var now = appEvent.OccurredAtUtc;
        var item = new WorkItem(
            Guid.NewGuid(),
            WorkItemType.ModerationCase,
            WorkItemStatus.RequiresHumanReview,
            territoryId: appEvent.TerritoryId,
            createdByUserId: appEvent.ReporterUserId,
            createdAtUtc: now,
            requiredSystemPermission: null,
            requiredCapability: MembershipCapabilityType.Curator,
            subjectType: "REPORT",
            subjectId: appEvent.ReportId,
            payloadJson: System.Text.Json.JsonSerializer.Serialize(new
            {
                reportId = appEvent.ReportId,
                territoryId = appEvent.TerritoryId,
                targetType = appEvent.TargetType,
                targetId = appEvent.TargetId,
                reason = appEvent.Reason,
                targetLabel = Truncate(appEvent.TargetLabel, 120)
            }),
            outcome: WorkItemOutcome.None,
            completedAtUtc: null,
            completedByUserId: null,
            completionNotes: null);

        await _workItemRepository.AddAsync(item, cancellationToken);
        await _auditLogger.LogAsync(new AuditEntry("work_item.created", appEvent.ReporterUserId, appEvent.TerritoryId, item.Id, now), cancellationToken);
    }

    private static string? Truncate(string? text, int max) =>
        text is null ? null : text.Length <= max ? text : text[..max].TrimEnd() + "…";
}
