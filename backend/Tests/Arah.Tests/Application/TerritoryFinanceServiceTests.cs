using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Locks;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Gestão financeira do território: limite de pessoas (configurável) mesmo com nomeações ao mesmo tempo.</summary>
public sealed class TerritoryFinanceServiceTests
{
    private sealed class NoEvents : IEventBus
    {
        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken) where TEvent : IAppEvent => Task.CompletedTask;
    }

    private sealed record Fixture(TerritoryFinanceService Service, InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities, InMemoryUserRepository Users, Guid TerritoryId);

    private static Fixture Create(int maxManagers)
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
        var capabilityService = new MembershipCapabilityService(capabilities, memberships, new NoEvents(), new InMemoryUnitOfWork(), new InMemoryAuditLogger(data));
        var service = new TerritoryFinanceService(access, memberships, capabilities, capabilityService, users,
            new PayoutConsolidationService(new InMemoryCheckoutRepository(data), new InMemoryFeeSplitRuleRepository(data)),
            new InMemoryPlatformFinancialBalanceRepository(data),
            new TerritoryFinanceOptions { MaxManagers = maxManagers }, new InMemoryResourceLock());
        return new Fixture(service, memberships, capabilities, users, Guid.NewGuid());
    }

    private static async Task<Guid> ResidentAsync(Fixture f, string name)
    {
        var userId = Guid.NewGuid();
        await f.Users.AddAsync(new User(userId, name, $"{userId:N}@example.com", "123.456.789-00", null, null, null, "google", $"ext-{userId:N}", DateTime.UtcNow), CancellationToken.None);
        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), userId, f.TerritoryId, MembershipRole.Resident,
            ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow), CancellationToken.None);
        return userId;
    }

    private static async Task<Guid> CuratorAsync(Fixture f)
    {
        var userId = await ResidentAsync(f, "Curadora");
        var membership = await f.Memberships.GetByUserAndTerritoryAsync(userId, f.TerritoryId, CancellationToken.None);
        await f.Capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), membership!.Id, MembershipCapabilityType.Curator, DateTime.UtcNow, null, null, "teste"),
            CancellationToken.None);
        return userId;
    }

    [Fact]
    public async Task AppointmentsAtOnce_NeverPassTheLimit()
    {
        var f = Create(maxManagers: 2);
        var curator = await CuratorAsync(f);
        var residents = new List<Guid>();
        for (var i = 0; i < 6; i++) residents.Add(await ResidentAsync(f, $"Morador {i}"));

        var results = await Task.WhenAll(residents.Select(r =>
            Task.Run(() => f.Service.AppointAsync(curator, f.TerritoryId, r, CancellationToken.None))));

        Assert.Equal(2, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal(CommunityError.Conflict, r.Error));
        var team = await f.Service.GetTeamAsync(curator, f.TerritoryId, CancellationToken.None);
        Assert.Equal(2, team.Value!.Managers.Count);
    }

    [Fact]
    public async Task CandidatesAreResidentsNotYetOnTheTeam_FilteredByName()
    {
        var f = Create(maxManagers: 3);
        var curator = await CuratorAsync(f);
        var ana = await ResidentAsync(f, "Ana Souza");
        await ResidentAsync(f, "Bruno Lima");
        await f.Service.AppointAsync(curator, f.TerritoryId, ana, CancellationToken.None);

        var found = await f.Service.SearchCandidatesAsync(curator, f.TerritoryId, "bru", CancellationToken.None);
        Assert.Equal("Bruno Lima", Assert.Single(found.Value!).DisplayName);
        var all = await f.Service.SearchCandidatesAsync(curator, f.TerritoryId, null, CancellationToken.None);
        Assert.DoesNotContain(all.Value!, c => c.UserId == ana);

        // A gestão vê os números; quem não é curadoria não nomeia.
        Assert.True((await f.Service.GetOverviewAsync(ana, f.TerritoryId, null, CancellationToken.None)).IsSuccess);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.SearchCandidatesAsync(ana, f.TerritoryId, null, CancellationToken.None)).Error);
    }

    [Fact]
    public void Options_AreValidatedOnStartup()
    {
        Assert.Throws<InvalidOperationException>(() => new TerritoryFinanceOptions { MaxManagers = 0 }.Validate());
        Assert.Throws<InvalidOperationException>(() => new TerritoryFinanceOptions { OverviewDays = 400, MaxOverviewDays = 366 }.Validate());
        new TerritoryFinanceOptions().Validate();
    }
}
