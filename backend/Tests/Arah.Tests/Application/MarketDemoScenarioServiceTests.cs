using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Dados de demonstração do Mercado: só a administração; tudo marcado; rodar de novo não duplica.</summary>
public sealed class MarketDemoScenarioServiceTests
{
    private static readonly Guid TerritoryB = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private sealed record Fixture(MarketDemoScenarioService Service, InMemoryDataStore Data, InMemorySharedStore Shared,
        InMemoryFeatureFlagService Flags, Guid Admin);

    private static async Task<Fixture> CreateAsync()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var permissions = new InMemorySystemPermissionRepository(shared);
        var flags = new InMemoryFeatureFlagService();
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            permissions,
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, flags),
            CacheTestHelper.CreateDistributedCacheService());
        var admin = Guid.NewGuid();
        await permissions.AddAsync(new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, null, null, null),
            CancellationToken.None);
        var unitOfWork = new InMemoryUnitOfWork();
        var service = new MarketDemoScenarioService(
            new InMemoryTerritoryRepository(shared),
            users,
            new InMemoryStoreRepository(data),
            new InMemoryStoreItemRepository(data),
            new InMemoryTerritoryEventRepository(data),
            new InMemoryVotingRepository(shared),
            new PlatformFeeService(new InMemoryPlatformFeeConfigRepository(data), unitOfWork),
            new InMemoryTerritoryPayoutConfigRepository(data),
            flags,
            access,
            unitOfWork);
        return new Fixture(service, data, shared, flags, admin);
    }

    [Fact]
    public async Task Admin_CreatesMarkedDemoData_OnceOnly()
    {
        var f = await CreateAsync();

        var first = await f.Service.RunAsync(f.Admin, TerritoryB, CancellationToken.None);

        Assert.Equal(MarketDemoStatus.Done, first.Status);
        Assert.Equal(4, first.Stores);
        Assert.True(first.EventCreated);
        Assert.True(first.VotingCreated);
        Assert.True(f.Flags.IsEnabled(TerritoryB, FeatureFlag.MarketplaceEnabled));
        var stores = f.Data.TerritoryStores.Where(s => s.TerritoryId == TerritoryB && s.DisplayName.Contains(MarketDemoScenarioService.Marker)).ToList();
        Assert.Equal(4, stores.Count);
        Assert.All(f.Data.StoreItems.Where(i => stores.Any(s => s.Id == i.StoreId)), i => Assert.Contains(MarketDemoScenarioService.Marker, i.Title));
        Assert.Contains(f.Data.PlatformFeeConfigs, c => c.TerritoryId == TerritoryB && c.ItemType == ItemType.Product && c.FeeValue == 0.03m);

        // Contas de demonstração não viram moradores (não mexem na fundação do território).
        Assert.Empty((await new InMemoryTerritoryMembershipRepository(f.Shared).ListResidentUserIdsAsync(TerritoryB, CancellationToken.None))
            .Where(id => f.Data.TerritoryStores.Any(s => s.OwnerUserId == id)));

        var again = await f.Service.RunAsync(f.Admin, TerritoryB, CancellationToken.None);
        Assert.Equal(MarketDemoStatus.AlreadyThere, again.Status);
        Assert.Equal(4, f.Data.TerritoryStores.Count(s => s.TerritoryId == TerritoryB && s.DisplayName.Contains(MarketDemoScenarioService.Marker)));
    }

    [Fact]
    public async Task NotAdmin_IsForbidden()
    {
        var f = await CreateAsync();

        var result = await f.Service.RunAsync(Guid.NewGuid(), TerritoryB, CancellationToken.None);

        Assert.Equal(MarketDemoStatus.Forbidden, result.Status);
        Assert.False(f.Flags.IsEnabled(TerritoryB, FeatureFlag.MarketplaceEnabled) && f.Data.TerritoryStores.Any(s => s.DisplayName.Contains(MarketDemoScenarioService.Marker)));
    }
}
