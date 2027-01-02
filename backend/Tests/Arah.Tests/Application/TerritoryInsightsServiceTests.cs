using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Cooperation;
using Arah.Application.Services.Insights;
using Arah.Application.Events;
using Arah.Domain.Demands;
using Arah.Domain.Governance;
using Arah.Domain.Health;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Assets.Application.Interfaces;
using Arah.Modules.Assets.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Insights do Território (FASE64): números reais, regras públicas, isolamento e fonte indisponível.</summary>
public sealed class TerritoryInsightsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private sealed class FailingNaturalAssets : INaturalAssetRepository
    {
        public Task<NaturalAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException("down");

        public Task<IReadOnlyList<NaturalAsset>> ListPagedAsync(Guid territoryId, NaturalAssetStatus? status, IReadOnlyCollection<string>? types,
            int skip, int take, CancellationToken cancellationToken) => throw new InvalidOperationException("down");

        public Task<int> CountAsync(Guid territoryId, NaturalAssetStatus? status, IReadOnlyCollection<string>? types,
            CancellationToken cancellationToken) => throw new InvalidOperationException("down");

        public Task AddAsync(NaturalAsset asset, CancellationToken cancellationToken) => throw new InvalidOperationException("down");

        public Task<bool> UpdateAsync(NaturalAsset asset, CancellationToken cancellationToken) => throw new InvalidOperationException("down");
    }

    private sealed class NoEvents : IEventBus
    {
        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken) where TEvent : IAppEvent => Task.CompletedTask;
    }

    private sealed record Fixture(
        TerritoryInsightsService Insights,
        ProjectService Projects,
        InMemorySharedStore Shared,
        InMemoryDataStore Data,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemoryUserRepository Users,
        Guid TerritoryId);

    private static Fixture Create(bool naturalAssetsDown = false, Arah.Application.Interfaces.IInsightPreferenceStore? preferences = null,
        ITerritoryInsightSnapshotStore? snapshots = null, Func<DateTime>? clock = null)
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
        var events = new InMemoryTerritoryEventRepository(data);
        var demands = new InMemoryDemandRepository(shared);
        var groupBuys = new InMemoryGroupBuyRepository(shared);
        var votings = new InMemoryVotingRepository(shared);
        INaturalAssetRepository naturalAssets = naturalAssetsDown ? new FailingNaturalAssets() : new InMemoryNaturalAssetRepository(data);
        var alerts = new InMemoryHealthAlertRepository(data);
        var projectRepository = new InMemoryProjectRepository(shared);
        var projects = new ProjectService(projectRepository, memberships, access, users, new InMemoryUnitOfWork(), new NoEvents(),
            new ProjectOfferMatcher(demands, projectRepository, memberships, new InMemoryUserBlockRepository(data), new NoEvents()));
        var insights = new TerritoryInsightsService(access, demands, groupBuys, new InMemoryStoreRepository(data), events, naturalAssets,
            alerts, votings, projectRepository, new InMemoryUserBlockRepository(data), preferences, clock, snapshots);
        return new Fixture(insights, projects, shared, data, memberships, capabilities, users, Guid.NewGuid());
    }

    [Fact]
    public async Task MonthlySnapshot_ComparesWithLastMonth_OnlyForWhoSeesTheSameThing()
    {
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        var store = new InsightSnapshotMemory();
        var f = Create(snapshots: store, clock: () => now);
        var resident = await PersonAsync(f, "Helena");
        var visitor = await PersonAsync(f, "Téo", MembershipRole.Visitor);
        static int? Previous(TerritoryInsightsView view, string key) =>
            view.Dimensions.SelectMany(d => d.Indicators).Single(i => i.Key == key).Previous;

        var beforeAny = await f.Insights.GetAsync(resident, f.TerritoryId, Ct);
        await f.Insights.RecordSnapshotAsync(f.TerritoryId, Ct);
        now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        await f.Projects.CreateAsync(resident, new CreateProjectInput(f.TerritoryId, "Horta", "Horta da escola", ProjectArea.Food), Ct);
        await f.Insights.RecordSnapshotAsync(f.TerritoryId, Ct);

        var view = await f.Insights.GetAsync(resident, f.TerritoryId, Ct);
        var visitorView = await f.Insights.GetAsync(visitor, f.TerritoryId, Ct);

        Assert.Null(beforeAny.MeasuringSince);
        Assert.Equal(new DateOnly(2026, 11, 1), view.MeasuringSince);
        Assert.Equal(0, Previous(view, "proposed_projects"));
        Assert.Equal(1, view.Dimensions.SelectMany(d => d.Indicators).Single(i => i.Key == "proposed_projects").Value);
        Assert.Equal(new DateOnly(2026, 11, 1), visitorView.MeasuringSince);
        Assert.Null(Previous(visitorView, "proposed_projects"));
    }

    private static async Task<Guid> PersonAsync(Fixture f, string name, MembershipRole role = MembershipRole.Resident)
    {
        var userId = Guid.NewGuid();
        await f.Users.AddAsync(new User(userId, name, $"{userId:N}@example.com", "123.456.789-00", null, null, null, "google", $"ext-{userId:N}",
            DateTime.UtcNow), Ct);
        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), userId, f.TerritoryId, role,
            role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None, null, null, DateTime.UtcNow), Ct);
        return userId;
    }

    private static Task DemandAsync(Fixture f, Guid territoryId, Guid creator, string title,
        DemandDirection direction = DemandDirection.Need, DemandVisibility visibility = DemandVisibility.Public, DemandKind kind = DemandKind.Item) =>
        new InMemoryDemandRepository(f.Shared).AddAsync(new Demand(Guid.NewGuid(), territoryId, creator, kind, title, "", null, null, null,
            visibility, DemandStatus.Active, null, DateTime.UtcNow, DateTime.UtcNow, direction), Ct);

    private static int? Indicator(TerritoryInsightsView view, string dimension, string key) =>
        view.Dimensions.Single(d => d.Key == dimension).Indicators.Single(i => i.Key == key).Value;

    [Fact]
    public async Task SimilarNeedsFromDifferentPeople_SuggestAGroupBuy_AndAMatchingOfferIsPointedOut()
    {
        var f = Create();
        var ana = await PersonAsync(f, "Ana");
        var bia = await PersonAsync(f, "Bia");
        var caio = await PersonAsync(f, "Caio");
        var dani = await PersonAsync(f, "Dani");
        await DemandAsync(f, f.TerritoryId, ana, "Preciso de mudas nativas");
        await DemandAsync(f, f.TerritoryId, bia, "Mudas de ipê para a calçada");
        await DemandAsync(f, f.TerritoryId, caio, "Procuro muda de pitanga");
        await DemandAsync(f, f.TerritoryId, dani, "Ofereço mudas do meu viveiro", DemandDirection.Offer);
        // A mesma pessoa pedindo várias vezes não vira padrão.
        await DemandAsync(f, f.TerritoryId, ana, "Conserto de bicicleta", kind: DemandKind.Service);
        await DemandAsync(f, f.TerritoryId, ana, "Bicicleta precisa de freio", kind: DemandKind.Service);
        await DemandAsync(f, f.TerritoryId, ana, "Bicicleta com pneu furado", kind: DemandKind.Service);

        var view = await f.Insights.GetAsync(ana, f.TerritoryId, Ct);

        var similar = Assert.Single(view.Insights, i => i.Rule == "similar-needs");
        Assert.Equal("muda", similar.Facts["keyword"]);
        Assert.Equal("3", similar.Facts["count"]);
        Assert.Equal("create_group_buy", similar.Action);
        Assert.Equal("medium", similar.Confidence);
        Assert.Equal("text_similarity", similar.Limitation);
        Assert.Equal(3, similar.Evidence.Count);
        var match = Assert.Single(view.Insights, i => i.Rule == "need-meets-offer");
        Assert.Equal("answer_demand", match.Action);
        Assert.Contains(match.Evidence, e => e.Title == "Ofereço mudas do meu viveiro");
        Assert.Equal(6, Indicator(view, "economy", "open_needs"));
        Assert.Equal(1, Indicator(view, "economy", "open_offers"));
    }

    [Fact]
    public async Task ProjectNeeds_Alerts_AndOpenVotes_BecomeActions_AndOtherTerritoriesNeverCount()
    {
        var f = Create();
        var ana = await PersonAsync(f, "Ana");
        var created = (await f.Projects.CreateAsync(ana, new CreateProjectInput(
            f.TerritoryId, "Mata ciliar do Rio do Peixe (demonstração)", "Replantar 200 mudas nativas na margem.", ProjectArea.Regeneration), Ct)).Value!;
        Assert.True((await f.Projects.AddNeedAsync(ana, created.Id,
            new ProjectNeedInput("Caminhonete para as mudas", ProjectNeedKind.Transport, 1, null), Ct)).IsSuccess);
        var alerts = new InMemoryHealthAlertRepository(f.Data);
        await alerts.AddAsync(new HealthAlert(Guid.NewGuid(), f.TerritoryId, ana, "Lixo na margem do rio", "Sacos plásticos", HealthAlertStatus.Validated, DateTime.UtcNow), Ct);
        await alerts.AddAsync(new HealthAlert(Guid.NewGuid(), f.TerritoryId, ana, "Água turva no rio", "Depois da chuva", HealthAlertStatus.Validated, DateTime.UtcNow), Ct);
        await alerts.AddAsync(new HealthAlert(Guid.NewGuid(), f.TerritoryId, ana, "Ainda não conferido", "Sem conferência", HealthAlertStatus.Pending, DateTime.UtcNow), Ct);
        await new InMemoryVotingRepository(f.Shared).AddAsync(new Voting(Guid.NewGuid(), f.TerritoryId, ana, VotingType.ThemePrioritization,
            "Prioridade do fundo (demonstração)", "Teste", new[] { "Rio", "Praça" }, VotingVisibility.AllMembers, VotingStatus.Open,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow, DateTime.UtcNow), Ct);
        var elsewhere = Guid.NewGuid();
        await DemandAsync(f, elsewhere, ana, "Pedido de outro território");
        await alerts.AddAsync(new HealthAlert(Guid.NewGuid(), elsewhere, ana, "Alerta de outro lugar", "Longe daqui", HealthAlertStatus.Validated, DateTime.UtcNow), Ct);

        var view = await f.Insights.GetAsync(ana, f.TerritoryId, Ct);

        var help = Assert.Single(view.Insights, i => i.Rule == "project-needs-help");
        Assert.Equal("high", help.Confidence);
        Assert.Equal("contribute_project", help.Action);
        Assert.Equal(created.Id, help.ActionTarget!.Id);
        Assert.Contains("Caminhonete", help.Facts["needs"]);
        var care = Assert.Single(view.Insights, i => i.Rule == "alerts-call-for-care");
        Assert.Equal("2", care.Facts["count"]);
        Assert.Single(view.Insights, i => i.Rule == "open-decision");
        Assert.Equal(1, Indicator(view, "community", "active_projects"));
        Assert.Equal(1, Indicator(view, "community", "open_project_needs"));
        Assert.Equal(1, Indicator(view, "nature", "care_projects"));
        Assert.Equal(2, Indicator(view, "nature", "active_alerts"));
        Assert.Equal(0, Indicator(view, "economy", "open_needs"));
        Assert.DoesNotContain(view.Insights, i => i.Rule == "pending-project-approval");
    }

    [Fact]
    public async Task ResidentsOnlyData_IsHiddenFromVisitors_AndAFailingSourceIsUnavailableNotZero()
    {
        var f = Create(naturalAssetsDown: true);
        var ana = await PersonAsync(f, "Ana");
        var visitor = await PersonAsync(f, "Visitante", MembershipRole.Visitor);
        await DemandAsync(f, f.TerritoryId, ana, "Pedido só para vizinhos", visibility: DemandVisibility.ResidentsOnly);
        await f.Projects.CreateAsync(ana, new CreateProjectInput(
            f.TerritoryId, "Horta da rua", "Uma horta para quem mora na rua.", ProjectArea.Food), Ct);

        var forResident = await f.Insights.GetAsync(ana, f.TerritoryId, Ct);
        var forVisitor = await f.Insights.GetAsync(visitor, f.TerritoryId, Ct);
        var anonymous = await f.Insights.GetAsync(null, f.TerritoryId, Ct);

        Assert.Equal(1, Indicator(forResident, "economy", "open_needs"));
        Assert.Equal(1, Indicator(forResident, "community", "active_projects"));
        Assert.Equal(0, Indicator(forVisitor, "economy", "open_needs"));
        // Projetos são de quem é do território (visitante incluído); quem não é membro não os vê: indisponível.
        Assert.Equal(1, Indicator(forVisitor, "community", "active_projects"));
        Assert.Null(Indicator(anonymous, "community", "active_projects"));
        // Pedidos são do território: quem não é membro não os vê, então o número é indisponível, não zero.
        Assert.Null(Indicator(anonymous, "economy", "open_needs"));
        Assert.Null(Indicator(forResident, "nature", "natural_assets"));
        // Projeto em formação (esperando gente) aparece para membros.
        Assert.Equal(1, Indicator(forResident, "governance", "proposed_projects"));
        Assert.DoesNotContain(anonymous.Dimensions.Single(d => d.Key == "governance").Indicators, i => i.Key == "proposed_projects");
    }

    [Fact]
    public async Task DemandsFromSomeoneTheViewerBlocked_AreLeftOut()
    {
        var f = Create();
        var ana = await PersonAsync(f, "Ana");
        var bia = await PersonAsync(f, "Bia");
        await DemandAsync(f, f.TerritoryId, ana, "Preciso de mudas nativas");
        await DemandAsync(f, f.TerritoryId, bia, "Preciso de lenha");
        await new InMemoryUserBlockRepository(f.Data).AddAsync(new Arah.Modules.Moderation.Domain.Moderation.UserBlock(bia, ana, DateTime.UtcNow), Ct);

        var forBia = await f.Insights.GetAsync(bia, f.TerritoryId, Ct);
        var forAna = await f.Insights.GetAsync(ana, f.TerritoryId, Ct);

        Assert.Equal(1, Indicator(forBia, "economy", "open_needs"));
        Assert.Equal(2, Indicator(forAna, "economy", "open_needs"));
    }

    [Fact]
    public async Task ProjectNeedMatchingAnOffer_IsSuggested_UntilDismissedOrSwitchedOff()
    {
        var preferences = new InsightPreferenceMemory();
        var f = Create(preferences: preferences);
        var ana = await PersonAsync(f, "Ana");
        var dani = await PersonAsync(f, "Dani");
        var bia = await PersonAsync(f, "Bia");
        var projectId = (await f.Projects.CreateAsync(ana, new CreateProjectInput(
            f.TerritoryId, "Horta da escola (demonstração)", "Uma horta que alimenta a merenda.", ProjectArea.Food), Ct)).Value!.Id;
        Assert.True((await f.Projects.AddNeedAsync(ana, projectId, new ProjectNeedInput("Enxadas para a horta", ProjectNeedKind.Tool, 4, null), Ct)).IsSuccess);
        await DemandAsync(f, f.TerritoryId, dani, "Empresto enxadas e rastelos", DemandDirection.Offer);

        var view = await f.Insights.GetAsync(bia, f.TerritoryId, Ct);
        var match = Assert.Single(view.Insights, i => i.Rule == "project-need-meets-offer");
        Assert.Equal("connect_offer", match.Action);
        Assert.Equal(projectId, match.ActionTarget!.Id);
        Assert.StartsWith("project-need-meets-offer:", match.Key);
        Assert.Equal(match.Key, TerritoryInsightsService.KeyOf(match));

        // Dispensada por uma pessoa, some só para ela.
        Assert.False(await f.Insights.DismissAsync(bia, f.TerritoryId, "qualquer-coisa", Ct));
        Assert.True(await f.Insights.DismissAsync(bia, f.TerritoryId, match.Key, Ct));
        Assert.DoesNotContain((await f.Insights.GetAsync(bia, f.TerritoryId, Ct)).Insights, i => i.Key == match.Key);
        Assert.Contains((await f.Insights.GetAsync(ana, f.TerritoryId, Ct)).Insights, i => i.Key == match.Key);

        // Só a curadoria eleita desliga a regra no território; desligada, some para todos.
        Assert.False(await f.Insights.SetRuleAsync(ana, f.TerritoryId, "project-need-meets-offer", false, Ct));
        Assert.Null(await f.Insights.SetRuleAsync(ana, f.TerritoryId, "regra-inventada", false, Ct));
        var curator = await PersonAsync(f, "Curadora");
        var membership = await f.Memberships.GetByUserAndTerritoryAsync(curator, f.TerritoryId, Ct);
        await f.Capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), membership!.Id, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, "teste"), Ct);
        Assert.True(await f.Insights.SetRuleAsync(curator, f.TerritoryId, "project-need-meets-offer", false, Ct));
        Assert.DoesNotContain((await f.Insights.GetAsync(ana, f.TerritoryId, Ct)).Insights, i => i.Rule == "project-need-meets-offer");
        var (rules, canEdit) = await f.Insights.GetRulesAsync(curator, f.TerritoryId, Ct);
        Assert.True(canEdit);
        Assert.False(rules.Single(r => r.Rule == "project-need-meets-offer").Enabled);
        Assert.False((await f.Insights.GetRulesAsync(ana, f.TerritoryId, Ct)).CanEdit);
    }

    [Theory]
    [InlineData("Preciso de MUDAS nativas!", new[] { "muda", "nativa" })]
    [InlineData("Ofereço serviço de poda", new[] { "poda" })]
    [InlineData("Água do poço", new[] { "agua", "poco" })]
    [InlineData("Poda nos bairros", new[] { "poda" })]
    public void Keywords_AreNormalized_WithoutFillerWords(string title, string[] expected)
    {
        Assert.Equal(expected.OrderBy(x => x), Arah.Application.Common.TitleKeywords.Of(title).OrderBy(x => x));
    }
}
