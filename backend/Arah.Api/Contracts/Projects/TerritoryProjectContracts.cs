namespace Arah.Api.Contracts.Projects;

// Enums viajam como texto (nome do enum, sem diferenciar maiúsculas):
// Category: Regeneration | Care | Community | Economy | Culture | Education | Infrastructure | Other
// Origin: Personal | Organization | Community · Visibility: Public | ResidentsOnly
// Status: Proposed | Active | Completed | Cancelled | Archived · Role: Lead | Collaborator | Participant
// StepKind: Milestone | Task · StepStatus: Open | InProgress | Done | Cancelled
// NeedKind: Material | Tool | Service | Knowledge | Transport | Volunteers | Other · NeedStatus: Open | Covered | Cancelled
// ContributionStatus: Offered | Confirmed | Declined | Withdrawn
// LinkKind: Event | Demand | GroupBuy | Voting | NaturalAsset | Place | Alert
// UpdateKind: Created | Note | Evidence | StatusChanged | StepDone | ContributionConfirmed | Decision

public sealed record CreateProjectRequest(
    string Title,
    string Objective,
    string? Justification,
    string Category,
    string Origin,
    string? OrganizationName,
    bool RequestsTerritoryFund,
    string? FundRequestNote,
    string? Visibility,
    double? Latitude,
    double? Longitude,
    Guid? PlaceMapEntityId);

public sealed record UpdateProjectRequest(
    string Title,
    string Objective,
    string? Justification,
    string Category,
    string? Visibility,
    double? Latitude,
    double? Longitude,
    Guid? PlaceMapEntityId,
    int Version);

public sealed record SetProjectRoleRequest(string Role);

public sealed record AddProjectStepRequest(
    string Title,
    string? Kind,
    DateTime? DueAtUtc,
    Guid? AssigneeUserId,
    Guid? DependsOnStepId);

public sealed record SetProjectStepStatusRequest(string Status);

public sealed record AddProjectNeedRequest(string Kind, string Title, string? Description, decimal Quantity, string? Unit);

public sealed record OfferProjectContributionRequest(Guid? NeedId, string Description, decimal? Quantity);

public sealed record AddProjectLinkRequest(string Kind, Guid TargetId);

public sealed record AddProjectUpdateRequest(string? Kind, string Text, string? EvidenceUrl);

public sealed record CompleteProjectRequest(string Outcome, string? Learnings);

public sealed record CancelProjectRequest(string Reason);

public sealed record DecideProjectRequest(bool Approve, string? Reason);

public sealed record ProjectSummaryResponse(
    Guid Id,
    string Title,
    string Objective,
    string Category,
    string Origin,
    string Status,
    string Visibility,
    bool RequestsTerritoryFund,
    int ParticipantCount,
    int OpenNeedCount,
    int StepCount,
    int StepsDone,
    string? MyRole,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ProjectListResponse(IReadOnlyList<ProjectSummaryResponse> Items, int Total, int Skip, int Take);

public sealed record ProjectParticipantResponse(Guid UserId, string DisplayName, string Role, DateTime JoinedAtUtc);

public sealed record ProjectStepResponse(
    Guid Id,
    string Kind,
    string Title,
    int Order,
    DateTime? DueAtUtc,
    Guid? AssigneeUserId,
    Guid? DependsOnStepId,
    string Status,
    DateTime? CompletedAtUtc);

public sealed record ProjectNeedResponse(
    Guid Id,
    string Kind,
    string Title,
    string? Description,
    decimal Quantity,
    string? Unit,
    decimal CoveredQuantity,
    string Status);

public sealed record ProjectContributionResponse(
    Guid Id,
    Guid? NeedId,
    Guid UserId,
    string DisplayName,
    string Description,
    decimal? Quantity,
    string Status,
    DateTime CreatedAtUtc);

/// <summary>Title nulo e Available falso: o alvo saiu do território ou deixou de existir.</summary>
public sealed record ProjectLinkResponse(Guid Id, string Kind, Guid TargetId, string? Title, bool Available);

public sealed record ProjectUpdateResponse(
    Guid Id,
    string Kind,
    Guid AuthorUserId,
    string AuthorName,
    string Text,
    string? EvidenceUrl,
    DateTime CreatedAtUtc);

public sealed record ProjectDetailResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Objective,
    string? Justification,
    string Category,
    string Origin,
    string? OrganizationName,
    bool RequestsTerritoryFund,
    string? FundRequestNote,
    string Visibility,
    double? Latitude,
    double? Longitude,
    Guid? PlaceMapEntityId,
    string Status,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? ClosedAtUtc,
    string? OutcomeSummary,
    string? Learnings,
    string? CloseReason,
    int Version,
    string? MyRole,
    bool CanManage,
    bool CanDecide,
    bool CanJoin,
    IReadOnlyList<ProjectParticipantResponse> Participants,
    IReadOnlyList<ProjectStepResponse> Steps,
    IReadOnlyList<ProjectNeedResponse> Needs,
    IReadOnlyList<ProjectContributionResponse> Contributions,
    IReadOnlyList<ProjectLinkResponse> Links,
    IReadOnlyList<ProjectUpdateResponse> Updates);
