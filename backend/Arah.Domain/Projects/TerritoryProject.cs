namespace Arah.Domain.Projects;

/// <summary>Do que trata o projeto. Regeneração e cuidado absorvem a "ação territorial" da FASE24.</summary>
public enum ProjectCategory
{
    Regeneration = 1,
    Care = 2,
    Community = 3,
    Economy = 4,
    Culture = 5,
    Education = 6,
    Infrastructure = 7,
    Other = 8
}

/// <summary>De quem é a iniciativa. Define a governança: só o comunitário que pede o fundo passa por aprovação.</summary>
public enum ProjectOrigin
{
    Personal = 1,
    Organization = 2,
    Community = 3
}

public enum ProjectStatus
{
    /// <summary>Comunitário com pedido ao fundo, aguardando a curadoria.</summary>
    Proposed = 1,
    Active = 2,
    Completed = 3,
    Cancelled = 4,
    Archived = 5
}

public enum ProjectVisibility
{
    Public = 1,
    ResidentsOnly = 2
}

public enum ProjectRole
{
    Lead = 1,
    Collaborator = 2,
    Participant = 3
}

public enum ProjectStepKind
{
    Milestone = 1,
    Task = 2
}

public enum ProjectStepStatus
{
    Open = 1,
    InProgress = 2,
    Done = 3,
    Cancelled = 4
}

public enum ProjectNeedKind
{
    Material = 1,
    Tool = 2,
    Service = 3,
    Knowledge = 4,
    Transport = 5,
    Volunteers = 6,
    Other = 7
}

public enum ProjectNeedStatus
{
    Open = 1,
    Covered = 2,
    Cancelled = 3
}

public enum ProjectContributionStatus
{
    Offered = 1,
    Confirmed = 2,
    Declined = 3,
    Withdrawn = 4
}

/// <summary>O que o projeto pode referenciar. A fonte de verdade continua no domínio de origem.</summary>
public enum ProjectLinkKind
{
    Event = 1,
    Demand = 2,
    GroupBuy = 3,
    Voting = 4,
    NaturalAsset = 5,
    Place = 6,
    Alert = 7
}

public enum ProjectUpdateKind
{
    Created = 1,
    Note = 2,
    Evidence = 3,
    StatusChanged = 4,
    StepDone = 5,
    ContributionConfirmed = 6,
    Decision = 7
}

/// <summary>
/// Projeto do território: iniciativa pessoal, de organização ou comunitária que produz resultado concreto no
/// território (ADR-026). É guardado como um agregado: pessoas, etapas, necessidades, contribuições, vínculos e
/// linha do tempo mudam juntos, sob a mesma <see cref="Version"/> (concorrência otimista). As regras de quem
/// pode o quê ficam no serviço de aplicação.
/// </summary>
public sealed class TerritoryProject
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string? Justification { get; set; }
    public ProjectCategory Category { get; set; }
    public ProjectOrigin Origin { get; set; }
    public string? OrganizationName { get; set; }

    /// <summary>Pede recursos do fundo territorial. Só registra o pedido; nada é movimentado (FASE61).</summary>
    public bool RequestsTerritoryFund { get; set; }
    public string? FundRequestNote { get; set; }

    public ProjectVisibility Visibility { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public Guid? PlaceMapEntityId { get; set; }
    public ProjectStatus Status { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    /// <summary>Resultado alcançado (obrigatório para concluir).</summary>
    public string? OutcomeSummary { get; set; }

    /// <summary>O que a comunidade aprendeu; vira registro da memória territorial (TI-6).</summary>
    public string? Learnings { get; set; }

    /// <summary>Motivo do cancelamento ou da recusa.</summary>
    public string? CloseReason { get; set; }

    public int Version { get; set; }

    public List<ProjectParticipant> Participants { get; set; } = new();
    public List<ProjectStep> Steps { get; set; } = new();
    public List<ProjectNeed> Needs { get; set; } = new();
    public List<ProjectContribution> Contributions { get; set; } = new();
    public List<ProjectLink> Links { get; set; } = new();
    public List<ProjectUpdate> Updates { get; set; } = new();

    public bool IsClosed => Status is ProjectStatus.Completed or ProjectStatus.Cancelled or ProjectStatus.Archived;

    public ProjectParticipant? ParticipantOf(Guid userId) => Participants.FirstOrDefault(p => p.UserId == userId);

    public bool IsLead(Guid userId) => ParticipantOf(userId)?.Role == ProjectRole.Lead;
}

public sealed class ProjectParticipant
{
    public Guid UserId { get; set; }
    public ProjectRole Role { get; set; }
    public DateTime JoinedAtUtc { get; set; }
}

public sealed class ProjectStep
{
    public Guid Id { get; set; }
    public ProjectStepKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Order { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public Guid? AssigneeUserId { get; set; }

    /// <summary>Etapa do mesmo projeto que precisa estar concluída antes desta.</summary>
    public Guid? DependsOnStepId { get; set; }
    public ProjectStepStatus Status { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class ProjectNeed
{
    public Guid Id { get; set; }
    public ProjectNeedKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Quantity { get; set; }
    public string? Unit { get; set; }
    public decimal CoveredQuantity { get; set; }
    public ProjectNeedStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class ProjectContribution
{
    public Guid Id { get; set; }
    public Guid? NeedId { get; set; }
    public Guid UserId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? Quantity { get; set; }
    public ProjectContributionStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
}

public sealed class ProjectLink
{
    public Guid Id { get; set; }
    public ProjectLinkKind Kind { get; set; }
    public Guid TargetId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Entrada da linha do tempo. Nunca é apagada.</summary>
public sealed class ProjectUpdate
{
    public Guid Id { get; set; }
    public ProjectUpdateKind Kind { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Link da evidência (foto, documento) quando houver.</summary>
    public string? EvidenceUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
