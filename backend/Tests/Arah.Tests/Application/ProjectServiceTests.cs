using Arah.Application.Events;
using Arah.Application.Services;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Projetos do território (FASE63): quem propõe, quem participa, quando o projeto fica ativo,
/// quem oferece ajuda e quem vê e muda os compromissos.
/// </summary>
public sealed class ProjectServiceTests
{
    private sealed class CapturingEventBus : IEventBus
    {
        public List<ProjectNotificationEvent> Events { get; } = new();

        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is ProjectNotificationEvent e) Events.Add(e);
            return Task.CompletedTask;
        }
    }

    /// <summary>Anota a ordem entre avisos publicados e commits (o outbox só é gravado no commit).</summary>
    private sealed class OrderLog
    {
        public List<string> Steps { get; } = new();
    }

    private sealed class LoggingUnitOfWork : IUnitOfWork
    {
        private readonly OrderLog _log;
        public LoggingUnitOfWork(OrderLog log) => _log = log;
        public Task CommitAsync(CancellationToken cancellationToken) { _log.Steps.Add("commit"); return Task.CompletedTask; }
        public Task BeginTransactionAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> HasActiveTransactionAsync(CancellationToken cancellationToken) => Task.FromResult(false);
    }

    private sealed class LoggingEventBus : IEventBus
    {
        private readonly OrderLog _log;
        public LoggingEventBus(OrderLog log) => _log = log;
        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is ProjectNotificationEvent e) _log.Steps.Add("notify:" + e.Kind);
            return Task.CompletedTask;
        }
    }

    private sealed record Fixture(
        ProjectService Service,
        InMemoryTerritoryMembershipRepository Memberships,
        CapturingEventBus Bus,
        Guid TerritoryId);

    private static Fixture Create(OrderLog? log = null)
    {
        var shared = new InMemorySharedStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var bus = new CapturingEventBus();
        IEventBus eventBus = log is null ? bus : new LoggingEventBus(log);
        IUnitOfWork unitOfWork = log is null ? new InMemoryUnitOfWork() : new LoggingUnitOfWork(log);
        var service = new ProjectService(
            new InMemoryProjectRepository(shared), memberships, access, users, unitOfWork, eventBus);
        return new Fixture(service, memberships, bus, Guid.NewGuid());
    }

    private static async Task<Guid> MemberAsync(Fixture f, MembershipRole role)
    {
        var userId = Guid.NewGuid();
        await f.Memberships.AddAsync(
            new TerritoryMembership(
                Guid.NewGuid(), userId, f.TerritoryId, role,
                role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
                null, null, DateTime.UtcNow),
            CancellationToken.None);
        return userId;
    }

    private static async Task<Project> ProjectAsync(Fixture f, Guid creator)
    {
        var result = await f.Service.CreateAsync(
            creator,
            new CreateProjectInput(f.TerritoryId, "Mutirão do Rio do Peixe", "Limpar e replantar a margem", ProjectArea.Regeneration,
                new[] { new ProjectStep("Limpeza", ProjectStepStatus.Now), new ProjectStep("Plantio", ProjectStepStatus.Planned) }),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    private static async Task<Guid> NeedAsync(Fixture f, Guid organizer, Guid projectId, int requested = 10)
    {
        var result = await f.Service.AddNeedAsync(
            organizer, projectId, new ProjectNeedInput("Mudas nativas", ProjectNeedKind.Material, requested, "mudas"), CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Needs.Single(n => n.Need.Title == "Mudas nativas").Need.Id;
    }

    [Fact]
    public async Task OnlyResidents_ProposeProjects()
    {
        var f = Create();
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        var result = await f.Service.CreateAsync(
            visitor, new CreateProjectInput(f.TerritoryId, "Horta", "Horta comunitária", ProjectArea.Food), CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, result.Error);
    }

    [Fact]
    public async Task NewProject_StartsForming_WithCreatorAsOrganizer()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);

        var detail = await f.Service.GetAsync(creator, project.Id, CancellationToken.None);

        Assert.True(detail.IsSuccess);
        Assert.Equal(ProjectStatus.Forming, detail.Value!.Summary.Project.Status);
        Assert.True(detail.Value.Summary.IsOrganizer);
        Assert.Equal(1, detail.Value.Summary.ParticipantCount);
        Assert.Equal(Project.ParticipantsToActivate, detail.Value.ParticipantsToActivate);
    }

    [Fact]
    public async Task ThirdParticipant_ActivatesProject_AndNotifiesParticipants()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var second = await MemberAsync(f, MembershipRole.Resident);
        var third = await MemberAsync(f, MembershipRole.Resident);

        var afterSecond = await f.Service.JoinAsync(second, project.Id, CancellationToken.None);
        Assert.Equal(ProjectStatus.Forming, afterSecond.Value!.Summary.Project.Status);

        var afterThird = await f.Service.JoinAsync(third, project.Id, CancellationToken.None);

        Assert.Equal(ProjectStatus.Active, afterThird.Value!.Summary.Project.Status);
        Assert.Contains(f.Bus.Events, e => e.Kind == ProjectNotificationKind.Activated && e.RecipientUserId == creator);
    }

    [Fact]
    public async Task Visitors_CannotJoin_ButCanFollowAndOfferHelp()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        var join = await f.Service.JoinAsync(visitor, project.Id, CancellationToken.None);
        var follow = await f.Service.SetFollowingAsync(visitor, project.Id, true, CancellationToken.None);
        var commit = await f.Service.CommitAsync(visitor, project.Id, needId, 3, "Levo no sábado", CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, join.Error);
        Assert.True(follow.Value!.Summary.IsFollowing);
        Assert.True(commit.IsSuccess, commit.Message);
        Assert.Contains(f.Bus.Events, e => e.Kind == ProjectNotificationKind.CommitmentOffered && e.RecipientUserId == creator);
    }

    [Fact]
    public async Task NonMembers_DoNotSeeProject()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);

        var result = await f.Service.GetAsync(Guid.NewGuid(), project.Id, CancellationToken.None);

        Assert.Equal(CommunityError.NotFound, result.Error);
    }

    [Fact]
    public async Task SecondOpenCommitment_OnSameNeed_IsConflict()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);

        await f.Service.CommitAsync(neighbor, project.Id, needId, 2, null, CancellationToken.None);
        var again = await f.Service.CommitAsync(neighbor, project.Id, needId, 1, null, CancellationToken.None);

        Assert.Equal(CommunityError.Conflict, again.Error);
    }

    [Fact]
    public async Task CommitmentLifecycle_OrganizerConfirmsAndFulfills_OfferorWithdrawsOnlyOwn()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        var commitment = (await f.Service.CommitAsync(neighbor, project.Id, needId, 4, null, CancellationToken.None)).Value!.Commitment;

        var neighborConfirms = await f.Service.ConfirmCommitmentAsync(neighbor, project.Id, commitment.Id, CancellationToken.None);
        var otherWithdraws = await f.Service.WithdrawCommitmentAsync(other, project.Id, commitment.Id, CancellationToken.None);
        var confirmed = await f.Service.ConfirmCommitmentAsync(creator, project.Id, commitment.Id, CancellationToken.None);
        // O repositório em memória devolve a mesma instância; o estado é conferido logo após cada passo.
        var statusAfterConfirm = confirmed.Value!.Commitment.Status;
        var fulfilled = await f.Service.FulfillCommitmentAsync(creator, project.Id, commitment.Id, CancellationToken.None);
        var lateWithdraw = await f.Service.WithdrawCommitmentAsync(neighbor, project.Id, commitment.Id, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, neighborConfirms.Error);
        Assert.Equal(CommunityError.NotFound, otherWithdraws.Error);
        Assert.Equal(ProjectCommitmentStatus.Confirmed, statusAfterConfirm);
        Assert.Equal(ProjectCommitmentStatus.Fulfilled, fulfilled.Value!.Commitment.Status);
        Assert.Equal(CommunityError.Conflict, lateWithdraw.Error);
        Assert.Contains(f.Bus.Events, e => e.Kind == ProjectNotificationKind.CommitmentFulfilled && e.RecipientUserId == neighbor);
    }

    [Fact]
    public async Task Commitments_AreVisibleOnlyToOrganizersAndOfferor()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        await f.Service.CommitAsync(neighbor, project.Id, needId, 2, null, CancellationToken.None);

        var forOrganizer = await f.Service.ListCommitmentsAsync(creator, project.Id, CancellationToken.None);
        var forOther = await f.Service.ListCommitmentsAsync(other, project.Id, CancellationToken.None);

        Assert.Single(forOrganizer.Value!);
        Assert.Empty(forOther.Value!);
    }

    [Fact]
    public async Task OnlyOrganizers_ChangeProject_AndLastOrganizerCannotLeave()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var participant = await MemberAsync(f, MembershipRole.Resident);
        await f.Service.JoinAsync(participant, project.Id, CancellationToken.None);

        var participantEdits = await f.Service.EditAsync(participant, project.Id, "Outro", "Outro objetivo", ProjectArea.Other, CancellationToken.None);
        var organizerLeaves = await f.Service.LeaveAsync(creator, project.Id, CancellationToken.None);
        var participantLeaves = await f.Service.LeaveAsync(participant, project.Id, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, participantEdits.Error);
        Assert.Equal(CommunityError.Conflict, organizerLeaves.Error);
        Assert.True(participantLeaves.IsSuccess, participantLeaves.Message);
    }

    [Fact]
    public async Task NeedWithOpenCommitments_CannotBeRemoved()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        await f.Service.CommitAsync(neighbor, project.Id, needId, 2, null, CancellationToken.None);

        var result = await f.Service.RemoveNeedAsync(creator, project.Id, needId, CancellationToken.None);

        Assert.Equal(CommunityError.Conflict, result.Error);
    }

    [Fact]
    public async Task List_Mine_ShowsOnlyProjectsIParticipateIn()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        await ProjectAsync(f, creator);
        var other = await MemberAsync(f, MembershipRole.Resident);

        var near = await f.Service.ListAsync(other, f.TerritoryId, ProjectListFilter.Near, 1, 20, CancellationToken.None);
        var mine = await f.Service.ListAsync(other, f.TerritoryId, ProjectListFilter.Mine, 1, 20, CancellationToken.None);

        Assert.Single(near.Items);
        Assert.Empty(mine.Items);
    }

    [Fact]
    public async Task Notifications_ArePublishedBeforeTheCommit_SoTheOutboxIsSaved()
    {
        var log = new OrderLog();
        var f = Create(log);
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var needId = await NeedAsync(f, creator, project.Id);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        log.Steps.Clear();

        var commit = await f.Service.CommitAsync(neighbor, project.Id, needId, 2, null, CancellationToken.None);
        var offeredSteps = log.Steps.ToList();
        log.Steps.Clear();
        await f.Service.ConfirmCommitmentAsync(creator, project.Id, commit.Value!.Commitment.Id, CancellationToken.None);

        Assert.Equal(new[] { "notify:CommitmentOffered", "commit" }, offeredSteps);
        Assert.Equal(new[] { "notify:CommitmentConfirmed", "commit" }, log.Steps);
    }

    [Fact]
    public async Task List_PagesNear_AndMineIncludesFollowedProjects_AndFeaturedOnlyOpen()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var first = await ProjectAsync(f, creator);
        var second = await ProjectAsync(f, creator);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        await f.Service.SetFollowingAsync(visitor, first.Id, true, CancellationToken.None);

        var page1 = await f.Service.ListAsync(visitor, f.TerritoryId, ProjectListFilter.Near, 1, 1, CancellationToken.None);
        var page2 = await f.Service.ListAsync(visitor, f.TerritoryId, ProjectListFilter.Near, 2, 1, CancellationToken.None);
        var mine = await f.Service.ListAsync(visitor, f.TerritoryId, ProjectListFilter.Mine, 1, 20, CancellationToken.None);
        var featured = await f.Service.ListAsync(visitor, f.TerritoryId, ProjectListFilter.Featured, 1, 20, CancellationToken.None);
        var outsider = await f.Service.ListAsync(Guid.NewGuid(), f.TerritoryId, ProjectListFilter.Near, 1, 20, CancellationToken.None);

        Assert.True(page1.HasMore);
        Assert.False(page2.HasMore);
        Assert.Equal(
            new[] { first.Id, second.Id }.OrderBy(x => x),
            page1.Items.Concat(page2.Items).Select(s => s.Project.Id).OrderBy(x => x));
        Assert.Equal(new[] { first.Id }, mine.Items.Select(s => s.Project.Id));
        Assert.True(mine.Items[0].IsFollowing);
        Assert.Equal(2, featured.Items.Count);
        Assert.All(featured.Items, s => Assert.True(s.Project.IsOpen));
        Assert.Empty(outsider.Items);
    }

    [Fact]
    public async Task Edit_WithInvalidGoal_LeavesTheTitleUntouched()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);

        var result = await f.Service.EditAsync(creator, project.Id, "Outro nome", new string('x', 5000), ProjectArea.Food, CancellationToken.None);
        var detail = await f.Service.GetAsync(creator, project.Id, CancellationToken.None);

        Assert.Equal(CommunityError.Invalid, result.Error);
        Assert.Equal("Mutirão do Rio do Peixe", detail.Value!.Summary.Project.Title);
    }

    [Fact]
    public async Task Activation_HappensOnce_EvenIfTheThirdJoinIsRepeated()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var project = await ProjectAsync(f, creator);
        var second = await MemberAsync(f, MembershipRole.Resident);
        var third = await MemberAsync(f, MembershipRole.Resident);
        var fourth = await MemberAsync(f, MembershipRole.Resident);

        await f.Service.JoinAsync(second, project.Id, CancellationToken.None);
        await f.Service.JoinAsync(third, project.Id, CancellationToken.None);
        await f.Service.JoinAsync(fourth, project.Id, CancellationToken.None);

        Assert.Equal(3, f.Bus.Events.Count(e => e.Kind == ProjectNotificationKind.Activated));
    }
}
