using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Projects;
using Arah.Domain.Demands;
using Arah.Domain.Events;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Projetos do Território (FASE63): quem cria, quem vê, quem organiza, governança proporcional e versão.</summary>
public sealed class TerritoryProjectServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private sealed record Fixture(
        TerritoryProjectService Service,
        InMemoryDataStore Data,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemoryUserRepository Users,
        TerritoryProjectMemory Store,
        InMemorySharedStore Shared,
        AccessEvaluator Access,
        Guid TerritoryId);

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            capabilities,
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var store = new TerritoryProjectMemory();
        var service = new TerritoryProjectService(
            store,
            access,
            users,
            new InMemoryMapRepository(data),
            new InMemoryTerritoryEventRepository(data),
            new InMemoryDemandRepository(shared),
            new InMemoryGroupBuyRepository(shared),
            new InMemoryVotingRepository(shared),
            new InMemoryNaturalAssetRepository(data),
            new InMemoryHealthAlertRepository(data),
            null,
            new InMemoryUserBlockRepository(data));
        return new Fixture(service, data, memberships, capabilities, users, store, shared, access, Guid.NewGuid());
    }

    private static async Task<Guid> PersonAsync(Fixture f, string name, MembershipRole? role, ResidencyVerification verification = ResidencyVerification.GeoVerified)
    {
        var userId = Guid.NewGuid();
        await f.Users.AddAsync(new User(userId, name, $"{userId:N}@example.com", "123.456.789-00", null, null, null, "google", $"ext-{userId:N}", DateTime.UtcNow), Ct);
        if (role is { } r)
        {
            await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), userId, f.TerritoryId, r,
                r == MembershipRole.Resident ? verification : ResidencyVerification.None, null, null, DateTime.UtcNow), Ct);
        }

        return userId;
    }

    private static Task<Guid> ResidentAsync(Fixture f, string name) => PersonAsync(f, name, MembershipRole.Resident);

    private static async Task<Guid> CuratorAsync(Fixture f)
    {
        var userId = await ResidentAsync(f, "Curadora");
        var membership = await f.Memberships.GetByUserAndTerritoryAsync(userId, f.TerritoryId, Ct);
        await f.Capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), membership!.Id, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, "teste"), Ct);
        return userId;
    }

    private static CreateProjectInput Input(
        ProjectOrigin origin = ProjectOrigin.Personal,
        bool fund = false,
        ProjectVisibility visibility = ProjectVisibility.Public,
        ProjectCategory category = ProjectCategory.Regeneration) =>
        new("Mata ciliar do Rio do Peixe (demonstração)", "Replantar 200 mudas nativas na margem do rio.", "Erosão na margem.",
            category, origin, null, fund, fund ? "Mudas e transporte" : null, visibility, null, null, null);

    private static async Task<TerritoryProject> CreatedAsync(Fixture f, Guid lead, CreateProjectInput? input = null)
    {
        var result = await f.Service.CreateAsync(lead, f.TerritoryId, input ?? Input(), Ct);
        Assert.True(result.Succeeded, result.Code);
        return result.Project!.Project;
    }

    [Fact]
    public async Task OnlyVerifiedResidents_Create_AndTheCreatorLeads()
    {
        var f = Create();
        var visitor = await PersonAsync(f, "Visitante", MembershipRole.Visitor);
        var unverified = await PersonAsync(f, "Sem verificar", MembershipRole.Resident, ResidencyVerification.None);
        var ana = await ResidentAsync(f, "Ana");

        Assert.Equal(ProjectError.Forbidden, (await f.Service.CreateAsync(visitor, f.TerritoryId, Input(), Ct)).Error);
        Assert.Equal(ProjectError.Forbidden, (await f.Service.CreateAsync(unverified, f.TerritoryId, Input(), Ct)).Error);

        var created = await f.Service.CreateAsync(ana, f.TerritoryId, Input(), Ct);
        Assert.True(created.Succeeded);
        Assert.Equal(ProjectStatus.Active, created.Project!.Project.Status);
        Assert.Equal(ProjectRole.Lead, created.Project.MyRole);
        Assert.True(created.Project.CanManage);
        Assert.Equal("Ana", Assert.Single(created.Project.Participants).DisplayName);
        Assert.Equal(ProjectUpdateKind.Created, Assert.Single(created.Project.Updates).Update.Kind);

        var tooShort = Input() with { Title = "ab" };
        Assert.Equal(ProjectError.Invalid, (await f.Service.CreateAsync(ana, f.TerritoryId, tooShort, Ct)).Error);
        var halfLocation = Input() with { Latitude = -22.59 };
        Assert.Equal("incomplete_location", (await f.Service.CreateAsync(ana, f.TerritoryId, halfLocation, Ct)).Code);
    }

    [Fact]
    public async Task Listing_RespectsTerritory_Visibility_AndProposedOnlyForCuration()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var visitor = await PersonAsync(f, "Visitante", MembershipRole.Visitor);
        var curator = await CuratorAsync(f);
        await CreatedAsync(f, ana, Input());
        await CreatedAsync(f, ana, Input(visibility: ProjectVisibility.ResidentsOnly));
        var proposed = await CreatedAsync(f, ana, Input(origin: ProjectOrigin.Community, fund: true));

        var other = Create();
        var otherResident = await ResidentAsync(other, "Bia");
        await CreatedAsync(other, otherResident);

        var forVisitor = await f.Service.ListAsync(visitor, f.TerritoryId, null, null, 0, 20, Ct);
        var forResident = await f.Service.ListAsync(ana, f.TerritoryId, null, null, 0, 20, Ct);
        var anonymous = await f.Service.ListAsync(null, f.TerritoryId, null, null, 0, 20, Ct);
        var proposedForResident = await f.Service.ListAsync(ana, f.TerritoryId, new[] { ProjectStatus.Proposed }, null, 0, 20, Ct);
        var proposedForCurator = await f.Service.ListAsync(curator, f.TerritoryId, new[] { ProjectStatus.Proposed }, null, 0, 20, Ct);
        var bia = await ResidentAsync(f, "Bia");
        var proposedForOtherResident = await f.Service.ListAsync(bia, f.TerritoryId, new[] { ProjectStatus.Proposed }, null, 0, 20, Ct);

        Assert.Equal(1, forVisitor.Total);
        Assert.Equal(1, anonymous.Total);
        Assert.Equal(2, forResident.Total);
        // Fora da curadoria, a lista de propostos traz só os que a pessoa lidera.
        Assert.Equal(proposed.Id, Assert.Single(proposedForResident.Items).Project.Id);
        Assert.Equal(0, proposedForOtherResident.Total);
        Assert.Equal(proposed.Id, Assert.Single(proposedForCurator.Items).Project.Id);
        Assert.Equal(ProjectStatus.Proposed, proposed.Status);
        // A proponente vê o proposto pelos "meus projetos" e pelo detalhe.
        Assert.Contains((await f.Service.ListMineAsync(ana, f.TerritoryId, Ct)), p => p.Project.Id == proposed.Id);
        Assert.True((await f.Service.GetAsync(ana, f.TerritoryId, proposed.Id, Ct)).Succeeded);
        Assert.Equal(ProjectError.NotFound, (await f.Service.GetAsync(visitor, f.TerritoryId, proposed.Id, Ct)).Error);
        // Isolamento: o projeto de outro território não é achado por este.
        Assert.Equal(ProjectError.NotFound, (await f.Service.GetAsync(ana, Guid.NewGuid(), proposed.Id, Ct)).Error);
    }

    [Fact]
    public async Task Members_JoinOnce_Leave_AndTheLastLeadStays()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await PersonAsync(f, "Bia", MembershipRole.Visitor);
        var stranger = await PersonAsync(f, "De fora", null);
        var project = await CreatedAsync(f, ana);

        Assert.Equal(ProjectError.Forbidden, (await f.Service.JoinAsync(stranger, f.TerritoryId, project.Id, Ct)).Error);
        var joined = await f.Service.JoinAsync(bia, f.TerritoryId, project.Id, Ct);
        var again = await f.Service.JoinAsync(bia, f.TerritoryId, project.Id, Ct);
        Assert.Equal(2, again.Project!.Participants.Count);
        Assert.Equal(ProjectRole.Participant, joined.Project!.MyRole);

        Assert.Equal("last_lead", (await f.Service.LeaveAsync(ana, f.TerritoryId, project.Id, Ct)).Code);
        Assert.Equal(ProjectError.Forbidden, (await f.Service.SetRoleAsync(bia, f.TerritoryId, project.Id, bia, ProjectRole.Lead, Ct)).Error);
        Assert.True((await f.Service.SetRoleAsync(ana, f.TerritoryId, project.Id, bia, ProjectRole.Lead, Ct)).Succeeded);
        var left = await f.Service.LeaveAsync(ana, f.TerritoryId, project.Id, Ct);
        Assert.True(left.Succeeded);
        Assert.Equal(bia, Assert.Single(left.Project!.Participants).UserId);
    }

    [Fact]
    public async Task Steps_RespectDependencies_AndTheAssigneeCanFinishTheTask()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var project = await CreatedAsync(f, ana);
        await f.Service.JoinAsync(bia, f.TerritoryId, project.Id, Ct);

        var withFirst = await f.Service.AddStepAsync(ana, f.TerritoryId, project.Id,
            new AddStepInput("Juntar as mudas", ProjectStepKind.Milestone, null, null, null), Ct);
        var first = Assert.Single(withFirst.Project!.Project.Steps);
        var withSecond = await f.Service.AddStepAsync(ana, f.TerritoryId, project.Id,
            new AddStepInput("Plantar na margem", ProjectStepKind.Task, DateTime.UtcNow.AddDays(10), bia, first.Id), Ct);
        var second = withSecond.Project!.Project.Steps.Single(s => s.Id != first.Id);
        Assert.Equal(2, second.Order);

        Assert.Equal(ProjectError.Forbidden, (await f.Service.AddStepAsync(bia, f.TerritoryId, project.Id,
            new AddStepInput("Outra", ProjectStepKind.Task, null, null, null), Ct)).Error);
        Assert.Equal("assignee_not_participant", (await f.Service.AddStepAsync(ana, f.TerritoryId, project.Id,
            new AddStepInput("Outra", ProjectStepKind.Task, null, Guid.NewGuid(), null), Ct)).Code);

        Assert.Equal("dependency_open", (await f.Service.SetStepStatusAsync(bia, f.TerritoryId, project.Id, second.Id, ProjectStepStatus.Done, Ct)).Code);
        Assert.Equal(ProjectError.Forbidden, (await f.Service.SetStepStatusAsync(bia, f.TerritoryId, project.Id, first.Id, ProjectStepStatus.Done, Ct)).Error);
        Assert.True((await f.Service.SetStepStatusAsync(ana, f.TerritoryId, project.Id, first.Id, ProjectStepStatus.Done, Ct)).Succeeded);
        var done = await f.Service.SetStepStatusAsync(bia, f.TerritoryId, project.Id, second.Id, ProjectStepStatus.Done, Ct);

        Assert.True(done.Succeeded);
        Assert.All(done.Project!.Project.Steps, s => Assert.Equal(ProjectStepStatus.Done, s.Status));
        Assert.Equal(2, done.Project.Updates.Count(u => u.Update.Kind == ProjectUpdateKind.StepDone));
    }

    [Fact]
    public async Task Contributions_AreOffered_Confirmed_AndCoverTheNeed()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var caio = await PersonAsync(f, "Caio", MembershipRole.Visitor);
        var project = await CreatedAsync(f, ana);

        var withNeed = await f.Service.AddNeedAsync(ana, f.TerritoryId, project.Id,
            new AddNeedInput(ProjectNeedKind.Material, "Mudas nativas", null, 200, "mudas"), Ct);
        var need = Assert.Single(withNeed.Project!.Project.Needs);
        Assert.Equal("invalid_quantity", (await f.Service.AddNeedAsync(ana, f.TerritoryId, project.Id,
            new AddNeedInput(ProjectNeedKind.Tool, "Enxadas", null, 0, null), Ct)).Code);

        var offered = await f.Service.OfferContributionAsync(bia, f.TerritoryId, project.Id, need.Id, "Tenho 150 mudas de ipê", 150, Ct);
        Assert.Equal("already_offered", (await f.Service.OfferContributionAsync(bia, f.TerritoryId, project.Id, need.Id, "De novo", 10, Ct)).Code);
        var biaOffer = Assert.Single(offered.Project!.Contributions);
        var caioOffer = (await f.Service.OfferContributionAsync(caio, f.TerritoryId, project.Id, need.Id, "Trago 60 mudas", 60, Ct))
            .Project!.Contributions.Single(c => c.Contribution.UserId == caio);

        // Quem ofereceu não vê a oferta dos outros antes da confirmação; o responsável vê todas.
        var asBia = await f.Service.GetAsync(bia, f.TerritoryId, project.Id, Ct);
        Assert.Single(asBia.Project!.Contributions);
        var asAna = await f.Service.GetAsync(ana, f.TerritoryId, project.Id, Ct);
        Assert.Equal(2, asAna.Project!.Contributions.Count);

        Assert.Equal(ProjectError.Forbidden, (await f.Service.DecideContributionAsync(bia, f.TerritoryId, project.Id, caioOffer.Contribution.Id, true, Ct)).Error);
        await f.Service.DecideContributionAsync(ana, f.TerritoryId, project.Id, biaOffer.Contribution.Id, true, Ct);
        var covered = await f.Service.DecideContributionAsync(ana, f.TerritoryId, project.Id, caioOffer.Contribution.Id, true, Ct);

        var coveredNeed = Assert.Single(covered.Project!.Project.Needs);
        Assert.Equal(210, coveredNeed.CoveredQuantity);
        Assert.Equal(ProjectNeedStatus.Covered, coveredNeed.Status);
        Assert.Contains(covered.Project.Participants, p => p.UserId == caio);
        Assert.Equal("need_not_open", (await f.Service.OfferContributionAsync(bia, f.TerritoryId, project.Id, need.Id, "Mais mudas", 5, Ct)).Code);

        var general = await f.Service.OfferContributionAsync(bia, f.TerritoryId, project.Id, null, "Levo água para o mutirão", null, Ct);
        var generalOffer = general.Project!.Contributions.Single(c => c.Contribution.NeedId is null);
        Assert.Equal(ProjectError.NotFound, (await f.Service.WithdrawContributionAsync(caio, f.TerritoryId, project.Id, generalOffer.Contribution.Id, Ct)).Error);
        var withdrawn = await f.Service.WithdrawContributionAsync(bia, f.TerritoryId, project.Id, generalOffer.Contribution.Id, Ct);
        Assert.Equal(ProjectContributionStatus.Withdrawn,
            withdrawn.Project!.Project.Contributions.Single(c => c.Id == generalOffer.Contribution.Id).Status);
    }

    [Fact]
    public async Task Links_OnlyAcceptExistingTargets_FromTheSameTerritory()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var project = await CreatedAsync(f, ana);
        var events = new InMemoryTerritoryEventRepository(f.Data);
        var mutirao = new TerritoryEvent(Guid.NewGuid(), f.TerritoryId, "Mutirão na margem (demonstração)", null,
            DateTime.UtcNow.AddDays(7), null, -22.59, -46.53, "Rio do Peixe", ana, MembershipRole.Resident, EventStatus.Scheduled,
            DateTime.UtcNow, DateTime.UtcNow);
        var elsewhere = new TerritoryEvent(Guid.NewGuid(), Guid.NewGuid(), "Evento de outro lugar", null,
            DateTime.UtcNow.AddDays(7), null, -23.0, -46.0, null, ana, MembershipRole.Resident, EventStatus.Scheduled,
            DateTime.UtcNow, DateTime.UtcNow);
        await events.AddAsync(mutirao, Ct);
        await events.AddAsync(elsewhere, Ct);

        var linked = await f.Service.AddLinkAsync(ana, f.TerritoryId, project.Id, ProjectLinkKind.Event, mutirao.Id, Ct);
        var twice = await f.Service.AddLinkAsync(ana, f.TerritoryId, project.Id, ProjectLinkKind.Event, mutirao.Id, Ct);
        var link = Assert.Single(twice.Project!.Links);
        Assert.True(linked.Succeeded);
        Assert.True(link.Available);
        Assert.Equal("Mutirão na margem (demonstração)", link.Title);

        Assert.Equal(ProjectError.TargetNotFound, (await f.Service.AddLinkAsync(ana, f.TerritoryId, project.Id, ProjectLinkKind.Demand, Guid.NewGuid(), Ct)).Error);
        Assert.Equal("target_other_territory", (await f.Service.AddLinkAsync(ana, f.TerritoryId, project.Id, ProjectLinkKind.Event, elsewhere.Id, Ct)).Code);

        var removed = await f.Service.RemoveLinkAsync(ana, f.TerritoryId, project.Id, link.Link.Id, Ct);
        Assert.Empty(removed.Project!.Links);
    }

    [Fact]
    public async Task Timeline_Evidence_Completion_AndStaleVersion()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var curator = await CuratorAsync(f);
        var project = await CreatedAsync(f, ana);

        Assert.Equal(ProjectError.Forbidden, (await f.Service.AddUpdateAsync(bia, f.TerritoryId, project.Id, ProjectUpdateKind.Note, "Oi", null, Ct)).Error);
        Assert.Equal("invalid_evidence_url", (await f.Service.AddUpdateAsync(ana, f.TerritoryId, project.Id, ProjectUpdateKind.Evidence,
            "Foto do plantio", "http://inseguro.example/foto.jpg", Ct)).Code);
        var evidence = await f.Service.AddUpdateAsync(ana, f.TerritoryId, project.Id, ProjectUpdateKind.Evidence,
            "Foto do plantio", "https://example.org/foto.jpg", Ct);
        Assert.Equal(ProjectUpdateKind.Evidence, evidence.Project!.Updates[0].Update.Kind);

        var current = evidence.Project.Project;
        var stale = new UpdateProjectInput(current.Title, current.Objective, null, current.Category, current.Visibility, null, null, null,
            current.Version - 1);
        Assert.Equal(ProjectError.VersionConflict, (await f.Service.UpdateAsync(ana, f.TerritoryId, project.Id, stale, Ct)).Error);
        var renamed = await f.Service.UpdateAsync(ana, f.TerritoryId, project.Id, stale with { Title = "Mata ciliar viva", Version = current.Version }, Ct);
        Assert.Equal("Mata ciliar viva", renamed.Project!.Project.Title);

        Assert.Equal("invalid_outcome", (await f.Service.CompleteAsync(ana, f.TerritoryId, project.Id, "", null, Ct)).Code);
        var completed = await f.Service.CompleteAsync(ana, f.TerritoryId, project.Id, "180 mudas plantadas em 300 m de margem.",
            "Plantar no começo das chuvas.", Ct);
        Assert.Equal(ProjectStatus.Completed, completed.Project!.Project.Status);
        Assert.Equal("Plantar no começo das chuvas.", completed.Project.Project.Learnings);
        Assert.False(completed.Project.CanManage);
        Assert.Equal("project_closed", (await f.Service.AddNeedAsync(ana, f.TerritoryId, project.Id,
            new AddNeedInput(ProjectNeedKind.Tool, "Enxadas", null, 3, null), Ct)).Code);

        Assert.Equal(ProjectError.Forbidden, (await f.Service.ArchiveAsync(ana, f.TerritoryId, project.Id, Ct)).Error);
        var archived = await f.Service.ArchiveAsync(curator, f.TerritoryId, project.Id, Ct);
        Assert.Equal(ProjectStatus.Archived, archived.Project!.Project.Status);
        Assert.Equal(0, (await f.Service.ListAsync(ana, f.TerritoryId, null, null, 0, 20, Ct)).Total);
    }

    [Fact]
    public async Task CommunityFundProject_WaitsForTheCuratorship_WhoApprovesOrRejects()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var curator = await CuratorAsync(f);
        var organization = await CreatedAsync(f, ana, Input(origin: ProjectOrigin.Organization, fund: true) with { OrganizationName = "Associação do bairro" });
        var approved = await CreatedAsync(f, ana, Input(origin: ProjectOrigin.Community, fund: true));
        var rejected = await CreatedAsync(f, ana, Input(origin: ProjectOrigin.Community, fund: true));

        // Só o comunitário que pede o fundo espera; o da organização já começa.
        Assert.Equal(ProjectStatus.Active, organization.Status);
        Assert.Equal(ProjectError.Forbidden, (await f.Service.DecideAsync(ana, f.TerritoryId, approved.Id, true, null, Ct)).Error);
        Assert.Equal("project_not_active", (await f.Service.JoinAsync(curator, f.TerritoryId, approved.Id, Ct)).Code);

        var asCurator = await f.Service.GetAsync(curator, f.TerritoryId, approved.Id, Ct);
        Assert.True(asCurator.Project!.CanDecide);
        var ok = await f.Service.DecideAsync(curator, f.TerritoryId, approved.Id, true, "Aprovado na reunião de dezembro", Ct);
        Assert.Equal(ProjectStatus.Active, ok.Project!.Project.Status);
        Assert.Contains(ok.Project.Updates, u => u.Update.Kind == ProjectUpdateKind.Decision && u.Update.Text == "approved");
        Assert.Equal("already_decided", (await f.Service.DecideAsync(curator, f.TerritoryId, approved.Id, false, "tarde", Ct)).Code);

        Assert.Equal("invalid_reason", (await f.Service.DecideAsync(curator, f.TerritoryId, rejected.Id, false, null, Ct)).Code);
        var no = await f.Service.DecideAsync(curator, f.TerritoryId, rejected.Id, false, "Sem recursos no fundo este ano", Ct);
        Assert.Equal(ProjectStatus.Cancelled, no.Project!.Project.Status);
        Assert.Equal("Sem recursos no fundo este ano", no.Project.Project.CloseReason);
    }

    /// <summary>Na primeira gravação, outra pessoa entra no projeto antes (grava por fora): força a versão velha.</summary>
    private sealed class RacingStore : ITerritoryProjectStore
    {
        private readonly TerritoryProjectMemory _inner;
        private readonly Guid _intruder;
        private bool _raced;

        public RacingStore(TerritoryProjectMemory inner, Guid intruder)
        {
            _inner = inner;
            _intruder = intruder;
        }

        public int Saves { get; private set; }

        public Task AddAsync(TerritoryProject project, CancellationToken cancellationToken) => _inner.AddAsync(project, cancellationToken);

        public Task<TerritoryProject?> GetAsync(Guid projectId, CancellationToken cancellationToken) => _inner.GetAsync(projectId, cancellationToken);

        public async Task<bool> SaveAsync(TerritoryProject project, int expectedVersion, CancellationToken cancellationToken)
        {
            Saves++;
            if (!_raced)
            {
                _raced = true;
                var other = (await _inner.GetAsync(project.Id, cancellationToken))!;
                other.Participants.Add(new ProjectParticipant { UserId = _intruder, Role = ProjectRole.Participant, JoinedAtUtc = DateTime.UtcNow });
                Assert.True(await _inner.SaveAsync(other, other.Version, cancellationToken));
            }

            return await _inner.SaveAsync(project, expectedVersion, cancellationToken);
        }

        public Task<(IReadOnlyList<TerritoryProject> Items, int Total)> ListAsync(Guid territoryId, TerritoryProjectQuery query, CancellationToken cancellationToken) =>
            _inner.ListAsync(territoryId, query, cancellationToken);

        public Task<IReadOnlyList<TerritoryProject>> ListByParticipantAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
            _inner.ListByParticipantAsync(userId, territoryId, cancellationToken);

        public Task<IReadOnlyList<TerritoryProject>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken) =>
            _inner.ListInvolvingAsync(userId, cancellationToken);
    }

    [Fact]
    public async Task StaleWrite_IsRetriedOnTheNewState_AndNoJoinIsLost()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var caio = await ResidentAsync(f, "Caio");
        var project = await CreatedAsync(f, ana);
        var racing = new RacingStore(f.Store, caio);
        var service = new TerritoryProjectService(racing, f.Access, f.Users, new InMemoryMapRepository(f.Data),
            new InMemoryTerritoryEventRepository(f.Data), new InMemoryDemandRepository(f.Shared), new InMemoryGroupBuyRepository(f.Shared),
            new InMemoryVotingRepository(f.Shared), new InMemoryNaturalAssetRepository(f.Data), new InMemoryHealthAlertRepository(f.Data));

        var joined = await service.JoinAsync(bia, f.TerritoryId, project.Id, Ct);

        Assert.True(joined.Succeeded);
        Assert.Equal(2, racing.Saves);
        var stored = (await f.Store.GetAsync(project.Id, Ct))!;
        Assert.Contains(stored.Participants, p => p.UserId == bia);
        Assert.Contains(stored.Participants, p => p.UserId == caio);
        // Gravar com versão antiga não passa.
        Assert.False(await f.Store.SaveAsync(stored, stored.Version - 1, Ct));
    }

    [Fact]
    public async Task HiddenProjects_StayHiddenThroughActions_AndRestrictedLinksHideTheirTitle()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var visitor = await PersonAsync(f, "Visitante", MembershipRole.Visitor);
        var residentsOnly = await CreatedAsync(f, ana, Input(visibility: ProjectVisibility.ResidentsOnly));

        // Sair de um projeto que não vê não devolve o projeto (nem como "sem mudança").
        Assert.Equal(ProjectError.NotFound, (await f.Service.LeaveAsync(visitor, f.TerritoryId, residentsOnly.Id, Ct)).Error);
        Assert.Equal(ProjectError.NotFound, (await f.Service.WithdrawContributionAsync(visitor, f.TerritoryId, residentsOnly.Id, Guid.NewGuid(), Ct)).Error);

        var open = await CreatedAsync(f, ana);
        var neighborsOnly = new Demand(Guid.NewGuid(), f.TerritoryId, ana, DemandKind.Item, "Pedido só para vizinhos", "", null, null, null,
            DemandVisibility.ResidentsOnly, DemandStatus.Active, null, DateTime.UtcNow, DateTime.UtcNow);
        await new InMemoryDemandRepository(f.Shared).AddAsync(neighborsOnly, Ct);
        await f.Service.AddLinkAsync(ana, f.TerritoryId, open.Id, ProjectLinkKind.Demand, neighborsOnly.Id, Ct);

        var asVisitor = await f.Service.GetAsync(visitor, f.TerritoryId, open.Id, Ct);
        var asAnonymous = await f.Service.GetAsync(null, f.TerritoryId, open.Id, Ct);
        var asResident = await f.Service.GetAsync(ana, f.TerritoryId, open.Id, Ct);

        var hidden = Assert.Single(asVisitor.Project!.Links);
        Assert.False(hidden.Available);
        Assert.Null(hidden.Title);
        Assert.Null(Assert.Single(asAnonymous.Project!.Links).Title);
        Assert.Equal("Pedido só para vizinhos", Assert.Single(asResident.Project!.Links).Title);
    }

    [Fact]
    public async Task LinkedDemands_FollowTheSourceRules_BlocksAndCancellationHideTheTitle()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var caio = await ResidentAsync(f, "Caio");
        var project = await CreatedAsync(f, ana);
        var demands = new InMemoryDemandRepository(f.Shared);
        var request = new Demand(Guid.NewGuid(), f.TerritoryId, ana, DemandKind.Item, "Carrinho de mão emprestado", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, DateTime.UtcNow, DateTime.UtcNow);
        await demands.AddAsync(request, Ct);
        await f.Service.AddLinkAsync(ana, f.TerritoryId, project.Id, ProjectLinkKind.Demand, request.Id, Ct);

        // Bia bloqueou Ana: como na lista de pedidos, o título do pedido dela não aparece para Bia.
        await new InMemoryUserBlockRepository(f.Data).AddAsync(new UserBlock(bia, ana, DateTime.UtcNow), Ct);
        Assert.Null(Assert.Single((await f.Service.GetAsync(bia, f.TerritoryId, project.Id, Ct)).Project!.Links).Title);
        Assert.Equal("Carrinho de mão emprestado", Assert.Single((await f.Service.GetAsync(caio, f.TerritoryId, project.Id, Ct)).Project!.Links).Title);

        // Pedido cancelado fica indisponível para todos.
        request.Cancel(DateTime.UtcNow); // o repositório em memória guarda a mesma instância
        Assert.False(Assert.Single((await f.Service.GetAsync(caio, f.TerritoryId, project.Id, Ct)).Project!.Links).Available);
    }

    [Fact]
    public async Task AccountDeletion_LeavesEveryProject_PassesTheLead_AndTheExportListsWhatWasMine()
    {
        var f = Create();
        var ana = await ResidentAsync(f, "Ana");
        var bia = await ResidentAsync(f, "Bia");
        var caio = await ResidentAsync(f, "Caio");
        var shared = await CreatedAsync(f, ana);
        var alone = await CreatedAsync(f, ana);
        var biaProject = await CreatedAsync(f, bia);
        await f.Service.JoinAsync(bia, f.TerritoryId, shared.Id, Ct);
        await f.Service.JoinAsync(caio, f.TerritoryId, shared.Id, Ct);
        await f.Service.SetRoleAsync(ana, f.TerritoryId, shared.Id, caio, ProjectRole.Collaborator, Ct);
        await f.Service.AddUpdateAsync(ana, f.TerritoryId, shared.Id, ProjectUpdateKind.Note, "Começamos", null, Ct);
        var withNeed = await f.Service.AddNeedAsync(bia, f.TerritoryId, biaProject.Id,
            new AddNeedInput(ProjectNeedKind.Tool, "Enxadas", null, 3, null), Ct);
        await f.Service.OfferContributionAsync(ana, f.TerritoryId, biaProject.Id, withNeed.Project!.Project.Needs[0].Id, "Levo duas enxadas", 2, Ct);

        // A exportação lista tudo em que a pessoa aparece, antes da exclusão.
        var exporter = new CommunityDataExporter(f.Memberships, new InMemoryReceivingAccountRepository(f.Shared),
            new InMemoryDemandRepository(f.Shared), new InMemoryGroupBuyRepository(f.Shared), new InMemoryStayRepository(f.Shared),
            new InMemoryDeliveryRepository(f.Shared), projects: f.Store);
        var export = await exporter.ExportAsync(ana, Ct);
        Assert.Equal(3, export.Projects.Count);
        Assert.Equal("Levo duas enxadas", Assert.Single(export.Projects.Single(p => p.Id == biaProject.Id).MyContributions).Description);
        Assert.Contains(export.Projects.Single(p => p.Id == shared.Id).MyUpdates, u => u.Text == "Começamos");

        var retired = await f.Service.RetireAccountAsync(ana, Ct);

        Assert.Equal(3, retired.Changed);
        Assert.Equal(1, retired.Cancelled);
        Assert.Equal(0, retired.Unfinished);
        var sharedAfter = (await f.Store.GetAsync(shared.Id, Ct))!;
        Assert.DoesNotContain(sharedAfter.Participants, p => p.UserId == ana);
        // A responsabilidade passa para quem colaborava.
        Assert.Equal(ProjectRole.Lead, sharedAfter.ParticipantOf(caio)!.Role);
        var aloneAfter = (await f.Store.GetAsync(alone.Id, Ct))!;
        Assert.Equal(ProjectStatus.Cancelled, aloneAfter.Status);
        Assert.Empty(aloneAfter.Participants);
        var biaAfter = (await f.Store.GetAsync(biaProject.Id, Ct))!;
        Assert.Equal(ProjectContributionStatus.Withdrawn, Assert.Single(biaAfter.Contributions).Status);
        Assert.Equal(ProjectStatus.Active, biaAfter.Status);
        // Rodar de novo não muda mais nada.
        Assert.Equal(new ProjectRetirement(0, 0, 0), await f.Service.RetireAccountAsync(ana, Ct));
    }
}
