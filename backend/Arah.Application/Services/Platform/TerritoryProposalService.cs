using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Geo;
using Arah.Application.Models;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Work;
using Microsoft.Extensions.Logging;

namespace Arah.Application.Services;

/// <summary>
/// Proposta comunitária de território (desenho manual no mapa) com status Pending até a validação.
/// Quando há território-mãe ativo (o município), a proposta entra na fila da curadoria dele, que
/// aprova ou recusa; sem território-mãe, a administração da plataforma decide. Quem propôs é avisado.
/// </summary>
public sealed class TerritoryProposalService : ITerritoryProposalService
{
    private const double DefaultRadiusKm = 2.0;
    private const double MaxRadiusKm = 25.0;

    private readonly TerritoryService _territoryService;
    private readonly ITerritoryRepository _territoryRepository;
    public const string SubjectType = "TERRITORY_PROPOSAL";

    /// <summary>Raio usado para território-mãe sem contorno nem raio próprio.</summary>
    private const double ParentFallbackRadiusKm = 5.0;

    private readonly ILogger<TerritoryProposalService> _logger;
    private readonly IWorkItemRepository? _workItems;
    private readonly AccessEvaluator? _accessEvaluator;
    private readonly IOutbox? _outbox;
    private readonly IAuditLogger? _auditLogger;
    private readonly IUnitOfWork? _unitOfWork;

    public TerritoryProposalService(
        TerritoryService territoryService,
        ITerritoryRepository territoryRepository,
        ILogger<TerritoryProposalService> logger,
        IWorkItemRepository? workItems = null,
        AccessEvaluator? accessEvaluator = null,
        IOutbox? outbox = null,
        IAuditLogger? auditLogger = null,
        IUnitOfWork? unitOfWork = null)
    {
        _territoryService = territoryService;
        _territoryRepository = territoryRepository;
        _logger = logger;
        _workItems = workItems;
        _accessEvaluator = accessEvaluator;
        _outbox = outbox;
        _auditLogger = auditLogger;
        _unitOfWork = unitOfWork;
    }

    public async Task<TerritoryProposalResult?> ProposeAsync(
        Guid proposerUserId,
        string name,
        string city,
        string stateCode,
        double latitude,
        double longitude,
        double? radiusKm,
        IReadOnlyList<TerritoryBoundaryPoint>? boundaryPolygon,
        Guid? parentTerritoryId,
        CancellationToken cancellationToken = default)
    {
        var resolvedCity = city?.Trim();
        var resolvedState = stateCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(resolvedCity) || string.IsNullOrWhiteSpace(resolvedState) || resolvedState.Length != 2)
        {
            return null;
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
        {
            return null;
        }

        var hasPolygon = boundaryPolygon is { Count: >= 3 };
        var resolvedRadius = radiusKm;
        if (!hasPolygon)
        {
            resolvedRadius = resolvedRadius is null or <= 0 ? DefaultRadiusKm : Math.Min(resolvedRadius.Value, MaxRadiusKm);
        }

        var resolvedName = string.IsNullOrWhiteSpace(name)
            ? $"{resolvedCity} — Célula"
            : name.Trim();

        var parentId = parentTerritoryId;
        if (parentId is null)
        {
            parentId = await ResolveParentMunicipalityTerritoryIdAsync(resolvedCity, resolvedState, cancellationToken);
        }

        var description =
            $"Proposta comunitária desenhada no mapa. Proponente: {proposerUserId}. Aguardando validação de curador.";

        var createResult = await _territoryService.CreateAsync(
            resolvedName,
            description,
            resolvedCity,
            resolvedState,
            latitude,
            longitude,
            cancellationToken,
            radiusKm: hasPolygon ? null : resolvedRadius,
            boundaryPolygon: hasPolygon ? boundaryPolygon : null,
            status: TerritoryStatus.Pending,
            parentTerritoryId: parentId);

        if (!createResult.Success || createResult.Territory is null)
        {
            _logger.LogWarning(
                "Falha ao propor território {Name}/{City}/{State}: {Error}",
                resolvedName,
                resolvedCity,
                resolvedState,
                createResult.Error);
            return null;
        }

        await EnqueueForParentCurationAsync(createResult.Territory, proposerUserId, cancellationToken);

        var distanceKm = HaversineKm(latitude, longitude, createResult.Territory.Latitude, createResult.Territory.Longitude);
        return TerritoryProposalResult.FromTerritory(createResult.Territory, distanceKm, created: true);
    }

    /// <summary>
    /// Com território-mãe ativo, a proposta vai para a fila da curadoria dele (item de trabalho com
    /// quem propôs e o que foi proposto). Sem território-mãe, fica só na fila da administração.
    /// </summary>
    private async Task EnqueueForParentCurationAsync(Territory proposal, Guid proposerUserId, CancellationToken ct)
    {
        if (_workItems is null || proposal.ParentTerritoryId is not { } parentId) return;
        var parent = await _territoryRepository.GetByIdAsync(parentId, ct);
        if (parent is null || parent.Status != TerritoryStatus.Active) return;
        // Só a curadoria do lugar decide: a proposta precisa estar dentro do território-mãe (o
        // proponente escolhe o "pai", então isso é conferido). Fora dele, fica com a administração.
        if (!TerritoryGeometry.Contains(parent, proposal.Latitude, proposal.Longitude, ParentFallbackRadiusKm) ||
            proposal.BoundaryPolygon is { Count: >= 3 } polygon &&
            polygon.Any(p => !TerritoryGeometry.Contains(parent, p.Latitude, p.Longitude, ParentFallbackRadiusKm)))
        {
            _logger.LogInformation("Proposta {ProposalId} fora do território-mãe {ParentId}: fica com a administração", proposal.Id, parentId);
            return;
        }

        var now = DateTime.UtcNow;
        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["territoryId"] = proposal.Id.ToString(),
            ["targetLabel"] = proposal.Name,
            ["city"] = proposal.City,
            ["state"] = proposal.State,
            ["proposerUserId"] = proposerUserId.ToString(),
            ["latitude"] = proposal.Latitude,
            ["longitude"] = proposal.Longitude,
            ["hasBoundary"] = proposal.BoundaryPolygon is { Count: >= 3 }
        });
        var item = new WorkItem(Guid.NewGuid(), WorkItemType.TerritoryProposal, WorkItemStatus.RequiresHumanReview, parentId,
            proposerUserId, now, requiredSystemPermission: null, requiredCapability: MembershipCapabilityType.Curator,
            subjectType: SubjectType, subjectId: proposal.Id, payloadJson: payload, outcome: WorkItemOutcome.None,
            completedAtUtc: null, completedByUserId: null, completionNotes: null);
        await _workItems.AddAsync(item, ct);
        if (_auditLogger is not null)
            await _auditLogger.LogAsync(new AuditEntry("territory.proposal.queued", proposerUserId, parentId, proposal.Id, now), ct);
        if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
    }

    public async Task<TerritoryProposalDecision> DecideByCuratorAsync(
        Guid curatorUserId,
        Guid parentTerritoryId,
        Guid workItemId,
        bool approve,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        if (_workItems is null || _accessEvaluator is null) return TerritoryProposalDecision.NotFound;
        var item = await _workItems.GetByIdAsync(workItemId, ct);
        if (item is null || item.Type != WorkItemType.TerritoryProposal || item.TerritoryId != parentTerritoryId)
            return TerritoryProposalDecision.NotFound;
        if (!await _accessEvaluator.HasCapabilityAsync(curatorUserId, parentTerritoryId, MembershipCapabilityType.Curator, ct))
            return TerritoryProposalDecision.Forbidden;
        if (item.Status is WorkItemStatus.Completed or WorkItemStatus.Cancelled)
            return TerritoryProposalDecision.AlreadyDecided;
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (notes is { Length: > WorkItem.MaxNotesLength })
            return TerritoryProposalDecision.Invalid;

        var now = DateTime.UtcNow;
        var proposal = await _territoryRepository.GetByIdAsync(item.SubjectId, ct);
        if (proposal is null || proposal.Status != TerritoryStatus.Pending)
        {
            // Já decidida pela administração: tira da fila sem mudar nada.
            item.Complete(WorkItemOutcome.NoAction, curatorUserId, "Already decided.", now);
            await _workItems.UpdateAsync(item, ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
            return TerritoryProposalDecision.AlreadyDecided;
        }

        // Fecha o item antes de mudar o território: se algo do item falhar, nada foi gravado ainda.
        item.Complete(approve ? WorkItemOutcome.Approved : WorkItemOutcome.Rejected, curatorUserId, notes, now);
        await _workItems.UpdateAsync(item, ct);
        await _territoryService.UpdateStatusAsync(proposal.Id, approve ? TerritoryStatus.Active : TerritoryStatus.Inactive, ct);
        if (_auditLogger is not null)
            await _auditLogger.LogAsync(new AuditEntry(approve ? "territory.proposal.approved" : "territory.proposal.rejected",
                curatorUserId, parentTerritoryId, proposal.Id, now), ct);
        await NotifyProposerAsync(item.CreatedByUserId, proposal, approve, notes, now, ct);
        if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        return TerritoryProposalDecision.Done;
    }

    private async Task NotifyProposerAsync(Guid proposerUserId, Territory proposal, bool approve, string? notes, DateTime now, CancellationToken ct)
    {
        if (_outbox is null || proposerUserId == Guid.Empty) return;
        var body = approve
            ? $"{proposal.Name} foi aprovado. Seja a primeira pessoa a fundar o território."
            : string.IsNullOrWhiteSpace(notes)
                ? $"{proposal.Name} não foi aprovado."
                : $"{proposal.Name} não foi aprovado: {notes.Trim()}";
        var payload = new NotificationDispatchPayload(
            approve ? "territory.proposal.approved" : "territory.proposal.rejected",
            new[] { proposerUserId },
            approve ? "Proposta de território aprovada" : "Proposta de território recusada",
            body,
            new Dictionary<string, string> { ["territoryId"] = proposal.Id.ToString() });
        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch",
                JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)), now),
            ct);
    }

    public Task<IReadOnlyList<Territory>> ListPendingAsync(CancellationToken cancellationToken = default)
    {
        return _territoryRepository.ListByStatusAsync(TerritoryStatus.Pending, cancellationToken);
    }

    public Task<bool> ReviewAsync(Guid territoryId, bool approve, CancellationToken cancellationToken = default) =>
        ReviewCoreAsync(territoryId, approve, null, cancellationToken);

    public Task<bool> ReviewAsync(Guid territoryId, bool approve, Guid reviewerUserId, CancellationToken cancellationToken = default) =>
        ReviewCoreAsync(territoryId, approve, reviewerUserId, cancellationToken);

    private async Task<bool> ReviewCoreAsync(Guid territoryId, bool approve, Guid? reviewerUserId, CancellationToken cancellationToken)
    {
        var territory = await _territoryRepository.GetByIdAsync(territoryId, cancellationToken);
        if (territory is null || territory.Status != TerritoryStatus.Pending)
        {
            return false;
        }

        var newStatus = approve ? TerritoryStatus.Active : TerritoryStatus.Inactive;
        var updated = await _territoryService.UpdateStatusAsync(territoryId, newStatus, cancellationToken);
        if (!updated) return false;

        // A administração decidiu: sai da fila da curadoria do território-mãe e quem propôs é avisado.
        if (_workItems is not null)
        {
            var item = await _workItems.GetLatestOpenBySubjectAsync(WorkItemType.TerritoryProposal, SubjectType, territoryId, cancellationToken);
            if (item is not null)
            {
                // Quem decidiu foi a administração (registrada quando a chamada informa quem).
                item.Complete(approve ? WorkItemOutcome.Approved : WorkItemOutcome.Rejected,
                    reviewerUserId is { } reviewer && reviewer != Guid.Empty ? reviewer : item.CreatedByUserId,
                    "Decided by platform admins.", DateTime.UtcNow);
                await _workItems.UpdateAsync(item, cancellationToken);
                await NotifyProposerAsync(item.CreatedByUserId, territory, approve, null, DateTime.UtcNow, cancellationToken);
                if (_unitOfWork is not null) await _unitOfWork.CommitAsync(cancellationToken);
            }
        }

        return true;
    }

    private async Task<Guid?> ResolveParentMunicipalityTerritoryIdAsync(
        string city,
        string stateCode,
        CancellationToken cancellationToken)
    {
        var matches = await _territoryRepository.SearchAsync(city, city, stateCode, cancellationToken);
        var parent = matches.FirstOrDefault(t =>
            t.ParentTerritoryId is null &&
            string.Equals(t.City, city, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(t.State, stateCode, StringComparison.OrdinalIgnoreCase));
        return parent?.Id;
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = 6371;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return r * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;
}
