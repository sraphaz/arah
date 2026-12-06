using Arah.Domain.Membership;
using Arah.Application.Common;
using Arah.Application.Services;
using Arah.Modules.Map.Domain;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Edge case tests for MapService (ListEntities userId null, ListEntitiesPaged, etc.).
/// </summary>
public sealed class MapServiceEdgeCasesTests
{
    private static readonly Guid TerritoryB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static MapService CreateService(InMemoryDataStore ds, InMemorySharedStore sharedStore)
    {
        var mapRepo = new InMemoryMapRepository(ds);
        var membershipRepo = new InMemoryTerritoryMembershipRepository(sharedStore);
        var userRepo = new InMemoryUserRepository(sharedStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var settingsRepo = new InMemoryMembershipSettingsRepository(sharedStore);
        var capabilityRepo = new InMemoryMembershipCapabilityRepository(sharedStore);
        var featureFlags = new InMemoryFeatureFlagService();
        var accessRules = new MembershipAccessRules(membershipRepo, settingsRepo, userRepo, featureFlags);
        var permissionRepo = new InMemorySystemPermissionRepository(sharedStore);
        var accessEvaluator = new AccessEvaluator(
            membershipRepo,
            capabilityRepo,
            permissionRepo,
            accessRules,
            cache);
        var auditLogger = new InMemoryAuditLogger(ds);
        var blockRepo = new InMemoryUserBlockRepository(ds);
        var relationRepo = new InMemoryMapEntityRelationRepository(ds);
        var uow = new InMemoryUnitOfWork();
        return new MapService(
            mapRepo,
            accessEvaluator,
            auditLogger,
            blockRepo,
            relationRepo,
            uow,
            mapEntityCache: null,
            userBlockCache: null,
            cacheInvalidation: null);
    }

    [Fact]
    public async Task ListEntitiesAsync_WhenUserIdNull_ReturnsOnlyPublic()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);

        var list = await svc.ListEntitiesAsync(TerritoryB, null, CancellationToken.None);

        Assert.NotNull(list);
        Assert.All(list, e => Assert.Equal(MapEntityVisibility.Public, e.Visibility));
    }

    [Fact]
    public async Task SuggestAsync_ByVisitor_ShowsTheSuggestionToItsAuthorButNotToOtherVisitors()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var author = Guid.NewGuid(); // sem vínculo de morador: visitante
        var otherVisitor = Guid.NewGuid();

        var suggested = await svc.SuggestAsync(TerritoryB, author, "Padaria da esquina", "estabelecimento", -23.0, -45.0, CancellationToken.None);
        Assert.True(suggested.IsSuccess, suggested.Error);

        var authorList = await svc.ListEntitiesAsync(TerritoryB, author, CancellationToken.None);
        var authorPage = await svc.ListEntitiesPagedAsync(TerritoryB, author, new PaginationParameters(1, 50), CancellationToken.None);
        var otherList = await svc.ListEntitiesAsync(TerritoryB, otherVisitor, CancellationToken.None);

        Assert.Contains(authorList, e => e.Id == suggested.Value!.Id);
        Assert.Contains(authorPage.Items, e => e.Id == suggested.Value!.Id);
        Assert.DoesNotContain(otherList, e => e.Id == suggested.Value!.Id);
    }

    [Fact]
    public async Task ValidateAsync_Validated_MakesThePlaceVisibleToVisitors()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var author = Guid.NewGuid();
        var visitor = Guid.NewGuid();
        var suggested = await svc.SuggestAsync(TerritoryB, author, "Praça da matriz", "espaço público", -23.0, -45.0, CancellationToken.None);
        Assert.True(suggested.IsSuccess, suggested.Error);
        Assert.DoesNotContain(await svc.ListEntitiesAsync(TerritoryB, visitor, CancellationToken.None), e => e.Id == suggested.Value!.Id);

        var ok = await svc.ValidateAsync(TerritoryB, suggested.Value!.Id, Guid.NewGuid(), MapEntityStatus.Validated, CancellationToken.None);

        Assert.True(ok);
        var visible = await svc.ListEntitiesAsync(TerritoryB, visitor, CancellationToken.None);
        var place = Assert.Single(visible, e => e.Id == suggested.Value!.Id);
        Assert.Equal(MapEntityStatus.Validated, place.Status);
    }

    [Fact]
    public async Task ValidateAsync_RejectedAfterValidated_HidesThePlaceFromVisitorsAgain()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var visitor = Guid.NewGuid();
        var suggested = await svc.SuggestAsync(TerritoryB, Guid.NewGuid(), "Quiosque", "estabelecimento", -23.0, -45.0, CancellationToken.None);
        Assert.True(suggested.IsSuccess, suggested.Error);
        var id = suggested.Value!.Id;

        Assert.True(await svc.ValidateAsync(TerritoryB, id, Guid.NewGuid(), MapEntityStatus.Validated, CancellationToken.None));
        Assert.True(await svc.ValidateAsync(TerritoryB, id, Guid.NewGuid(), MapEntityStatus.Rejected, CancellationToken.None));

        Assert.DoesNotContain(await svc.ListEntitiesAsync(TerritoryB, visitor, CancellationToken.None), e => e.Id == id);
    }

    [Fact]
    public async Task ListEntitiesAsync_CuratorWithoutResidency_SeesOthersSuggestions()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var curator = Guid.NewGuid();
        var membership = new TerritoryMembership(Guid.NewGuid(), curator, TerritoryB, MembershipRole.Visitor,
            ResidencyVerification.None, null, null, DateTime.UtcNow);
        sharedStore.Memberships.Add(membership);
        sharedStore.MembershipCapabilities.Add(new MembershipCapability(
            Guid.NewGuid(), membership.Id, MembershipCapabilityType.Curator, DateTime.UtcNow, curator, membership.Id, "teste"));
        var suggested = await svc.SuggestAsync(TerritoryB, Guid.NewGuid(), "Feira", "espaço público", -23.0, -45.0, CancellationToken.None);
        Assert.True(suggested.IsSuccess, suggested.Error);

        var list = await svc.ListEntitiesAsync(TerritoryB, curator, CancellationToken.None);

        Assert.Contains(list, e => e.Id == suggested.Value!.Id);
    }

    [Fact]
    public async Task ListEntitiesPagedAsync_ReturnsPagedResult()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var paging = new PaginationParameters(1, 10);

        var result = await svc.ListEntitiesPagedAsync(TerritoryB, null, paging, CancellationToken.None);

        Assert.NotNull(result);
        Assert.NotNull(result.Items);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.All(result.Items, e => Assert.Equal(MapEntityVisibility.Public, e.Visibility));
    }

    [Fact]
    public async Task ListEntitiesAsync_WhenResident_ReturnsIncludingResidentsOnly()
    {
        var ds = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var svc = CreateService(ds, sharedStore);
        var residentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        var list = await svc.ListEntitiesAsync(TerritoryB, residentId, CancellationToken.None);

        Assert.NotNull(list);
        var hasResidentsOnly = list.Any(e => e.Visibility == MapEntityVisibility.ResidentsOnly);
        Assert.True(hasResidentsOnly, "Resident should see ResidentsOnly entities.");
    }

    [Fact]
    public async Task ListEntitiesAsync_WhenTerritoryHasNoEntities_ReturnsEmpty()
    {
        var ds = new InMemoryDataStore();
        ds.MapEntities.Clear();
        var sharedStore = new InMemorySharedStore();
        var mapRepo = new InMemoryMapRepository(ds);
        var membershipRepo = new InMemoryTerritoryMembershipRepository(sharedStore);
        var userRepo = new InMemoryUserRepository(sharedStore);
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var settingsRepo = new InMemoryMembershipSettingsRepository(sharedStore);
        var capabilityRepo = new InMemoryMembershipCapabilityRepository(sharedStore);
        var featureFlags = new InMemoryFeatureFlagService();
        var accessRules = new MembershipAccessRules(membershipRepo, settingsRepo, userRepo, featureFlags);
        var permissionRepo = new InMemorySystemPermissionRepository(sharedStore);
        var accessEvaluator = new AccessEvaluator(
            membershipRepo,
            capabilityRepo,
            permissionRepo,
            accessRules,
            cache);
        var auditLogger = new InMemoryAuditLogger(ds);
        var blockRepo = new InMemoryUserBlockRepository(ds);
        var relationRepo = new InMemoryMapEntityRelationRepository(ds);
        var uow = new InMemoryUnitOfWork();
        var svc = new MapService(
            mapRepo,
            accessEvaluator,
            auditLogger,
            blockRepo,
            relationRepo,
            uow,
            null,
            null,
            null);

        var list = await svc.ListEntitiesAsync(TerritoryB, null, CancellationToken.None);

        Assert.NotNull(list);
        Assert.Empty(list);
    }
}
