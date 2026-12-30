using Arah.Api.Contracts.Media;

namespace Arah.Api.Contracts.Projects;

/// <summary>Uma etapa. Status: Planned | Now | Done.</summary>
public sealed record ProjectStepRequest(string Title, string? Status);

/// <summary>Onde o projeto acontece (para o mapa).</summary>
public sealed record ProjectLocationRequest(double Latitude, double Longitude, string? Label);

public sealed record ProjectLocationResponse(double Latitude, double Longitude, string? Label);

/// <summary>Propor um projeto. Area: Regeneration | Food | Care | Culture | Knowledge | Infrastructure | Other.</summary>
public sealed record CreateProjectRequest(
    Guid TerritoryId,
    string Title,
    string Goal,
    string? Area,
    IReadOnlyList<ProjectStepRequest>? Steps,
    ProjectLocationRequest? Location = null);

/// <summary>Editar título, objetivo e área.</summary>
public sealed record UpdateProjectRequest(string Title, string Goal, string? Area);

/// <summary>Trocar as etapas.</summary>
public sealed record ReplaceProjectStepsRequest(IReadOnlyList<ProjectStepRequest> Steps);

/// <summary>Uma necessidade. Kind: Material | Tool | People | Transport | Knowledge | Other.</summary>
public sealed record ProjectNeedRequest(string Title, string? Kind, int Requested, string? Unit);

/// <summary>Oferecer ajuda a uma necessidade.</summary>
public sealed record CreateProjectCommitmentRequest(int Quantity, string? Note);

public sealed record ProjectPersonResponse(Guid UserId, string DisplayName);

public sealed record ProjectStepResponse(string Title, string Status);

/// <summary>Um projeto na lista (e no detalhe). Media: fotos na ordem; a primeira é a capa.</summary>
public sealed record ProjectResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Goal,
    string Area,
    string Status,
    ProjectPersonResponse CreatedBy,
    int ParticipantCount,
    int OpenNeedCount,
    int ProgressPercent,
    bool IsParticipant,
    bool IsOrganizer,
    bool IsFollowing,
    IReadOnlyList<ProjectStepResponse> Steps,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<MediaItemResponse>? Media = null,
    ProjectLocationResponse? Location = null,
    bool IsPublic = false);

public sealed record ListProjectsResponse(IReadOnlyList<ProjectResponse> Items, bool HasMore);

public sealed record ProjectNeedResponse(Guid Id, string Title, string Kind, int Requested, int Committed, string Unit);

public sealed record ProjectParticipantResponse(Guid UserId, string DisplayName, string Role, DateTime JoinedAtUtc);

public sealed record ProjectCommitmentResponse(
    Guid Id,
    Guid NeedId,
    ProjectPersonResponse User,
    int Quantity,
    string? Note,
    string Status,
    bool IsMine,
    DateTime CreatedAtUtc);

public sealed record ProjectHistoryResponse(string Change, DateTime AtUtc);

/// <summary>Detalhe do projeto.</summary>
public sealed record ProjectDetailResponse(
    ProjectResponse Project,
    IReadOnlyList<ProjectNeedResponse> Needs,
    IReadOnlyList<ProjectParticipantResponse> Participants,
    IReadOnlyList<ProjectCommitmentResponse> MyCommitments,
    IReadOnlyList<ProjectHistoryResponse> History,
    int ParticipantsToActivate);

public sealed record ListProjectCommitmentsResponse(IReadOnlyList<ProjectCommitmentResponse> Items);
