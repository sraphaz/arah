using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Services.Cooperation;
using Arah.Domain.Projects;

namespace Arah.Application.Services;

/// <summary>Dados para propor um projeto.</summary>
public sealed record CreateProjectInput(
    Guid TerritoryId,
    string Title,
    string Goal,
    ProjectArea Area,
    IReadOnlyList<ProjectStep>? Steps = null,
    ProjectLocation? Location = null);

/// <summary>Dados de uma necessidade.</summary>
public sealed record ProjectNeedInput(string Title, ProjectNeedKind Kind, int Requested, string? Unit);

/// <summary>Filtro da lista: perto (todos do território), em destaque ou os meus.</summary>
public enum ProjectListFilter
{
    Near,
    Featured,
    Mine
}

/// <summary>Um projeto como a pessoa vê na lista.</summary>
public sealed record ProjectSummary(
    Project Project,
    string CreatorDisplayName,
    int ParticipantCount,
    int OpenNeedCount,
    int ProgressPercent,
    bool IsParticipant,
    bool IsOrganizer,
    bool IsFollowing);

/// <summary>Necessidade com o quanto já foi comprometido (em aberto ou cumprido).</summary>
public sealed record ProjectNeedView(ProjectNeed Need, int Committed);

/// <summary>Participante com o nome.</summary>
public sealed record ProjectParticipantView(ProjectParticipant Participant, string DisplayName);

/// <summary>Compromisso com o nome de quem ofereceu.</summary>
public sealed record ProjectCommitmentView(ProjectCommitment Commitment, string DisplayName, bool IsMine);

/// <summary>Detalhe do projeto: etapas, necessidades, participantes, meus compromissos e o histórico recente.</summary>
public sealed record ProjectDetail(
    ProjectSummary Summary,
    IReadOnlyList<ProjectNeedView> Needs,
    IReadOnlyList<ProjectParticipantView> Participants,
    IReadOnlyList<ProjectCommitmentView> MyCommitments,
    IReadOnlyList<ProjectHistoryEntry> History,
    int ParticipantsToActivate);

/// <summary>O que a página pública de um projeto mostra (FASE67): sem pessoas, comentários nem local.</summary>
public sealed record ProjectPublicView(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Goal,
    ProjectStatus Status,
    IReadOnlyList<ProjectStep> Steps,
    IReadOnlyList<ProjectNeedView> Needs)
{
    public bool IsOpen => Status is ProjectStatus.Forming or ProjectStatus.Active;
}

/// <summary>Uma página de projetos e se ainda há mais.</summary>
public sealed record ProjectPage(IReadOnlyList<ProjectSummary> Items, bool HasMore);

/// <summary>
/// O que a exclusão de conta fez nos projetos: de quantos a pessoa saiu, quantos passaram a outra
/// organização, quantos foram encerrados (ela era a única pessoa) e quantas ofertas de ajuda foram retiradas.
/// </summary>
public sealed record ProjectRetirementSummary(int Left, int HandedOver, int Closed, int CommitmentsWithdrawn);

/// <summary>
/// Projetos do território (FASE63). Morador propõe; o projeto nasce em formação e fica ativo
/// com <see cref="Project.ParticipantsToActivate"/> participantes. Vizinhos (visitantes também)
/// seguem e oferecem ajuda às necessidades; a organização confirma e marca como cumprido.
/// Compromissos são vistos só por quem ofereceu e pela organização.
/// </summary>
public sealed class ProjectService
{
    public const int MaxPageSize = 50;
    public const int MaxNeeds = 30;
    private const int ScanLimit = 500;
    private const int HistoryTake = 20;

    private static readonly ProjectCommitmentStatus[] OpenCommitment =
        { ProjectCommitmentStatus.Offered, ProjectCommitmentStatus.Confirmed };

    private readonly IProjectRepository _projects;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly ProjectOfferMatcher _offerMatcher;

    public ProjectService(
        IProjectRepository projects,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        ProjectOfferMatcher offerMatcher)
    {
        _projects = projects;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _offerMatcher = offerMatcher;
    }

    /// <summary>Propõe um projeto. Só morador verificado; quem propõe organiza e participa.</summary>
    public async Task<CommunityResult<Project>> CreateAsync(Guid userId, CreateProjectInput input, CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, input.TerritoryId, cancellationToken))
        {
            return CommunityResult<Project>.Fail(CommunityError.Forbidden, "Only residents can propose projects.");
        }

        Project project;
        var now = DateTime.UtcNow;
        try
        {
            project = new Project(
                Guid.NewGuid(), input.TerritoryId, userId, input.Title, input.Goal, input.Area, ProjectStatus.Forming,
                input.Steps, false, now, now, input.Location);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<Project>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _projects.AddAsync(project, cancellationToken);
        await _projects.TryAddParticipantAsync(new ProjectParticipant(project.Id, userId, ProjectRole.Organizer, now), cancellationToken);
        await HistoryAsync(project.Id, userId, "Projeto proposto", cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<Project>.Ok(project);
    }

    /// <summary>Projetos do território para quem é membro (morador ou visitante).</summary>
    public async Task<ProjectPage> ListAsync(
        Guid userId,
        Guid territoryId,
        ProjectListFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Max(pageNumber, 1) - 1) * size;
        if (!await IsMemberAsync(userId, territoryId, cancellationToken) || skip >= ScanLimit)
        {
            return new ProjectPage(Array.Empty<ProjectSummary>(), false);
        }

        IReadOnlyList<Project> page;
        bool hasMore;
        if (filter == ProjectListFilter.Near)
        {
            var batch = await _projects.ListByTerritoryAsync(territoryId, skip, size + 1, cancellationToken);
            page = batch.Take(size).ToList();
            hasMore = batch.Count > size;
        }
        else
        {
            IEnumerable<Project> ordered;
            if (filter == ProjectListFilter.Mine)
            {
                // "Meus" parte dos projetos da pessoa, sem depender do limite de varredura do território.
                var mine = await _projects.ListProjectIdsForUserAsync(territoryId, userId, cancellationToken);
                var projects = new List<Project>();
                foreach (var id in mine)
                {
                    var project = await _projects.GetByIdAsync(id, cancellationToken);
                    if (project is not null && project.TerritoryId == territoryId && !project.HiddenByModeration)
                        projects.Add(project);
                }

                ordered = projects.OrderByDescending(p => p.UpdatedAtUtc).ThenBy(p => p.Id);
            }
            else
            {
                // Destaques ordenam em memória os abertos do território (limite de varredura).
                var all = await _projects.ListByTerritoryAsync(territoryId, 0, ScanLimit, cancellationToken);
                var open = all.Where(p => p.IsOpen).ToList();
                var recent = await _projects.CountRecentParticipantsAsync(
                    open.Select(p => p.Id).ToList(), DateTime.UtcNow.AddDays(-30), cancellationToken);
                ordered = open
                    .OrderByDescending(p => recent.GetValueOrDefault(p.Id))
                    .ThenByDescending(p => p.UpdatedAtUtc);
            }

            var list = ordered.Skip(skip).Take(size + 1).ToList();
            page = list.Take(size).ToList();
            hasMore = list.Count > size;
        }

        return new ProjectPage(await SummarizeAsync(userId, page, cancellationToken), hasMore);
    }

    /// <summary>Detalhe do projeto (membros do território).</summary>
    public async Task<CommunityResult<ProjectDetail>> GetAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
        {
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, "Project not found.");
        }

        return CommunityResult<ProjectDetail>.Ok(await DetailAsync(userId, project, cancellationToken));
    }

    /// <summary>Adere ao projeto. Só moradores; aderir de novo não muda nada.</summary>
    public async Task<CommunityResult<ProjectDetail>> JoinAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, "Project not found.");
        if (!project.IsOpen)
            return CommunityResult<ProjectDetail>.Fail(CommunityError.Conflict, "This project is no longer open.");
        if (!await _accessEvaluator.IsResidentAsync(userId, project.TerritoryId, cancellationToken))
            return CommunityResult<ProjectDetail>.Fail(CommunityError.Forbidden, "Only residents can join projects.");

        var now = DateTime.UtcNow;
        if (await _projects.TryAddParticipantAsync(new ProjectParticipant(project.Id, userId, ProjectRole.Participant, now), cancellationToken))
        {
            var participants = await _projects.ListParticipantsAsync(project.Id, cancellationToken);
            if (participants.Count >= Project.ParticipantsToActivate
                && await _projects.TryActivateAsync(project.Id, now, cancellationToken))
            {
                // A escrita condicional garante que só esta entrada ativa e avisa.
                project.Activate(now);
                await HistoryAsync(project.Id, userId, "Projeto ativo", cancellationToken);
                foreach (var p in participants)
                {
                    await NotifyAsync(p.UserId, ProjectNotificationKind.Activated, project, null, cancellationToken);
                }

                // Os avisos vão para o outbox, que só é gravado no commit: publicar antes de confirmar.
                await _unitOfWork.CommitAsync(cancellationToken);
            }
            else
            {
                await _unitOfWork.CommitAsync(cancellationToken);
            }
        }

        return CommunityResult<ProjectDetail>.Ok(await DetailAsync(userId, project, cancellationToken));
    }

    /// <summary>Sai do projeto. O último organizador não sai.</summary>
    public async Task<CommunityResult<ProjectDetail>> LeaveAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, "Project not found.");

        var participants = await _projects.ListParticipantsAsync(project.Id, cancellationToken);
        var me = participants.FirstOrDefault(p => p.UserId == userId);
        if (me is not null)
        {
            if (me.Role == ProjectRole.Organizer && participants.Count(p => p.Role == ProjectRole.Organizer) == 1)
                return CommunityResult<ProjectDetail>.Fail(CommunityError.Conflict, "The last organizer cannot leave.");
            await _projects.RemoveParticipantAsync(project.Id, userId, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return CommunityResult<ProjectDetail>.Ok(await DetailAsync(userId, project, cancellationToken));
    }

    /// <summary>
    /// Exclusão de conta (LGPD): retira as ofertas de ajuda em aberto, deixa de seguir e sai de todos os
    /// projetos. Se era a única organização, a participação mais antiga passa a organizar; sem mais ninguém,
    /// o projeto aberto é encerrado. O que a pessoa escreveu no projeto continua, como nos eventos.
    /// </summary>
    public async Task<ProjectRetirementSummary> RetireAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        int left = 0, handed = 0, closed = 0, withdrawn = 0;
        var now = DateTime.UtcNow;
        var open = new[] { ProjectCommitmentStatus.Offered, ProjectCommitmentStatus.Confirmed };
        foreach (var projectId in await _projects.ListProjectIdsInvolvingUserAsync(userId, cancellationToken))
        {
            var project = await _projects.GetByIdAsync(projectId, cancellationToken);
            if (project is null) continue;

            // Ofertas de ajuda em aberto: retiradas, com o mesmo aviso à organização de quando a pessoa retira.
            foreach (var c in (await _projects.ListCommitmentsAsync(projectId, cancellationToken)).Where(c => c.UserId == userId && c.IsOpen))
            {
                if (!await _projects.TryChangeCommitmentStatusAsync(c.Id, open, ProjectCommitmentStatus.Withdrawn, now, cancellationToken))
                    continue;
                withdrawn++;
                var need = await _projects.GetNeedAsync(c.NeedId, cancellationToken);
                foreach (var organizer in (await OrganizersAsync(projectId, cancellationToken)).Where(o => o != userId))
                    await NotifyAsync(organizer, ProjectNotificationKind.CommitmentWithdrawn, project, need?.Title, cancellationToken);
            }

            await _projects.RemoveFollowerAsync(projectId, userId, cancellationToken);

            // Cada escrita vale sozinha: primeiro garante quem organiza (ou encerra), depois sai. Se a exclusão
            // parar no meio, a próxima tentativa refaz o que faltou (o projeto segue na lista por quem criou ou participa).
            List<ProjectParticipant> others = new();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                others = (await _projects.ListParticipantsAsync(projectId, cancellationToken))
                    .Where(p => p.UserId != userId)
                    .OrderBy(p => p.JoinedAtUtc)
                    .ToList();
                if (others.Count == 0 || others.Any(p => p.Role == ProjectRole.Organizer)) break;
                // Lê de novo depois de promover: se a pessoa escolhida saiu nesse meio-tempo, tenta a seguinte.
                if (await _projects.PromoteToOrganizerAsync(projectId, others[0].UserId, cancellationToken))
                {
                    await HistoryAsync(projectId, others[0].UserId, "Organização passou adiante", cancellationToken);
                    handed++;
                }
            }

            var participant = (await _projects.ListParticipantsAsync(projectId, cancellationToken)).Any(p => p.UserId == userId);

            // Sem mais ninguém, o projeto que a pessoa criou ou de que participa é encerrado antes de ela sair
            // (uma nova tentativa ainda encontra o projeto aberto se o encerramento não gravou).
            if (others.Count == 0 && project.IsOpen && (participant || project.CreatedByUserId == userId))
            {
                project.Close(now);
                await _projects.UpdateAsync(project, cancellationToken);
                await HistoryAsync(projectId, userId, "Projeto encerrado", cancellationToken);
                closed++;
            }

            if (await _projects.RemoveParticipantAsync(projectId, userId, cancellationToken))
                left++;
        }

        // Os avisos vão para o outbox, que só é gravado no commit.
        await _unitOfWork.CommitAsync(cancellationToken);
        return new ProjectRetirementSummary(left, handed, closed, withdrawn);
    }

    /// <summary>Segue (ou deixa de seguir) o projeto. Qualquer membro, visitantes inclusive.</summary>
    public async Task<CommunityResult<ProjectDetail>> SetFollowingAsync(
        Guid userId, Guid projectId, bool follow, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, "Project not found.");

        if (follow)
            await _projects.TryAddFollowerAsync(new ProjectFollower(project.Id, userId, DateTime.UtcNow), cancellationToken);
        else
            await _projects.RemoveFollowerAsync(project.Id, userId, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<ProjectDetail>.Ok(await DetailAsync(userId, project, cancellationToken));
    }

    /// <summary>Edita título, objetivo e área (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> EditAsync(
        Guid userId, Guid projectId, string title, string goal, ProjectArea area, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            project.Edit(title, goal, area, DateTime.UtcNow);
            await _projects.UpdateAsync(project, cancellationToken);
            return "Dados do projeto editados";
        }, cancellationToken);

    /// <summary>Define ou tira (null) o local do projeto, que o põe no mapa (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> SetLocationAsync(
        Guid userId, Guid projectId, ProjectLocation? location, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            project.SetLocation(location, DateTime.UtcNow);
            await _projects.UpdateAsync(project, cancellationToken);
            return location is null ? "Local retirado" : "Local definido";
        }, cancellationToken);

    /// <summary>Liga ou desliga a página que quem não tem conta pode ler (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> SetPublicAsync(
        Guid userId, Guid projectId, bool isPublic, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            project.SetPublic(isPublic, DateTime.UtcNow);
            await _projects.UpdateAsync(project, cancellationToken);
            return isPublic ? "Página pública ligada" : "Página pública desligada";
        }, cancellationToken);

    /// <summary>
    /// O que a página pública mostra, ou null quando ela não existe (desligada, escondida pela moderação).
    /// Sem pessoas, comentários nem local: nada disso sai daqui.
    /// </summary>
    public async Task<ProjectPublicView?> GetPublicAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null || !project.IsPublic || project.HiddenByModeration)
            return null;

        var needs = await _projects.ListNeedsAsync(projectId, cancellationToken);
        var commitments = await _projects.ListCommitmentsAsync(projectId, cancellationToken);
        return new ProjectPublicView(
            project.Id,
            project.TerritoryId,
            project.Title,
            project.Goal,
            project.Status,
            project.Steps.ToList(),
            needs.Select(n => new ProjectNeedView(n, commitments.Where(c => c.NeedId == n.Id && c.Counts).Sum(c => c.Quantity))).ToList());
    }

    /// <summary>Troca a lista de etapas (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> ReplaceStepsAsync(
        Guid userId, Guid projectId, IReadOnlyList<ProjectStep> steps, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            project.ReplaceSteps(steps, DateTime.UtcNow);
            await _projects.UpdateAsync(project, cancellationToken);
            return "Etapas atualizadas";
        }, cancellationToken);

    /// <summary>Acrescenta uma necessidade (organização); quem oferece algo parecido no território é avisado.</summary>
    public Task<CommunityResult<ProjectDetail>> AddNeedAsync(
        Guid userId, Guid projectId, ProjectNeedInput input, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            var needs = await _projects.ListNeedsAsync(project.Id, cancellationToken);
            if (needs.Count >= MaxNeeds)
                throw new ArgumentException($"A project has at most {MaxNeeds} needs.");
            var order = needs.Count == 0 ? 0 : needs.Max(n => n.Order) + 1;
            var need = new ProjectNeed(Guid.NewGuid(), project.Id, input.Title, input.Kind, input.Requested, input.Unit ?? string.Empty, order);
            await _projects.AddNeedAsync(need, cancellationToken);
            project.Touch(DateTime.UtcNow);
            await _projects.UpdateAsync(project, cancellationToken);
            await _offerMatcher.NotifyAsync(project, need, cancellationToken);
            return Trim($"Necessidade adicionada: {need.Title}");
        }, cancellationToken);

    /// <summary>Muda uma necessidade (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> UpdateNeedAsync(
        Guid userId, Guid projectId, Guid needId, ProjectNeedInput input, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            var current = await _projects.GetNeedAsync(needId, cancellationToken);
            if (current is null || current.ProjectId != project.Id)
                throw new KeyNotFoundException("Need not found.");
            var need = new ProjectNeed(current.Id, project.Id, input.Title, input.Kind, input.Requested, input.Unit ?? string.Empty, current.Order);
            await _projects.UpdateNeedAsync(need, cancellationToken);
            return Trim($"Necessidade editada: {need.Title}");
        }, cancellationToken);

    /// <summary>Tira uma necessidade sem compromissos em aberto (organização).</summary>
    public Task<CommunityResult<ProjectDetail>> RemoveNeedAsync(
        Guid userId, Guid projectId, Guid needId, CancellationToken cancellationToken) =>
        AsOrganizerAsync(userId, projectId, async project =>
        {
            var need = await _projects.GetNeedAsync(needId, cancellationToken);
            if (need is null || need.ProjectId != project.Id)
                throw new KeyNotFoundException("Need not found.");
            // A remoção só acontece sem compromisso em aberto, na mesma escrita.
            if (!await _projects.RemoveNeedAsync(needId, cancellationToken))
                throw new InvalidOperationException("This need has open commitments.");
            return Trim($"Necessidade removida: {need.Title}");
        }, cancellationToken);

    /// <summary>
    /// Oferece ajuda a uma necessidade. Qualquer membro do território (visitante também);
    /// no máximo um compromisso em aberto por pessoa e necessidade.
    /// </summary>
    public async Task<CommunityResult<ProjectCommitmentView>> CommitAsync(
        Guid userId, Guid projectId, Guid needId, int quantity, string? note, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.NotFound, "Project not found.");
        if (!project.IsOpen)
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.Conflict, "This project is no longer open.");
        var need = await _projects.GetNeedAsync(needId, cancellationToken);
        if (need is null || need.ProjectId != project.Id)
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.NotFound, "Need not found.");

        ProjectCommitment commitment;
        var now = DateTime.UtcNow;
        try
        {
            commitment = new ProjectCommitment(Guid.NewGuid(), project.Id, need.Id, userId, quantity, note, ProjectCommitmentStatus.Offered, now, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (!await _projects.TryAddCommitmentAsync(commitment, cancellationToken))
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.Conflict, "You already offered help for this need.");

        foreach (var organizer in await OrganizersAsync(project.Id, cancellationToken))
        {
            if (organizer != userId)
                await NotifyAsync(organizer, ProjectNotificationKind.CommitmentOffered, project, need.Title, cancellationToken);
        }

        // Os avisos vão para o outbox, que só é gravado no commit.
        await _unitOfWork.CommitAsync(cancellationToken);

        var names = await NamesAsync(new[] { userId }, cancellationToken);
        return CommunityResult<ProjectCommitmentView>.Ok(new ProjectCommitmentView(commitment, names.GetValueOrDefault(userId) ?? string.Empty, true));
    }

    /// <summary>A organização confirma um compromisso oferecido.</summary>
    public Task<CommunityResult<ProjectCommitmentView>> ConfirmCommitmentAsync(Guid userId, Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        MoveCommitmentAsync(userId, projectId, commitmentId, organizerOnly: true,
            new[] { ProjectCommitmentStatus.Offered }, ProjectCommitmentStatus.Confirmed, ProjectNotificationKind.CommitmentConfirmed, cancellationToken);

    /// <summary>A organização marca a ajuda como cumprida.</summary>
    public Task<CommunityResult<ProjectCommitmentView>> FulfillCommitmentAsync(Guid userId, Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        MoveCommitmentAsync(userId, projectId, commitmentId, organizerOnly: true,
            OpenCommitment, ProjectCommitmentStatus.Fulfilled, ProjectNotificationKind.CommitmentFulfilled, cancellationToken);

    /// <summary>Quem ofereceu desiste.</summary>
    public Task<CommunityResult<ProjectCommitmentView>> WithdrawCommitmentAsync(Guid userId, Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        MoveCommitmentAsync(userId, projectId, commitmentId, organizerOnly: false,
            OpenCommitment, ProjectCommitmentStatus.Withdrawn, ProjectNotificationKind.CommitmentWithdrawn, cancellationToken);

    /// <summary>Compromissos do projeto: a organização vê todos; os demais, só os seus.</summary>
    public async Task<CommunityResult<IReadOnlyList<ProjectCommitmentView>>> ListCommitmentsAsync(
        Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<IReadOnlyList<ProjectCommitmentView>>.Fail(CommunityError.NotFound, "Project not found.");

        var isOrganizer = (await OrganizersAsync(project.Id, cancellationToken)).Contains(userId);
        var commitments = (await _projects.ListCommitmentsAsync(project.Id, cancellationToken))
            .Where(c => isOrganizer || c.UserId == userId)
            .ToList();
        var names = await NamesAsync(commitments.Select(c => c.UserId), cancellationToken);
        IReadOnlyList<ProjectCommitmentView> views = commitments
            .Select(c => new ProjectCommitmentView(c, names.GetValueOrDefault(c.UserId) ?? string.Empty, c.UserId == userId))
            .ToList();
        return CommunityResult<IReadOnlyList<ProjectCommitmentView>>.Ok(views);
    }

    private async Task<CommunityResult<ProjectCommitmentView>> MoveCommitmentAsync(
        Guid userId,
        Guid projectId,
        Guid commitmentId,
        bool organizerOnly,
        IReadOnlyCollection<ProjectCommitmentStatus> from,
        ProjectCommitmentStatus to,
        ProjectNotificationKind kind,
        CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        var commitment = await _projects.GetCommitmentAsync(commitmentId, cancellationToken);
        if (project is null || commitment is null || commitment.ProjectId != project.Id)
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.NotFound, "Commitment not found.");

        var organizers = await OrganizersAsync(project.Id, cancellationToken);
        var allowed = organizerOnly ? organizers.Contains(userId) : commitment.UserId == userId;
        if (!allowed)
        {
            // Quem não pode ver o compromisso não sabe que ele existe.
            return organizers.Contains(userId) || commitment.UserId == userId
                ? CommunityResult<ProjectCommitmentView>.Fail(CommunityError.Forbidden, "You cannot change this commitment.")
                : CommunityResult<ProjectCommitmentView>.Fail(CommunityError.NotFound, "Commitment not found.");
        }

        var now = DateTime.UtcNow;
        if (!await _projects.TryChangeCommitmentStatusAsync(commitment.Id, from, to, now, cancellationToken))
            return CommunityResult<ProjectCommitmentView>.Fail(CommunityError.Conflict, "This commitment can no longer change.");

        var need = await _projects.GetNeedAsync(commitment.NeedId, cancellationToken);
        if (organizerOnly)
        {
            if (commitment.UserId != userId)
                await NotifyAsync(commitment.UserId, kind, project, need?.Title, cancellationToken);
        }
        else
        {
            foreach (var organizer in organizers.Where(o => o != userId))
                await NotifyAsync(organizer, kind, project, need?.Title, cancellationToken);
        }

        // Os avisos vão para o outbox, que só é gravado no commit.
        await _unitOfWork.CommitAsync(cancellationToken);

        var updated = await _projects.GetCommitmentAsync(commitment.Id, cancellationToken) ?? commitment;
        var names = await NamesAsync(new[] { updated.UserId }, cancellationToken);
        return CommunityResult<ProjectCommitmentView>.Ok(
            new ProjectCommitmentView(updated, names.GetValueOrDefault(updated.UserId) ?? string.Empty, updated.UserId == userId));
    }

    private async Task<CommunityResult<ProjectDetail>> AsOrganizerAsync(
        Guid userId, Guid projectId, Func<Project, Task<string>> change, CancellationToken cancellationToken)
    {
        var project = await VisibleAsync(userId, projectId, cancellationToken);
        if (project is null)
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, "Project not found.");
        if (!(await OrganizersAsync(project.Id, cancellationToken)).Contains(userId))
            return CommunityResult<ProjectDetail>.Fail(CommunityError.Forbidden, "Only organizers can change the project.");

        string description;
        try
        {
            description = await change(project);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<ProjectDetail>.Fail(CommunityError.Invalid, ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return CommunityResult<ProjectDetail>.Fail(CommunityError.NotFound, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return CommunityResult<ProjectDetail>.Fail(CommunityError.Conflict, ex.Message);
        }

        await HistoryAsync(project.Id, userId, description, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<ProjectDetail>.Ok(await DetailAsync(userId, project, cancellationToken));
    }

    private async Task<ProjectDetail> DetailAsync(Guid userId, Project project, CancellationToken cancellationToken)
    {
        var summary = (await SummarizeAsync(userId, new[] { project }, cancellationToken))[0];
        var needs = await _projects.ListNeedsAsync(project.Id, cancellationToken);
        var commitments = await _projects.ListCommitmentsAsync(project.Id, cancellationToken);
        var participants = await _projects.ListParticipantsAsync(project.Id, cancellationToken);
        var mine = commitments.Where(c => c.UserId == userId).ToList();
        var names = await NamesAsync(participants.Select(p => p.UserId).Concat(mine.Select(c => c.UserId)), cancellationToken);
        var history = await _projects.ListHistoryAsync(project.Id, HistoryTake, cancellationToken);

        return new ProjectDetail(
            summary,
            needs.Select(n => new ProjectNeedView(n, commitments.Where(c => c.NeedId == n.Id && c.Counts).Sum(c => c.Quantity))).ToList(),
            participants.Select(p => new ProjectParticipantView(p, names.GetValueOrDefault(p.UserId) ?? string.Empty)).ToList(),
            mine.Select(c => new ProjectCommitmentView(c, names.GetValueOrDefault(c.UserId) ?? string.Empty, true)).ToList(),
            history,
            Project.ParticipantsToActivate);
    }

    private async Task<IReadOnlyList<ProjectSummary>> SummarizeAsync(
        Guid userId, IReadOnlyList<Project> projects, CancellationToken cancellationToken)
    {
        if (projects.Count == 0)
        {
            return Array.Empty<ProjectSummary>();
        }

        var counts = await _projects.CountParticipantsAsync(projects.Select(p => p.Id).ToList(), cancellationToken);
        var names = await NamesAsync(projects.Select(p => p.CreatedByUserId), cancellationToken);
        var result = new List<ProjectSummary>(projects.Count);
        foreach (var project in projects)
        {
            var participants = await _projects.ListParticipantsAsync(project.Id, cancellationToken);
            var me = participants.FirstOrDefault(p => p.UserId == userId);
            var needs = await _projects.ListNeedsAsync(project.Id, cancellationToken);
            var commitments = await _projects.ListCommitmentsAsync(project.Id, cancellationToken);
            var openNeeds = needs.Count(n => commitments.Where(c => c.NeedId == n.Id && c.Counts).Sum(c => c.Quantity) < n.Requested);
            result.Add(new ProjectSummary(
                project,
                names.GetValueOrDefault(project.CreatedByUserId) ?? string.Empty,
                counts.GetValueOrDefault(project.Id),
                openNeeds,
                Progress(project),
                me is not null,
                me?.Role == ProjectRole.Organizer,
                await _projects.IsFollowingAsync(project.Id, userId, cancellationToken)));
        }

        return result;
    }

    /// <summary>Etapas feitas sobre o total (concluído = 100).</summary>
    private static int Progress(Project project)
    {
        if (project.Status == ProjectStatus.Completed) return 100;
        if (project.Steps.Count == 0) return 0;
        return (int)Math.Round(100.0 * project.Steps.Count(s => s.Status == ProjectStepStatus.Done) / project.Steps.Count);
    }

    private async Task<Project?> VisibleAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null || project.HiddenByModeration)
        {
            return null;
        }

        return await IsMemberAsync(userId, project.TerritoryId, cancellationToken) ? project : null;
    }

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is not null;

    private async Task<IReadOnlyCollection<Guid>> OrganizersAsync(Guid projectId, CancellationToken cancellationToken) =>
        (await _projects.ListParticipantsAsync(projectId, cancellationToken))
            .Where(p => p.Role == ProjectRole.Organizer)
            .Select(p => p.UserId)
            .ToHashSet();

    private Task HistoryAsync(Guid projectId, Guid actorId, string change, CancellationToken cancellationToken) =>
        _projects.AddHistoryAsync(new ProjectHistoryEntry(Guid.NewGuid(), projectId, actorId, Trim(change), DateTime.UtcNow), cancellationToken);

    private static string Trim(string text) =>
        text.Length <= ProjectHistoryEntry.MaxChangeLength ? text : text[..ProjectHistoryEntry.MaxChangeLength];

    private async Task<Dictionary<Guid, string?>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string?>();
        foreach (var id in userIds.Distinct())
        {
            names[id] = (await _users.GetByIdAsync(id, cancellationToken))?.DisplayName;
        }

        return names;
    }

    private Task NotifyAsync(Guid recipient, ProjectNotificationKind kind, Project project, string? needTitle, CancellationToken cancellationToken) =>
        _eventBus.PublishAsync(
            new ProjectNotificationEvent(recipient, kind, project.Id, project.TerritoryId, project.Title, needTitle, DateTime.UtcNow),
            cancellationToken);
}
