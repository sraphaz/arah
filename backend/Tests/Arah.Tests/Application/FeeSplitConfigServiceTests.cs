using Arah.Application.Services;
using Arah.Domain.Financial;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Locks;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Divisão da taxa por território: curadoria eleita ou administração; piso da plataforma; nunca retroage.</summary>
public sealed class FeeSplitConfigServiceTests
{
    private sealed record Fixture(
        FeeSplitConfigService Service,
        InMemoryDataStore Data,
        InMemoryFeeSplitRuleRepository Rules,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemorySystemPermissionRepository Permissions,
        InMemoryUserRepository Users,
        Guid TerritoryId);

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var permissions = new InMemorySystemPermissionRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            capabilities,
            permissions,
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var rules = new InMemoryFeeSplitRuleRepository(data);
        var territoryId = Guid.NewGuid();
        data.FeeSplitRules.Add(new FeeSplitRule(Guid.NewGuid(), territoryId, TransactionQuoteService.DefaultRevenueType,
            40m, 30m, 30m, DateTimeOffset.UtcNow.AddYears(-1)));
        var service = new FeeSplitConfigService(rules, access, new InMemoryUnitOfWork(), new InMemoryResourceLock(),
            new FeeSplitOptions { MinPlatformSharePercent = 20m });
        return new Fixture(service, data, rules, memberships, capabilities, permissions, users, territoryId);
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
    public async Task Curator_ChangesTheSplit_FromNowOn_AndOldOrdersKeepTheOldOne()
    {
        var f = Create();
        var curator = await CuratorAsync(f);
        var before = DateTimeOffset.UtcNow.AddMinutes(-5);

        Assert.Equal(FeeSplitChangeOutcome.Done,
            await f.Service.SetAsync(curator, f.TerritoryId, 30m, 45m, 25m, CancellationToken.None));

        var now = await f.Rules.GetActiveAsync(f.TerritoryId, TransactionQuoteService.DefaultRevenueType, DateTimeOffset.UtcNow.AddSeconds(1), CancellationToken.None);
        Assert.Equal(45m, now!.TerritoryFundSharePercent);
        var old = await f.Rules.GetActiveAsync(f.TerritoryId, TransactionQuoteService.DefaultRevenueType, before, CancellationToken.None);
        Assert.Equal(30m, old!.TerritoryFundSharePercent);

        Assert.Equal(FeeSplitChangeOutcome.Unchanged,
            await f.Service.SetAsync(curator, f.TerritoryId, 30m, 45m, 25m, CancellationToken.None));
    }

    [Fact]
    public async Task Curator_CannotGoBelowThePlatformFloor_ButAdminCan()
    {
        var f = Create();
        var curator = await CuratorAsync(f);
        var admin = Guid.NewGuid();
        await f.Permissions.AddAsync(new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, null, null, null),
            CancellationToken.None);

        Assert.Equal(FeeSplitChangeOutcome.BelowPlatformFloor,
            await f.Service.SetAsync(curator, f.TerritoryId, 50m, 40m, 10m, CancellationToken.None));
        Assert.Equal(FeeSplitChangeOutcome.Done,
            await f.Service.SetAsync(admin, f.TerritoryId, 50m, 40m, 10m, CancellationToken.None));
    }

    [Fact]
    public async Task Resident_CannotChange_AndTheSumMustBe100()
    {
        var f = Create();
        var resident = await ResidentAsync(f, "Ana");
        var curator = await CuratorAsync(f);

        Assert.Equal(FeeSplitChangeOutcome.Forbidden,
            await f.Service.SetAsync(resident, f.TerritoryId, 40m, 30m, 30m, CancellationToken.None));
        Assert.Equal(FeeSplitChangeOutcome.Invalid,
            await f.Service.SetAsync(curator, f.TerritoryId, 40m, 30m, 40m, CancellationToken.None));
        Assert.Equal(FeeSplitChangeOutcome.Invalid,
            await f.Service.SetAsync(curator, f.TerritoryId, 33.333m, 33.333m, 33.334m, CancellationToken.None));
    }

    [Fact]
    public async Task HugeValues_AreInvalid_NotAnOverflow()
    {
        var f = Create();
        var curator = await CuratorAsync(f);

        Assert.Equal(FeeSplitChangeOutcome.Invalid,
            await f.Service.SetAsync(curator, f.TerritoryId, decimal.MaxValue, 1m, 0m, CancellationToken.None));
    }

    [Fact]
    public void ZeroPlatform_SplitNeverGoesNegative_AndSumsToTheFee()
    {
        var rule = new FeeSplitRule(Guid.NewGuid(), Guid.NewGuid(), TransactionQuoteService.DefaultRevenueType,
            50m, 50m, 0m, DateTimeOffset.UtcNow);

        var lines = FeeSplitCalculator.Build(0.03m, rule);

        Assert.All(lines, l => Assert.True(l.Amount >= 0));
        Assert.Equal(0.03m, lines.Sum(l => l.Amount));
    }
}
