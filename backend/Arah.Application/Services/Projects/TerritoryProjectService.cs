using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.Governance;
using Arah.Domain.Health;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Modules.Assets.Domain;
using Arah.Modules.Assets.Application.Interfaces;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services.Projects;

/// <summary>Por que uma operação sobre projeto não aconteceu.</summary>
public enum ProjectError
{
    None = 0,
    NotFound,
    Forbidden,
    /// <summary>Estado não permite (projeto encerrado, dependência aberta, já decidido…).</summary>
    Conflict,
    /// <summary>Outra gravação chegou antes (versão antiga).</summary>
    VersionConflict,
    /// <summary>Dados inválidos (tamanho, quantidade, vínculo de outro território…).</summary>
    Invalid,
    /// <summary>O alvo do vínculo não existe.</summary>
    TargetNotFound
}

public sealed record ProjectResult(ProjectError Error, string? Code, ProjectDetailView? Project)
{
    public static ProjectResult Ok(ProjectDetailView view) => new(ProjectError.None, null, view);
    public static ProjectResult Fail(ProjectError error, string code) => new(error, code, null);
    public bool Succeeded => Error == ProjectError.None;
}

public sealed record CreateProjectInput(
    string Title,
    string Objective,
    string? Justification,
    ProjectCategory Category,
    ProjectOrigin Origin,
    string? OrganizationName,
    bool RequestsTerritoryFund,
    string? FundRequestNote,
    ProjectVisibility Visibility,
    double? Latitude,
    double? Longitude,
    Guid? PlaceMapEntityId);

public sealed record UpdateProjectInput(
    string Title,
    string Objective,
    string? Justification,
    ProjectCategory Category,
    ProjectVisibility Visibility,
    double? Latitude,
    double? Longitude,
    Guid? PlaceMapEntityId,
    int Version);

public sealed record AddStepInput(
    string Title,
    ProjectStepKind Kind,
    DateTime? DueAtUtc,
    Guid? AssigneeUserId,
    Guid? DependsOnStepId);

public sealed record AddNeedInput(
    ProjectNeedKind Kind,
    string Title,
    string? Description,
    decimal Quantity,
    string? Unit);

public sealed record ProjectParticipantView(Guid UserId, string DisplayName, ProjectRole Role, DateTime JoinedAtUtc);

public sealed record ProjectContributionView(ProjectContribution Contribution, string DisplayName);

public sealed record ProjectLinkView(ProjectLink Link, string? Title, bool Available);

public sealed record ProjectUpdateView(ProjectUpdate Update, string AuthorName);

/// <summary>Resultado da saída de uma conta excluída: projetos mudados, cancelados e os que ainda faltam (tentar de novo).</summary>
public sealed record ProjectRetirement(int Changed, int Cancelled, int Unfinished);

/// <summary>Projetos para os Insights: amostra dos ativos e totais exatos por situação.</summary>
public sealed record ProjectInsightSource(
    IReadOnlyList<TerritoryProject> Active,
    int ActiveTotal,
    int CompletedTotal,
    IReadOnlyList<TerritoryProject>? Proposed,
    int? ProposedTotal);

/// <summary>Resumo de lista: o que a pessoa precisa para escolher abrir.</summary>
public sealed record ProjectSummaryView(
    TerritoryProject Project,
    int ParticipantCount,
    int OpenNeedCount,
    int StepCount,
    int StepsDone,
    ProjectRole? MyRole);

/// <summary>Projeto com nomes e títulos resolvidos e o que quem pede pode fazer.</summary>
public sealed record ProjectDetailView(
    TerritoryProject Project,
    IReadOnlyList<ProjectParticipantView> Participants,
    IReadOnlyList<ProjectContributionView> Contributions,
    IReadOnlyList<ProjectLinkView> Links,
    IReadOnlyList<ProjectUpdateView> Updates,
    ProjectRole? MyRole,
    bool CanManage,
    bool CanDecide,
    bool CanJoin);

/// <summary>
/// Projetos do Território (FASE63, ADR-026). Morador verificado cria; responsável organiza; membro participa e
/// oferece contribuição; curadoria eleita decide o comunitário que pede o fundo e arquiva. Governança
/// proporcional: nenhum outro projeto passa por aprovação. Nenhum valor é movimentado aqui.
/// </summary>
public sealed class TerritoryProjectService
{
    public const int MaxParticipants = 500;
    public const int MaxSteps = 200;
    public const int MaxNeeds = 100;
    public const int MaxContributions = 500;
    public const int MaxLinks = 100;
    public const int MaxUpdates = 1000;
    private const int SaveAttempts = 3;

    private readonly ITerritoryProjectStore _store;
    private readonly AccessEvaluator _access;
    private readonly IUserRepository _users;
    private readonly IMapRepository _map;
    private readonly ITerritoryEventRepository _events;
    private readonly IDemandRepository _demands;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IVotingRepository _votings;
    private readonly INaturalAssetRepository _naturalAssets;
    private readonly IHealthAlertRepository _alerts;
    private readonly Func<DateTime> _clock;

    public TerritoryProjectService(
        ITerritoryProjectStore store,
        AccessEvaluator access,
        IUserRepository users,
        IMapRepository map,
        ITerritoryEventRepository events,
        IDemandRepository demands,
        IGroupBuyRepository groupBuys,
        IVotingRepository votings,
        INaturalAssetRepository naturalAssets,
        IHealthAlertRepository alerts,
        Func<DateTime>? clock = null,
        IUserBlockRepository? blocks = null)
    {
        _blocks = blocks;
        _store = store;
        _access = access;
        _users = users;
        _map = map;
        _events = events;
        _demands = demands;
        _groupBuys = groupBuys;
        _votings = votings;
        _naturalAssets = naturalAssets;
        _alerts = alerts;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    // ---------------------------------------------------------------- leitura

    public async Task<(IReadOnlyList<ProjectSummaryView> Items, int Total)> ListAsync(
        Guid? viewerUserId,
        Guid territoryId,
        IReadOnlyCollection<ProjectStatus>? statuses,
        ProjectCategory? category,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var isResident = viewerUserId is { } v && await _access.IsResidentAsync(v, territoryId, cancellationToken);
        var isCurator = viewerUserId is { } c && await IsCuratorAsync(c, territoryId, cancellationToken);
        var requested = statuses is { Count: > 0 } ? statuses : new[] { ProjectStatus.Active };
        var wanted = requested
            .Where(s => s != ProjectStatus.Proposed || isCurator)
            .Distinct()
            .ToList();
        if (wanted.Count == 0)
        {
            // Quem não é da curadoria pedindo só os propostos vê os que ela mesma propôs.
            if (viewerUserId is { } proposer && requested.Contains(ProjectStatus.Proposed))
            {
                var own = (await _store.ListByParticipantAsync(proposer, territoryId, cancellationToken))
                    .Where(p => p.Status == ProjectStatus.Proposed && p.IsLead(proposer)
                        && (category is null || p.Category == category))
                    .ToList();
                return (own.Skip(Math.Max(0, skip)).Take(Math.Clamp(take, 1, 50)).Select(p => Summary(p, proposer)).ToList(), own.Count);
            }

            return (Array.Empty<ProjectSummaryView>(), 0);
        }

        var (items, total) = await _store.ListAsync(
            territoryId,
            new TerritoryProjectQuery(wanted, category, isResident || isCurator, Math.Max(0, skip), Math.Clamp(take, 1, 50)),
            cancellationToken);
        return (items.Select(p => Summary(p, viewerUserId)).ToList(), total);
    }

    public async Task<IReadOnlyList<ProjectSummaryView>> ListMineAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var mine = await _store.ListByParticipantAsync(userId, territoryId, cancellationToken);
        return mine.Select(p => Summary(p, userId)).ToList();
    }

    public async Task<ProjectResult> GetAsync(Guid? viewerUserId, Guid territoryId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _store.GetAsync(projectId, cancellationToken);
        if (project is null || project.TerritoryId != territoryId || !await CanSeeAsync(project, viewerUserId, cancellationToken))
        {
            return ProjectResult.Fail(ProjectError.NotFound, "not_found");
        }

        return ProjectResult.Ok(await DetailAsync(project, viewerUserId, cancellationToken));
    }

    /// <summary>
    /// O que o read model dos Insights (FASE64) pode considerar para quem vê: os totais por situação vêm do filtro
    /// inteiro (não de uma página); a lista de ativos traz até <paramref name="activeSample"/> projetos para olhar
    /// necessidades e categorias. Propostos só para a curadoria (senão nulos).
    /// </summary>
    public async Task<ProjectInsightSource> ListForInsightsAsync(
        Guid? viewerUserId, Guid territoryId, CancellationToken cancellationToken, int activeSample = 100)
    {
        var isResident = viewerUserId is { } v && await _access.IsResidentAsync(v, territoryId, cancellationToken);
        var isCurator = viewerUserId is { } c && await IsCuratorAsync(c, territoryId, cancellationToken);
        var residents = isResident || isCurator;
        var (active, activeTotal) = await _store.ListAsync(
            territoryId, new TerritoryProjectQuery(new[] { ProjectStatus.Active }, null, residents, 0, activeSample), cancellationToken);
        var (_, completedTotal) = await _store.ListAsync(
            territoryId, new TerritoryProjectQuery(new[] { ProjectStatus.Completed }, null, residents, 0, 1), cancellationToken);
        IReadOnlyList<TerritoryProject>? proposed = null;
        int? proposedTotal = null;
        if (isCurator)
        {
            var (items, total) = await _store.ListAsync(
                territoryId, new TerritoryProjectQuery(new[] { ProjectStatus.Proposed }, null, true, 0, 5), cancellationToken);
            proposed = items;
            proposedTotal = total;
        }

        return new ProjectInsightSource(active, activeTotal, completedTotal, proposed, proposedTotal);
    }

    // ---------------------------------------------------------------- criar e editar

    public async Task<ProjectResult> CreateAsync(Guid userId, Guid territoryId, CreateProjectInput input, CancellationToken cancellationToken)
    {
        if (!await _access.IsResidentAsync(userId, territoryId, cancellationToken))
        {
            return ProjectResult.Fail(ProjectError.Forbidden, "residents_only");
        }

        var invalid = Validate(input.Title, input.Objective, input.Justification, input.Latitude, input.Longitude)
            ?? Check(input.Origin != ProjectOrigin.Organization || !string.IsNullOrWhiteSpace(input.OrganizationName), "organization_name_required")
            ?? Check(input.OrganizationName is null || input.OrganizationName.Trim().Length <= 120, "organization_name_too_long")
            ?? Check(input.FundRequestNote is null || input.FundRequestNote.Trim().Length <= 1000, "fund_note_too_long")
            ?? Check(Enum.IsDefined(input.Category) && Enum.IsDefined(input.Origin) && Enum.IsDefined(input.Visibility), "invalid_enum");
        if (invalid is not null)
        {
            return ProjectResult.Fail(ProjectError.Invalid, invalid);
        }

        if (input.PlaceMapEntityId is { } placeId && !await PlaceInTerritoryAsync(placeId, territoryId, cancellationToken))
        {
            return ProjectResult.Fail(ProjectError.Invalid, "place_not_in_territory");
        }

        var now = _clock();
        // Governança proporcional: só o comunitário que pede o fundo espera a curadoria.
        var needsApproval = input.Origin == ProjectOrigin.Community && input.RequestsTerritoryFund;
        var project = new TerritoryProject
        {
            Id = Guid.NewGuid(),
            TerritoryId = territoryId,
            Title = input.Title.Trim(),
            Objective = input.Objective.Trim(),
            Justification = Clean(input.Justification),
            Category = input.Category,
            Origin = input.Origin,
            OrganizationName = input.Origin == ProjectOrigin.Organization ? Clean(input.OrganizationName) : null,
            RequestsTerritoryFund = input.RequestsTerritoryFund,
            FundRequestNote = input.RequestsTerritoryFund ? Clean(input.FundRequestNote) : null,
            Visibility = input.Visibility,
            Latitude = input.Latitude,
            Longitude = input.Longitude,
            PlaceMapEntityId = input.PlaceMapEntityId,
            Status = needsApproval ? ProjectStatus.Proposed : ProjectStatus.Active,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = 1,
            Participants = { new ProjectParticipant { UserId = userId, Role = ProjectRole.Lead, JoinedAtUtc = now } },
            Updates = { NewUpdate(ProjectUpdateKind.Created, userId, needsApproval ? "proposed" : "active", null, now) }
        };
        await _store.AddAsync(project, cancellationToken);
        return ProjectResult.Ok(await DetailAsync(project, userId, cancellationToken));
    }

    public async Task<ProjectResult> UpdateAsync(
        Guid userId, Guid territoryId, Guid projectId, UpdateProjectInput input, CancellationToken cancellationToken)
    {
        var project = await _store.GetAsync(projectId, cancellationToken);
        if (project is null || project.TerritoryId != territoryId)
        {
            return ProjectResult.Fail(ProjectError.NotFound, "not_found");
        }

        if (!project.IsLead(userId))
        {
            return ProjectResult.Fail(ProjectError.Forbidden, "leads_only");
        }

        if (project.IsClosed)
        {
            return ProjectResult.Fail(ProjectError.Conflict, "project_closed");
        }

        if (project.Version != input.Version)
        {
            return ProjectResult.Fail(ProjectError.VersionConflict, "stale_version");
        }

        var invalid = Validate(input.Title, input.Objective, input.Justification, input.Latitude, input.Longitude)
            ?? Check(Enum.IsDefined(input.Category) && Enum.IsDefined(input.Visibility), "invalid_enum");
        if (invalid is not null)
        {
            return ProjectResult.Fail(ProjectError.Invalid, invalid);
        }

        if (input.PlaceMapEntityId is { } placeId && !await PlaceInTerritoryAsync(placeId, territoryId, cancellationToken))
        {
            return ProjectResult.Fail(ProjectError.Invalid, "place_not_in_territory");
        }

        project.Title = input.Title.Trim();
        project.Objective = input.Objective.Trim();
        project.Justification = Clean(input.Justification);
        project.Category = input.Category;
        project.Visibility = input.Visibility;
        project.Latitude = input.Latitude;
        project.Longitude = input.Longitude;
        project.PlaceMapEntityId = input.PlaceMapEntityId;
        project.UpdatedAtUtc = _clock();
        if (!await _store.SaveAsync(project, input.Version, cancellationToken))
        {
            return ProjectResult.Fail(ProjectError.VersionConflict, "stale_version");
        }

        return ProjectResult.Ok(await DetailAsync(project, userId, cancellationToken));
    }

    // ---------------------------------------------------------------- pessoas

    public Task<ProjectResult> JoinAsync(Guid userId, Guid territoryId, Guid projectId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, async (project, now) =>
        {
            if (await _access.GetRoleAsync(userId, territoryId, cancellationToken) is null)
            {
                return Fail(ProjectError.Forbidden, "members_only");
            }

            if (project.Status != ProjectStatus.Active)
            {
                return Fail(ProjectError.Conflict, "project_not_active");
            }

            if (project.ParticipantOf(userId) is not null)
            {
                return Done(changed: false);
            }

            if (project.Participants.Count >= MaxParticipants)
            {
                return Fail(ProjectError.Invalid, "too_many_participants");
            }

            project.Participants.Add(new ProjectParticipant { UserId = userId, Role = ProjectRole.Participant, JoinedAtUtc = now });
            return Done();
        }, cancellationToken);

    public Task<ProjectResult> LeaveAsync(Guid userId, Guid territoryId, Guid projectId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, _) =>
        {
            var me = project.ParticipantOf(userId);
            if (me is null)
            {
                return Task.FromResult(Done(changed: false));
            }

            if (me.Role == ProjectRole.Lead && project.Participants.Count(p => p.Role == ProjectRole.Lead) == 1)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "last_lead"));
            }

            project.Participants.Remove(me);
            foreach (var step in project.Steps.Where(s => s.AssigneeUserId == userId && s.Status != ProjectStepStatus.Done))
            {
                step.AssigneeUserId = null;
            }

            return Task.FromResult(Done());
        }, cancellationToken);

    /// <summary>Responsável muda o papel de alguém do projeto. Não deixa o projeto sem responsável.</summary>
    public Task<ProjectResult> SetRoleAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid targetUserId, ProjectRole role, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, _) =>
        {
            if (!project.IsLead(userId))
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "leads_only"));
            }

            if (!Enum.IsDefined(role))
            {
                return Task.FromResult(Fail(ProjectError.Invalid, "invalid_enum"));
            }

            var target = project.ParticipantOf(targetUserId);
            if (target is null)
            {
                return Task.FromResult(Fail(ProjectError.NotFound, "participant_not_found"));
            }

            if (target.Role == ProjectRole.Lead && role != ProjectRole.Lead
                && project.Participants.Count(p => p.Role == ProjectRole.Lead) == 1)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "last_lead"));
            }

            target.Role = role;
            return Task.FromResult(Done());
        }, cancellationToken);

    public Task<ProjectResult> RemoveParticipantAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid targetUserId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, _) =>
        {
            if (!project.IsLead(userId))
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "leads_only"));
            }

            var target = project.ParticipantOf(targetUserId);
            if (target is null)
            {
                return Task.FromResult(Done(changed: false));
            }

            if (target.Role == ProjectRole.Lead && project.Participants.Count(p => p.Role == ProjectRole.Lead) == 1)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "last_lead"));
            }

            project.Participants.Remove(target);
            foreach (var step in project.Steps.Where(s => s.AssigneeUserId == targetUserId && s.Status != ProjectStepStatus.Done))
            {
                step.AssigneeUserId = null;
            }

            return Task.FromResult(Done());
        }, cancellationToken);

    // ---------------------------------------------------------------- etapas

    public Task<ProjectResult> AddStepAsync(
        Guid userId, Guid territoryId, Guid projectId, AddStepInput input, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, _) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return Task.FromResult(guard.Value);
            }

            var invalid = Text(input.Title, 3, 140, "title")
                ?? Check(Enum.IsDefined(input.Kind), "invalid_enum")
                ?? Check(project.Steps.Count < MaxSteps, "too_many_steps")
                ?? Check(input.AssigneeUserId is null || project.ParticipantOf(input.AssigneeUserId.Value) is not null, "assignee_not_participant")
                ?? Check(input.DependsOnStepId is null || project.Steps.Any(s => s.Id == input.DependsOnStepId), "dependency_not_found");
            if (invalid is not null)
            {
                return Task.FromResult(Fail(ProjectError.Invalid, invalid));
            }

            project.Steps.Add(new ProjectStep
            {
                Id = Guid.NewGuid(),
                Kind = input.Kind,
                Title = input.Title.Trim(),
                Order = project.Steps.Count == 0 ? 1 : project.Steps.Max(s => s.Order) + 1,
                DueAtUtc = input.DueAtUtc is { } due ? DateTime.SpecifyKind(due, DateTimeKind.Utc) : null,
                AssigneeUserId = input.AssigneeUserId,
                DependsOnStepId = input.DependsOnStepId,
                Status = ProjectStepStatus.Open
            });
            return Task.FromResult(Done());
        }, cancellationToken);

    /// <summary>Responsável ou quem recebeu a tarefa muda a situação. Concluir exige a dependência concluída.</summary>
    public Task<ProjectResult> SetStepStatusAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid stepId, ProjectStepStatus status, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            if (project.Status != ProjectStatus.Active)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "project_not_active"));
            }

            var step = project.Steps.FirstOrDefault(s => s.Id == stepId);
            if (step is null)
            {
                return Task.FromResult(Fail(ProjectError.NotFound, "step_not_found"));
            }

            // Quem recebeu a tarefa só a muda enquanto está no projeto.
            if (!project.IsLead(userId) && (step.AssigneeUserId != userId || project.ParticipantOf(userId) is null))
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "leads_or_assignee_only"));
            }

            if (!Enum.IsDefined(status))
            {
                return Task.FromResult(Fail(ProjectError.Invalid, "invalid_enum"));
            }

            if (step.Status == status)
            {
                return Task.FromResult(Done(changed: false));
            }

            if (status == ProjectStepStatus.Done && step.DependsOnStepId is { } dependency
                && project.Steps.FirstOrDefault(s => s.Id == dependency) is { Status: not ProjectStepStatus.Done and not ProjectStepStatus.Cancelled })
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "dependency_open"));
            }

            step.Status = status;
            step.CompletedAtUtc = status == ProjectStepStatus.Done ? now : null;
            if (status == ProjectStepStatus.Done)
            {
                project.Updates.Add(NewUpdate(ProjectUpdateKind.StepDone, userId, step.Title, null, now));
            }

            return Task.FromResult(Done());
        }, cancellationToken);

    // ---------------------------------------------------------------- necessidades e contribuições

    public Task<ProjectResult> AddNeedAsync(
        Guid userId, Guid territoryId, Guid projectId, AddNeedInput input, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return Task.FromResult(guard.Value);
            }

            var invalid = Text(input.Title, 3, 140, "title")
                ?? Check(input.Description is null || input.Description.Trim().Length <= 1000, "description_too_long")
                ?? Check(Enum.IsDefined(input.Kind), "invalid_enum")
                ?? Check(decimal.Round(input.Quantity, 2) > 0 && input.Quantity <= 1_000_000, "invalid_quantity")
                ?? Check(input.Unit is null || input.Unit.Trim().Length <= 30, "unit_too_long")
                ?? Check(project.Needs.Count < MaxNeeds, "too_many_needs");
            if (invalid is not null)
            {
                return Task.FromResult(Fail(ProjectError.Invalid, invalid));
            }

            project.Needs.Add(new ProjectNeed
            {
                Id = Guid.NewGuid(),
                Kind = input.Kind,
                Title = input.Title.Trim(),
                Description = Clean(input.Description),
                Quantity = decimal.Round(input.Quantity, 2),
                Unit = Clean(input.Unit),
                Status = ProjectNeedStatus.Open,
                CreatedAtUtc = now
            });
            return Task.FromResult(Done());
        }, cancellationToken);

    public Task<ProjectResult> CancelNeedAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid needId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return Task.FromResult(guard.Value);
            }

            var need = project.Needs.FirstOrDefault(n => n.Id == needId);
            if (need is null)
            {
                return Task.FromResult(Fail(ProjectError.NotFound, "need_not_found"));
            }

            if (need.Status == ProjectNeedStatus.Cancelled)
            {
                return Task.FromResult(Done(changed: false));
            }

            need.Status = ProjectNeedStatus.Cancelled;
            foreach (var offer in project.Contributions.Where(c => c.NeedId == needId && c.Status == ProjectContributionStatus.Offered))
            {
                offer.Status = ProjectContributionStatus.Declined;
                offer.DecidedAtUtc = now;
            }

            return Task.FromResult(Done());
        }, cancellationToken);

    /// <summary>Membro oferece contribuição (para uma necessidade aberta ou em geral). Uma oferta aberta por necessidade.</summary>
    public Task<ProjectResult> OfferContributionAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid? needId, string description, decimal? quantity, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, async (project, now) =>
        {
            if (await _access.GetRoleAsync(userId, territoryId, cancellationToken) is null)
            {
                return Fail(ProjectError.Forbidden, "members_only");
            }

            if (project.Status != ProjectStatus.Active)
            {
                return Fail(ProjectError.Conflict, "project_not_active");
            }

            var invalid = Text(description, 3, 1000, "description")
                ?? Check(quantity is null || (decimal.Round(quantity.Value, 2) > 0 && quantity <= 1_000_000), "invalid_quantity")
                ?? Check(project.Contributions.Count < MaxContributions, "too_many_contributions");
            if (invalid is not null)
            {
                return Fail(ProjectError.Invalid, invalid);
            }

            if (needId is { } id)
            {
                var need = project.Needs.FirstOrDefault(n => n.Id == id);
                if (need is null)
                {
                    return Fail(ProjectError.NotFound, "need_not_found");
                }

                if (need.Status != ProjectNeedStatus.Open)
                {
                    return Fail(ProjectError.Conflict, "need_not_open");
                }

                if (project.Contributions.Any(c => c.NeedId == id && c.UserId == userId && c.Status == ProjectContributionStatus.Offered))
                {
                    return Fail(ProjectError.Conflict, "already_offered");
                }
            }

            project.Contributions.Add(new ProjectContribution
            {
                Id = Guid.NewGuid(),
                NeedId = needId,
                UserId = userId,
                Description = description.Trim(),
                Quantity = quantity is { } q ? decimal.Round(q, 2) : null,
                Status = ProjectContributionStatus.Offered,
                CreatedAtUtc = now
            });
            return Done();
        }, cancellationToken);

    /// <summary>Responsável confirma (soma na necessidade e a pessoa entra no projeto) ou recusa uma oferta.</summary>
    public Task<ProjectResult> DecideContributionAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid contributionId, bool confirm, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return Task.FromResult(guard.Value);
            }

            var contribution = project.Contributions.FirstOrDefault(c => c.Id == contributionId);
            if (contribution is null)
            {
                return Task.FromResult(Fail(ProjectError.NotFound, "contribution_not_found"));
            }

            if (contribution.Status != ProjectContributionStatus.Offered)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "already_decided"));
            }

            if (confirm && project.ParticipantOf(contribution.UserId) is null && project.Participants.Count >= MaxParticipants)
            {
                // Confirmar põe a pessoa no projeto: sem vaga, não confirma pela metade.
                return Task.FromResult(Fail(ProjectError.Conflict, "too_many_participants"));
            }

            contribution.Status = confirm ? ProjectContributionStatus.Confirmed : ProjectContributionStatus.Declined;
            contribution.DecidedAtUtc = now;
            if (!confirm)
            {
                return Task.FromResult(Done());
            }

            if (contribution.NeedId is { } needId && project.Needs.FirstOrDefault(n => n.Id == needId) is { } need)
            {
                // Sem quantidade: cobre o que faltava (nunca diminui o que já estava coberto).
                need.CoveredQuantity += contribution.Quantity ?? Math.Max(0, need.Quantity - need.CoveredQuantity);
                if (need.CoveredQuantity >= need.Quantity && need.Status == ProjectNeedStatus.Open)
                {
                    need.Status = ProjectNeedStatus.Covered;
                }
            }

            if (project.ParticipantOf(contribution.UserId) is null)
            {
                project.Participants.Add(new ProjectParticipant { UserId = contribution.UserId, Role = ProjectRole.Participant, JoinedAtUtc = now });
            }

            project.Updates.Add(NewUpdate(ProjectUpdateKind.ContributionConfirmed, userId, contribution.Description, null, now));
            return Task.FromResult(Done());
        }, cancellationToken);

    public Task<ProjectResult> WithdrawContributionAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid contributionId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            var contribution = project.Contributions.FirstOrDefault(c => c.Id == contributionId);
            if (contribution is null || contribution.UserId != userId)
            {
                return Task.FromResult(Fail(ProjectError.NotFound, "contribution_not_found"));
            }

            if (contribution.Status != ProjectContributionStatus.Offered)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "already_decided"));
            }

            contribution.Status = ProjectContributionStatus.Withdrawn;
            contribution.DecidedAtUtc = now;
            return Task.FromResult(Done());
        }, cancellationToken);

    // ---------------------------------------------------------------- vínculos

    public Task<ProjectResult> AddLinkAsync(
        Guid userId, Guid territoryId, Guid projectId, ProjectLinkKind kind, Guid targetId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, async (project, now) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return guard.Value;
            }

            if (!Enum.IsDefined(kind))
            {
                return Fail(ProjectError.Invalid, "invalid_enum");
            }

            if (project.Links.Any(l => l.Kind == kind && l.TargetId == targetId))
            {
                return Done(changed: false);
            }

            if (project.Links.Count >= MaxLinks)
            {
                return Fail(ProjectError.Invalid, "too_many_links");
            }

            var target = await ResolveTargetAsync(kind, targetId, cancellationToken);
            if (target is null)
            {
                return Fail(ProjectError.TargetNotFound, "target_not_found");
            }

            if (target.Value.TerritoryId != territoryId)
            {
                return Fail(ProjectError.Invalid, "target_other_territory");
            }

            project.Links.Add(new ProjectLink
            {
                Id = Guid.NewGuid(),
                Kind = kind,
                TargetId = targetId,
                CreatedByUserId = userId,
                CreatedAtUtc = now
            });
            return Done();
        }, cancellationToken);

    public Task<ProjectResult> RemoveLinkAsync(
        Guid userId, Guid territoryId, Guid projectId, Guid linkId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, _) =>
        {
            var guard = LeadOfOpenProject(project, userId);
            if (guard is not null)
            {
                return Task.FromResult(guard.Value);
            }

            var removed = project.Links.RemoveAll(l => l.Id == linkId);
            return Task.FromResult(Done(changed: removed > 0));
        }, cancellationToken);

    // ---------------------------------------------------------------- linha do tempo e encerramento

    /// <summary>Quem participa registra nota ou evidência. Nada da linha do tempo é apagado.</summary>
    public Task<ProjectResult> AddUpdateAsync(
        Guid userId, Guid territoryId, Guid projectId, ProjectUpdateKind kind, string text, string? evidenceUrl,
        CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            if (project.ParticipantOf(userId) is null)
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "participants_only"));
            }

            if (project.Status is not (ProjectStatus.Active or ProjectStatus.Completed))
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "project_not_active"));
            }

            var invalid = Check(kind is ProjectUpdateKind.Note or ProjectUpdateKind.Evidence, "invalid_kind")
                ?? Text(text, 2, 2000, "text")
                ?? Check(evidenceUrl is null || IsHttpsUrl(evidenceUrl), "invalid_evidence_url")
                ?? Check(project.Updates.Count < MaxUpdates, "too_many_updates");
            if (invalid is not null)
            {
                return Task.FromResult(Fail(ProjectError.Invalid, invalid));
            }

            project.Updates.Add(NewUpdate(kind, userId, text.Trim(), Clean(evidenceUrl), now));
            return Task.FromResult(Done());
        }, cancellationToken);

    public Task<ProjectResult> CompleteAsync(
        Guid userId, Guid territoryId, Guid projectId, string outcome, string? learnings, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            if (!project.IsLead(userId))
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "leads_only"));
            }

            if (project.Status != ProjectStatus.Active)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "project_not_active"));
            }

            var invalid = Text(outcome, 3, 2000, "outcome")
                ?? Check(learnings is null || learnings.Trim().Length <= 4000, "learnings_too_long");
            if (invalid is not null)
            {
                return Task.FromResult(Fail(ProjectError.Invalid, invalid));
            }

            project.Status = ProjectStatus.Completed;
            project.ClosedAtUtc = now;
            project.OutcomeSummary = outcome.Trim();
            project.Learnings = Clean(learnings);
            project.Updates.Add(NewUpdate(ProjectUpdateKind.StatusChanged, userId, "completed", null, now));
            return Task.FromResult(Done());
        }, cancellationToken);

    public Task<ProjectResult> CancelAsync(
        Guid userId, Guid territoryId, Guid projectId, string reason, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, (project, now) =>
        {
            if (!project.IsLead(userId))
            {
                return Task.FromResult(Fail(ProjectError.Forbidden, "leads_only"));
            }

            if (project.IsClosed)
            {
                return Task.FromResult(Fail(ProjectError.Conflict, "project_closed"));
            }

            var invalid = Text(reason, 3, 1000, "reason");
            if (invalid is not null)
            {
                return Task.FromResult(Fail(ProjectError.Invalid, invalid));
            }

            Close(project, ProjectStatus.Cancelled, reason.Trim(), now);
            project.Updates.Add(NewUpdate(ProjectUpdateKind.StatusChanged, userId, "cancelled", null, now));
            return Task.FromResult(Done());
        }, cancellationToken);

    /// <summary>Curadoria eleita (ou administração) aprova ou recusa o comunitário que pede o fundo.</summary>
    public Task<ProjectResult> DecideAsync(
        Guid userId, Guid territoryId, Guid projectId, bool approve, string? reason, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, async (project, now) =>
        {
            if (!await IsCuratorAsync(userId, territoryId, cancellationToken))
            {
                return Fail(ProjectError.Forbidden, "curators_only");
            }

            if (project.Status != ProjectStatus.Proposed)
            {
                return Fail(ProjectError.Conflict, "already_decided");
            }

            if (!approve)
            {
                var invalid = Text(reason, 3, 1000, "reason");
                if (invalid is not null)
                {
                    return Fail(ProjectError.Invalid, invalid);
                }

                Close(project, ProjectStatus.Cancelled, reason!.Trim(), now);
            }
            else
            {
                project.Status = ProjectStatus.Active;
            }

            project.Updates.Add(NewUpdate(ProjectUpdateKind.Decision, userId, approve ? "approved" : "rejected", null, now));
            if (approve && Clean(reason) is { } note)
            {
                project.Updates.Add(NewUpdate(ProjectUpdateKind.Note, userId, note, null, now));
            }

            return Done();
        }, cancellationToken);

    /// <summary>Curadoria arquiva projeto encerrado (sai das listas; continua consultável pelo link).</summary>
    public Task<ProjectResult> ArchiveAsync(Guid userId, Guid territoryId, Guid projectId, CancellationToken cancellationToken) =>
        MutateAsync(userId, territoryId, projectId, async (project, now) =>
        {
            if (!await IsCuratorAsync(userId, territoryId, cancellationToken))
            {
                return Fail(ProjectError.Forbidden, "curators_only");
            }

            if (project.Status is not (ProjectStatus.Completed or ProjectStatus.Cancelled))
            {
                return Fail(ProjectError.Conflict, "project_not_closed");
            }

            project.Status = ProjectStatus.Archived;
            project.Updates.Add(NewUpdate(ProjectUpdateKind.StatusChanged, userId, "archived", null, now));
            return Done();
        }, cancellationToken);

    // ---------------------------------------------------------------- exclusão de conta (LGPD)

    /// <summary>
    /// Exclusão de conta: a pessoa sai de todos os projetos (em qualquer território), as ofertas de contribuição em
    /// aberto são retiradas e as tarefas dela ficam sem responsável. Se era a única responsável, a responsabilidade
    /// passa para quem está há mais tempo (colaboradores primeiro); se não sobrou ninguém, o projeto em andamento é
    /// cancelado. A linha do tempo fica (o nome da conta é anonimizado à parte). Devolve (saídas, cancelados).
    /// </summary>
    public async Task<ProjectRetirement> RetireAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        int left = 0, cancelled = 0, unfinished = 0;
        foreach (var listed in await _store.ListInvolvingAsync(userId, cancellationToken))
        {
            var done = false;
            for (var attempt = 0; attempt < SaveAttempts && !done; attempt++)
            {
                var project = await _store.GetAsync(listed.Id, cancellationToken);
                if (project is null)
                {
                    done = true;
                    break;
                }

                var now = _clock();
                var version = project.Version;
                var changed = false;
                var wasCancelled = false;
                foreach (var offer in project.Contributions.Where(c => c.UserId == userId && c.Status == ProjectContributionStatus.Offered))
                {
                    offer.Status = ProjectContributionStatus.Withdrawn;
                    offer.DecidedAtUtc = now;
                    changed = true;
                }

                // Tarefas atribuídas à pessoa ficam sem responsável mesmo que ela já tenha saído do projeto antes.
                foreach (var step in project.Steps.Where(x => x.AssigneeUserId == userId))
                {
                    step.AssigneeUserId = null;
                    changed = true;
                }

                if (project.ParticipantOf(userId) is { } me)
                {
                    project.Participants.Remove(me);
                    if (me.Role == ProjectRole.Lead && project.Participants.All(x => x.Role != ProjectRole.Lead))
                    {
                        var heir = project.Participants
                            .OrderBy(x => x.Role == ProjectRole.Collaborator ? 0 : 1)
                            .ThenBy(x => x.JoinedAtUtc)
                            .FirstOrDefault();
                        if (heir is not null)
                        {
                            heir.Role = ProjectRole.Lead;
                        }
                        else if (!project.IsClosed)
                        {
                            Close(project, ProjectStatus.Cancelled, "account_deleted", now);
                            project.Updates.Add(NewUpdate(ProjectUpdateKind.StatusChanged, userId, "cancelled", null, now));
                            wasCancelled = true;
                        }
                    }

                    changed = true;
                }

                if (!changed)
                {
                    done = true;
                    break;
                }

                project.UpdatedAtUtc = now;
                if (await _store.SaveAsync(project, version, cancellationToken))
                {
                    left++;
                    if (wasCancelled) cancelled++;
                    done = true;
                }
            }

            // Edições simultâneas venceram as tentativas: a exclusão da conta precisa tentar de novo.
            if (!done) unfinished++;
        }

        return new ProjectRetirement(left, cancelled, unfinished);
    }

    // ---------------------------------------------------------------- apoio

    private readonly record struct Step(ProjectError Error, string? Code, bool Changed);

    private static Step Done(bool changed = true) => new(ProjectError.None, null, changed);

    private static Step Fail(ProjectError error, string code) => new(error, code, false);

    /// <summary>
    /// Carrega, confere que quem pede vê o projeto, aplica e grava com a versão lida. Se outra gravação chegou antes, recarrega e tenta de novo
    /// (a regra roda outra vez sobre o estado novo).
    /// </summary>
    private async Task<ProjectResult> MutateAsync(
        Guid userId,
        Guid territoryId,
        Guid projectId,
        Func<TerritoryProject, DateTime, Task<Step>> apply,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < SaveAttempts; attempt++)
        {
            var project = await _store.GetAsync(projectId, cancellationToken);
            // Quem não vê o projeto não descobre nada dele por uma ação (nem por uma resposta "sem mudança").
            if (project is null || project.TerritoryId != territoryId || !await CanSeeAsync(project, userId, cancellationToken))
            {
                return ProjectResult.Fail(ProjectError.NotFound, "not_found");
            }

            var now = _clock();
            var version = project.Version;
            var step = await apply(project, now);
            if (step.Error != ProjectError.None)
            {
                return ProjectResult.Fail(step.Error, step.Code ?? "error");
            }

            if (!step.Changed)
            {
                return ProjectResult.Ok(await DetailAsync(project, userId, cancellationToken));
            }

            project.UpdatedAtUtc = now;
            if (await _store.SaveAsync(project, version, cancellationToken))
            {
                return ProjectResult.Ok(await DetailAsync(project, userId, cancellationToken));
            }
        }

        return ProjectResult.Fail(ProjectError.VersionConflict, "busy");
    }

    private static Step? LeadOfOpenProject(TerritoryProject project, Guid userId)
    {
        if (!project.IsLead(userId))
        {
            return Fail(ProjectError.Forbidden, "leads_only");
        }

        return project.IsClosed ? Fail(ProjectError.Conflict, "project_closed") : null;
    }

    private static void Close(TerritoryProject project, ProjectStatus status, string reason, DateTime now)
    {
        project.Status = status;
        project.ClosedAtUtc = now;
        project.CloseReason = reason;
        foreach (var offer in project.Contributions.Where(c => c.Status == ProjectContributionStatus.Offered))
        {
            offer.Status = ProjectContributionStatus.Declined;
            offer.DecidedAtUtc = now;
        }
    }

    private Task<bool> IsCuratorAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        _access.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken);

    private async Task<bool> CanSeeAsync(TerritoryProject project, Guid? viewerUserId, CancellationToken cancellationToken)
    {
        if (viewerUserId is { } viewer && project.ParticipantOf(viewer) is not null)
        {
            return true;
        }

        if (project.Status == ProjectStatus.Proposed)
        {
            return viewerUserId is { } c && await IsCuratorAsync(c, project.TerritoryId, cancellationToken);
        }

        if (project.Visibility == ProjectVisibility.ResidentsOnly)
        {
            return viewerUserId is { } r
                && (await _access.IsResidentAsync(r, project.TerritoryId, cancellationToken)
                    || await IsCuratorAsync(r, project.TerritoryId, cancellationToken));
        }

        return true;
    }

    private async Task<bool> PlaceInTerritoryAsync(Guid placeId, Guid territoryId, CancellationToken cancellationToken)
    {
        var place = await _map.GetByIdAsync(placeId, cancellationToken);
        return place is not null && place.TerritoryId == territoryId && place.Status != MapEntityStatus.Rejected;
    }

    /// <summary>Quem pode ver o alvo de um vínculo, pelas regras do domínio de origem.</summary>
    private readonly IUserBlockRepository? _blocks;

    private enum LinkAudience
    {
        Everyone = 0,
        /// <summary>Membros do território com conta (pedidos, compras coletivas e votações não aparecem para quem é de fora).</summary>
        Members = 1,
        Residents = 2,
        Curators = 3
    }

    /// <summary>Território, título e público do alvo de um vínculo; nulo se não existe.</summary>
    private async Task<(Guid TerritoryId, string Title, LinkAudience Audience, Guid? OwnerUserId)?> ResolveTargetAsync(
        ProjectLinkKind kind, Guid targetId, CancellationToken cancellationToken)
    {
        switch (kind)
        {
            case ProjectLinkKind.Event:
                var evt = await _events.GetByIdAsync(targetId, cancellationToken);
                return evt is null ? null : (evt.TerritoryId, evt.Title, LinkAudience.Everyone, null);
            case ProjectLinkKind.Demand:
                var demand = await _demands.GetByIdAsync(targetId, cancellationToken);
                // Pedido cancelado some da lista de pedidos; aqui também fica indisponível.
                return demand is null || demand.Status == DemandStatus.Cancelled ? null : (demand.TerritoryId, demand.Title,
                    demand.Visibility == DemandVisibility.ResidentsOnly ? LinkAudience.Residents : LinkAudience.Members,
                    demand.CreatedByUserId);
            case ProjectLinkKind.GroupBuy:
                var groupBuy = await _groupBuys.GetByIdAsync(targetId, cancellationToken);
                return groupBuy is null ? null : (groupBuy.TerritoryId, groupBuy.Title, LinkAudience.Members, groupBuy.OrganizerUserId);
            case ProjectLinkKind.Voting:
                var voting = await _votings.GetByIdAsync(targetId, cancellationToken);
                return voting is null ? null : (voting.TerritoryId, voting.Title, voting.Visibility switch
                {
                    VotingVisibility.AllMembers => LinkAudience.Members,
                    VotingVisibility.ResidentsOnly => LinkAudience.Residents,
                    _ => LinkAudience.Curators
                }, null);
            case ProjectLinkKind.NaturalAsset:
                var asset = await _naturalAssets.GetByIdAsync(targetId, cancellationToken);
                return asset is null ? null : (asset.TerritoryId, asset.Name,
                    asset.Status == NaturalAssetStatus.Published ? LinkAudience.Everyone : LinkAudience.Curators, null);
            case ProjectLinkKind.Place:
                var place = await _map.GetByIdAsync(targetId, cancellationToken);
                return place is null || place.Status == MapEntityStatus.Rejected ? null : (place.TerritoryId, place.Name,
                    place.Visibility == MapEntityVisibility.ResidentsOnly ? LinkAudience.Residents : LinkAudience.Everyone, null);
            case ProjectLinkKind.Alert:
                var alert = await _alerts.GetByIdAsync(targetId, cancellationToken);
                return alert is null ? null : (alert.TerritoryId, alert.Title,
                    alert.Status == HealthAlertStatus.Validated ? LinkAudience.Everyone : LinkAudience.Curators, null);
            default:
                return null;
        }
    }

    private static ProjectSummaryView Summary(TerritoryProject project, Guid? viewerUserId) => new(
        project,
        project.Participants.Count,
        project.Needs.Count(n => n.Status == ProjectNeedStatus.Open),
        project.Steps.Count(s => s.Status != ProjectStepStatus.Cancelled),
        project.Steps.Count(s => s.Status == ProjectStepStatus.Done),
        viewerUserId is { } v ? project.ParticipantOf(v)?.Role : null);

    private async Task<ProjectDetailView> DetailAsync(TerritoryProject project, Guid? viewerUserId, CancellationToken cancellationToken)
    {
        var userIds = project.Participants.Select(p => p.UserId)
            .Concat(project.Contributions.Select(c => c.UserId))
            .Concat(project.Updates.Select(u => u.AuthorUserId))
            .Distinct()
            .ToList();
        var users = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _users.ListByIdsAsync(userIds, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        string Name(Guid id) => users.TryGetValue(id, out var name) ? name : string.Empty;

        var links = new List<ProjectLinkView>(project.Links.Count);
        bool? viewerIsResident = null;
        bool? viewerIsCurator = null;
        bool? viewerIsMember = null;
        HashSet<Guid>? blockedByViewer = null;
        foreach (var link in project.Links)
        {
            var target = await ResolveTargetAsync(link.Kind, link.TargetId, cancellationToken);
            // Alvo removido ou movido de território: o vínculo fica, como indisponível.
            var available = target is not null && target.Value.TerritoryId == project.TerritoryId;
            if (available && target!.Value.Audience != LinkAudience.Everyone)
            {
                // O título segue a regra de quem pode ver do domínio de origem (ex.: pedido "só moradores").
                viewerIsCurator ??= viewerUserId is { } linkViewer && await IsCuratorAsync(linkViewer, project.TerritoryId, cancellationToken);
                if (target.Value.Audience == LinkAudience.Members)
                {
                    viewerIsMember ??= viewerUserId is { } linkMember
                        && await _access.GetRoleAsync(linkMember, project.TerritoryId, cancellationToken) is not null;
                    available = viewerIsMember.Value || viewerIsCurator.Value;
                }
                else if (target.Value.Audience == LinkAudience.Residents)
                {
                    viewerIsResident ??= viewerUserId is { } linkResident && await _access.IsResidentAsync(linkResident, project.TerritoryId, cancellationToken);
                    available = viewerIsResident.Value || viewerIsCurator.Value;
                }
                else
                {
                    available = viewerIsCurator.Value;
                }
            }

            // Como nos pedidos e compras coletivas: quem bloqueou (ou foi bloqueado por) quem criou não vê o título.
            if (available && target!.Value.OwnerUserId is { } owner && viewerUserId is { } blockViewer && _blocks is not null)
            {
                blockedByViewer ??= (await _blocks.GetBlockedUserIdsAsync(blockViewer, cancellationToken)).ToHashSet();
                if (blockedByViewer.Contains(owner)) available = false;
            }

            links.Add(new ProjectLinkView(link, available ? target!.Value.Title : null, available));
        }

        var myRole = viewerUserId is { } v ? project.ParticipantOf(v)?.Role : null;
        var canDecide = viewerUserId is { } c && project.Status == ProjectStatus.Proposed
            && await IsCuratorAsync(c, project.TerritoryId, cancellationToken);
        var canJoin = viewerUserId is { } j && myRole is null && project.Status == ProjectStatus.Active
            && await _access.GetRoleAsync(j, project.TerritoryId, cancellationToken) is not null;

        return new ProjectDetailView(
            project,
            project.Participants.Select(p => new ProjectParticipantView(p.UserId, Name(p.UserId), p.Role, p.JoinedAtUtc)).ToList(),
            project.Contributions
                .Where(c => myRole == ProjectRole.Lead || c.UserId == viewerUserId || c.Status == ProjectContributionStatus.Confirmed)
                .Select(c => new ProjectContributionView(c, Name(c.UserId)))
                .ToList(),
            links,
            project.Updates
                .Select((u, index) => (Update: u, Index: index))
                .OrderByDescending(x => x.Update.CreatedAtUtc)
                .ThenByDescending(x => x.Index)
                .Select(x => new ProjectUpdateView(x.Update, Name(x.Update.AuthorUserId)))
                .ToList(),
            myRole,
            myRole == ProjectRole.Lead && !project.IsClosed,
            canDecide,
            canJoin);
    }

    private static ProjectUpdate NewUpdate(ProjectUpdateKind kind, Guid authorUserId, string text, string? evidenceUrl, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        Kind = kind,
        AuthorUserId = authorUserId,
        Text = text,
        EvidenceUrl = evidenceUrl,
        CreatedAtUtc = now
    };

    private static string? Validate(string title, string objective, string? justification, double? latitude, double? longitude) =>
        Text(title, 3, 120, "title")
        ?? Text(objective, 10, 2000, "objective")
        ?? Check(justification is null || justification.Trim().Length <= 2000, "justification_too_long")
        ?? Check((latitude is null) == (longitude is null), "incomplete_location")
        ?? Check(latitude is null || (latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180), "invalid_location");

    private static string? Text(string? value, int min, int max, string field)
    {
        var length = value?.Trim().Length ?? 0;
        return length < min || length > max ? $"invalid_{field}" : null;
    }

    private static string? Check(bool ok, string code) => ok ? null : code;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsHttpsUrl(string value) =>
        value.Length <= 500 && Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
