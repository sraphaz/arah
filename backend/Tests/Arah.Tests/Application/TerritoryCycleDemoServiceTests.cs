using Arah.Application.Services;
using Arah.Application.Services.Insights;
using Arah.Application.Services.Projects;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Cenário do Rio do Peixe (FASE63/64): só a administração cria; tudo marcado; não duplica; e a Visão do território
/// enxerga o ciclo inteiro — pedidos parecidos, oferta do viveiro, projeto que precisa de ajuda e alertas.
/// </summary>
public sealed class TerritoryCycleDemoServiceTests
{
    private static readonly Guid TerritoryB = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Admin_CreatesTheRiverScenarioOnce_AndInsightsSeeTheWholeCycle()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var permissions = new InMemorySystemPermissionRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            permissions,
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var admin = Guid.NewGuid();
        await permissions.AddAsync(new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, null, null, null), Ct);
        var events = new InMemoryTerritoryEventRepository(data);
        var demands = new InMemoryDemandRepository(shared);
        var alerts = new InMemoryHealthAlertRepository(data);
        var store = new TerritoryProjectMemory();
        var demo = new TerritoryCycleDemoService(new InMemoryTerritoryRepository(shared), users, demands, events, alerts, store, access,
            new InMemoryUnitOfWork());

        Assert.Equal(CycleDemoStatus.Forbidden, (await demo.RunAsync(Guid.NewGuid(), TerritoryB, Ct)).Status);

        var first = await demo.RunAsync(admin, TerritoryB, Ct);
        var again = await demo.RunAsync(admin, TerritoryB, Ct);

        Assert.Equal(CycleDemoStatus.Done, first.Status);
        Assert.Equal(CycleDemoStatus.AlreadyThere, again.Status);
        var (projects, total) = await store.ListAsync(TerritoryB,
            new Arah.Application.Interfaces.TerritoryProjectQuery(Enum.GetValues<ProjectStatus>(), null, true, 0, 50), Ct);
        Assert.Equal(3, total);
        Assert.All(projects, p => Assert.Contains(TerritoryCycleDemoService.Marker, p.Title));
        Assert.Contains(projects, p => p.Status == ProjectStatus.Proposed && p.RequestsTerritoryFund);
        Assert.Contains(projects, p => p.Status == ProjectStatus.Completed && p.Learnings is not null);

        // Uma moradora vê o ciclo na Visão do território.
        var resident = Guid.NewGuid();
        await users.AddAsync(new User(resident, "Moradora", $"{resident:N}@example.com", "123.456.789-00", null, null, null, "google",
            $"ext-{resident:N}", DateTime.UtcNow), Ct);
        await memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), resident, TerritoryB, MembershipRole.Resident,
            ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow), Ct);
        var groupBuys = new InMemoryGroupBuyRepository(shared);
        var votings = new InMemoryVotingRepository(shared);
        var naturalAssets = new InMemoryNaturalAssetRepository(data);
        var projectService = new TerritoryProjectService(store, access, users, new InMemoryMapRepository(data), events, demands, groupBuys,
            votings, naturalAssets, alerts);
        var insights = new TerritoryInsightsService(access, demands, groupBuys, new InMemoryStoreRepository(data), events, naturalAssets,
            alerts, votings, projectService, new InMemoryUserBlockRepository(data));

        var view = await insights.GetAsync(resident, TerritoryB, Ct);

        Assert.Equal("muda", Assert.Single(view.Insights, i => i.Rule == "similar-needs").Facts["keyword"]);
        Assert.Contains(view.Insights, i => i.Rule == "need-meets-offer");
        Assert.Contains(view.Insights, i => i.Rule == "project-needs-help" && i.Evidence[0].Title == TerritoryCycleDemoService.ProjectTitle);
        Assert.Contains(view.Insights, i => i.Rule == "alerts-call-for-care");

        // O projeto mostra o mutirão, a oferta do viveiro e os alertas como vínculos disponíveis.
        var main = projects.Single(p => p.Title == TerritoryCycleDemoService.ProjectTitle);
        var detail = await projectService.GetAsync(resident, TerritoryB, main.Id, Ct);
        Assert.Equal(4, detail.Project!.Links.Count(l => l.Available));
        Assert.Contains(detail.Project.Links, l => l.Link.Kind == ProjectLinkKind.Event);
    }
}
