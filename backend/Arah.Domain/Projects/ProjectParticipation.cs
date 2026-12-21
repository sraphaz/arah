namespace Arah.Domain.Projects;

/// <summary>Pessoa que participa do projeto (só moradores aderem).</summary>
public sealed record ProjectParticipant(Guid ProjectId, Guid UserId, ProjectRole Role, DateTime JoinedAtUtc);

/// <summary>Pessoa que acompanha o projeto (visitantes também).</summary>
public sealed record ProjectFollower(Guid ProjectId, Guid UserId, DateTime FollowedAtUtc);

/// <summary>Uma necessidade do projeto: o que, quanto e em que unidade.</summary>
public sealed class ProjectNeed
{
    public const int MaxTitleLength = 120;
    public const int MaxUnitLength = 30;

    public ProjectNeed(Guid id, Guid projectId, string title, ProjectNeedKind kind, int requested, string unit, int order)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (projectId == Guid.Empty) throw new ArgumentException("Project is required.", nameof(projectId));
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Invalid kind.", nameof(kind));
        title = title?.Trim() ?? string.Empty;
        unit = unit?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > MaxTitleLength)
            throw new ArgumentException($"Title must have 1 to {MaxTitleLength} characters.", nameof(title));
        if (unit.Length > MaxUnitLength)
            throw new ArgumentException($"Unit must have at most {MaxUnitLength} characters.", nameof(unit));
        if (requested is < 1 or > 1_000_000)
            throw new ArgumentException("Requested must be between 1 and 1,000,000.", nameof(requested));

        Id = id;
        ProjectId = projectId;
        Title = title;
        Kind = kind;
        Requested = requested;
        Unit = unit;
        Order = order;
    }

    public Guid Id { get; }
    public Guid ProjectId { get; }
    public string Title { get; }
    public ProjectNeedKind Kind { get; }
    public int Requested { get; }
    public string Unit { get; }
    public int Order { get; }
}

/// <summary>
/// Compromisso de ajuda a uma necessidade. Só quem ofereceu e a organização veem;
/// o público vê só a soma.
/// </summary>
public sealed class ProjectCommitment
{
    public const int MaxNoteLength = 500;

    public ProjectCommitment(
        Guid id,
        Guid projectId,
        Guid needId,
        Guid userId,
        int quantity,
        string? note,
        ProjectCommitmentStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (projectId == Guid.Empty) throw new ArgumentException("Project is required.", nameof(projectId));
        if (needId == Guid.Empty) throw new ArgumentException("Need is required.", nameof(needId));
        if (userId == Guid.Empty) throw new ArgumentException("User is required.", nameof(userId));
        if (!Enum.IsDefined(status)) throw new ArgumentException("Invalid status.", nameof(status));
        if (quantity is < 1 or > 1_000_000)
            throw new ArgumentException("Quantity must be between 1 and 1,000,000.", nameof(quantity));
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > MaxNoteLength })
            throw new ArgumentException($"Note must have at most {MaxNoteLength} characters.", nameof(note));

        Id = id;
        ProjectId = projectId;
        NeedId = needId;
        UserId = userId;
        Quantity = quantity;
        Note = note;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid ProjectId { get; }
    public Guid NeedId { get; }
    public Guid UserId { get; }
    public int Quantity { get; }
    public string? Note { get; }
    public ProjectCommitmentStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Em aberto: conta para a necessidade e impede outro compromisso da mesma pessoa.</summary>
    public bool IsOpen => Status is ProjectCommitmentStatus.Offered or ProjectCommitmentStatus.Confirmed;

    /// <summary>Conta na quantidade comprometida (em aberto ou cumprido).</summary>
    public bool Counts => Status is not ProjectCommitmentStatus.Withdrawn;

    /// <summary>Vai para <paramref name="to"/> se o status atual estiver em <paramref name="from"/>. Devolve se mudou.</summary>
    public bool TryMove(IReadOnlyCollection<ProjectCommitmentStatus> from, ProjectCommitmentStatus to, DateTime nowUtc)
    {
        if (!from.Contains(Status)) return false;
        Status = to;
        UpdatedAtUtc = nowUtc;
        return true;
    }
}

/// <summary>Registro de uma alteração feita pela organização (auditoria aberta aos membros).</summary>
public sealed record ProjectHistoryEntry(Guid Id, Guid ProjectId, Guid ActorUserId, string Change, DateTime AtUtc)
{
    public const int MaxChangeLength = 200;
}
