namespace Arah.Domain.Projects;

/// <summary>Onde o projeto acontece (para o mapa). Nome curto, ex.: "Margem do Rio do Peixe, nas Lavras".</summary>
public sealed record ProjectLocation(double Latitude, double Longitude, string? Label)
{
    public const int MaxLabelLength = 120;

    /// <summary>Valida coordenadas e nome; devolve a versão limpa.</summary>
    public static ProjectLocation Valid(double latitude, double longitude, string? label)
    {
        if (double.IsNaN(latitude) || latitude < -90 || latitude > 90)
            throw new ArgumentException("Latitude must be between -90 and 90.", nameof(latitude));
        if (double.IsNaN(longitude) || longitude < -180 || longitude > 180)
            throw new ArgumentException("Longitude must be between -180 and 180.", nameof(longitude));
        var clean = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        if (clean is { Length: > MaxLabelLength })
            throw new ArgumentException($"Location label must have up to {MaxLabelLength} characters.", nameof(label));
        return new ProjectLocation(latitude, longitude, clean);
    }
}

/// <summary>Uma etapa do projeto (sem prazo nem responsável: não é gerenciador corporativo).</summary>
public sealed record ProjectStep(string Title, ProjectStepStatus Status)
{
    public const int MaxTitleLength = 120;
}

/// <summary>
/// Projeto do território (FASE63): junta pessoas, recursos e etapas em torno de algo
/// concreto. Nasce em formação e fica ativo quando atinge <see cref="ParticipantsToActivate"/>
/// participantes. Dinheiro não passa pelo projeto.
/// </summary>
public sealed class Project
{
    public const int MaxTitleLength = 120;
    public const int MaxGoalLength = 2000;
    public const int MaxSteps = 20;

    /// <summary>Quantas pessoas tiram o projeto da formação (decisão D1 da spec).</summary>
    public const int ParticipantsToActivate = 3;

    private List<ProjectStep> _steps;

    public Project(
        Guid id,
        Guid territoryId,
        Guid createdByUserId,
        string title,
        string goal,
        ProjectArea area,
        ProjectStatus status,
        IEnumerable<ProjectStep>? steps,
        bool hiddenByModeration,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        ProjectLocation? location = null,
        bool isPublic = false)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (createdByUserId == Guid.Empty) throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        if (!Enum.IsDefined(area)) throw new ArgumentException("Invalid area.", nameof(area));
        if (!Enum.IsDefined(status)) throw new ArgumentException("Invalid status.", nameof(status));

        Id = id;
        TerritoryId = territoryId;
        CreatedByUserId = createdByUserId;
        Title = ValidTitle(title);
        Goal = ValidGoal(goal);
        Area = area;
        Status = status;
        _steps = ValidSteps(steps ?? Array.Empty<ProjectStep>());
        HiddenByModeration = hiddenByModeration;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        Location = location is null ? null : ProjectLocation.Valid(location.Latitude, location.Longitude, location.Label);
        IsPublic = isPublic;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid CreatedByUserId { get; }
    public string Title { get; private set; }
    public string Goal { get; private set; }
    public ProjectArea Area { get; private set; }
    public ProjectStatus Status { get; private set; }
    public IReadOnlyList<ProjectStep> Steps => _steps;
    public bool HiddenByModeration { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Onde acontece; sem local, o projeto não aparece no mapa.</summary>
    public ProjectLocation? Location { get; private set; }

    /// <summary>
    /// A organização abriu uma página de leitura para quem não tem conta (FASE67). Desligado por padrão:
    /// projeto é conteúdo do território até alguém decidir mostrar.
    /// </summary>
    public bool IsPublic { get; private set; }

    /// <summary>Aberto a participação e contribuições.</summary>
    public bool IsOpen => Status is ProjectStatus.Forming or ProjectStatus.Active;

    public void Edit(string title, string goal, ProjectArea area, DateTime nowUtc)
    {
        if (!Enum.IsDefined(area)) throw new ArgumentException("Invalid area.", nameof(area));
        // Valida tudo antes de mudar: uma recusa não deixa o projeto pela metade.
        var validTitle = ValidTitle(title);
        var validGoal = ValidGoal(goal);
        Title = validTitle;
        Goal = validGoal;
        Area = area;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Define ou tira (null) o local do projeto.</summary>
    public void SetLocation(ProjectLocation? location, DateTime nowUtc)
    {
        Location = location is null ? null : ProjectLocation.Valid(location.Latitude, location.Longitude, location.Label);
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Liga ou desliga a página pública.</summary>
    public void SetPublic(bool isPublic, DateTime nowUtc)
    {
        IsPublic = isPublic;
        UpdatedAtUtc = nowUtc;
    }

    public void ReplaceSteps(IEnumerable<ProjectStep> steps, DateTime nowUtc)
    {
        _steps = ValidSteps(steps);
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Sai da formação. Devolve se mudou.</summary>
    public bool Activate(DateTime nowUtc)
    {
        if (Status != ProjectStatus.Forming) return false;
        Status = ProjectStatus.Active;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    public void Complete(DateTime nowUtc)
    {
        if (Status != ProjectStatus.Active)
            throw new InvalidOperationException("Only an active project can be completed.");
        Status = ProjectStatus.Completed;
        UpdatedAtUtc = nowUtc;
    }

    public void Close(DateTime nowUtc)
    {
        if (!IsOpen)
            throw new InvalidOperationException("Only an open project can be closed.");
        Status = ProjectStatus.Closed;
        UpdatedAtUtc = nowUtc;
    }

    public void Touch(DateTime nowUtc) => UpdatedAtUtc = nowUtc;

    private static string ValidTitle(string title)
    {
        title = title?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > MaxTitleLength)
            throw new ArgumentException($"Title must have 1 to {MaxTitleLength} characters.", nameof(title));
        return title;
    }

    private static string ValidGoal(string goal)
    {
        goal = goal?.Trim() ?? string.Empty;
        if (goal.Length == 0 || goal.Length > MaxGoalLength)
            throw new ArgumentException($"Goal must have 1 to {MaxGoalLength} characters.", nameof(goal));
        return goal;
    }

    private static List<ProjectStep> ValidSteps(IEnumerable<ProjectStep> steps)
    {
        var list = new List<ProjectStep>();
        foreach (var step in steps)
        {
            var title = step.Title?.Trim() ?? string.Empty;
            if (title.Length == 0 || title.Length > ProjectStep.MaxTitleLength)
                throw new ArgumentException($"Step title must have 1 to {ProjectStep.MaxTitleLength} characters.", nameof(steps));
            if (!Enum.IsDefined(step.Status))
                throw new ArgumentException("Invalid step status.", nameof(steps));
            list.Add(step with { Title = title });
        }

        if (list.Count > MaxSteps)
            throw new ArgumentException($"A project has at most {MaxSteps} steps.", nameof(steps));
        if (list.Count(s => s.Status == ProjectStepStatus.Now) > 1)
            throw new ArgumentException("Only one step can be the current one.", nameof(steps));
        return list;
    }
}
