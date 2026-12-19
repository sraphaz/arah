using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Map.Domain;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>"Esta loja é minha": só quem tem loja pede; a curadoria confirma; um lugar, um dono.</summary>
public sealed class PlaceClaimServiceTests
{
    private sealed record Fixture(
        PlaceClaimService Service,
        InMemoryDataStore Data,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemoryUserRepository Users,
        Guid TerritoryId,
        MapEntity Place);

    private static async Task<Fixture> CreateAsync()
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
        var territoryId = Guid.NewGuid();
        var map = new InMemoryMapRepository(data);
        var place = new MapEntity(Guid.NewGuid(), territoryId, Guid.NewGuid(), "Padaria do Largo (demo)", "estabelecimento", -22.59, -46.53,
            MapEntityStatus.Suggested, MapEntityVisibility.Public, 0, DateTime.UtcNow);
        await map.AddAsync(place, CancellationToken.None);
        var service = new PlaceClaimService(new PlaceClaimMemory(), map, new InMemoryStoreRepository(data), users, access);
        return new Fixture(service, data, memberships, capabilities, users, territoryId, place);
    }

    private static async Task<Guid> ResidentAsync(Fixture f, string name)
    {
        var userId = Guid.NewGuid();
        await f.Users.AddAsync(new User(userId, name, $"{userId:N}@example.com", "123.456.789-00", null, null, null, "google", $"ext-{userId:N}", DateTime.UtcNow), CancellationToken.None);
        await f.Memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), userId, f.TerritoryId, MembershipRole.Resident,
            ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow), CancellationToken.None);
        return userId;
    }

    private static async Task<Guid> SellerAsync(Fixture f, string name)
    {
        var userId = await ResidentAsync(f, name);
        await new InMemoryStoreRepository(f.Data).AddAsync(new Store(Guid.NewGuid(), f.TerritoryId, userId, $"Loja de {name}", null,
            StoreStatus.Active, false, StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);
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
    public async Task WithoutAStore_TheClaimAsksToOpenOneFirst()
    {
        var f = await CreateAsync();
        var resident = await ResidentAsync(f, "Ana");

        var (outcome, _) = await f.Service.ClaimAsync(resident, f.TerritoryId, f.Place.Id, CancellationToken.None);

        Assert.Equal(PlaceClaimOutcome.NeedsStore, outcome);
    }

    [Fact]
    public async Task CuratorApproves_ThePlaceShowsTheStore_AndNoOneElseCanTakeIt()
    {
        var f = await CreateAsync();
        var ana = await SellerAsync(f, "Ana");
        var bia = await SellerAsync(f, "Bia");
        var curator = await CuratorAsync(f);

        var (created, claim) = await f.Service.ClaimAsync(ana, f.TerritoryId, f.Place.Id, CancellationToken.None);
        Assert.Equal(PlaceClaimOutcome.Created, created);
        var (again, same) = await f.Service.ClaimAsync(ana, f.TerritoryId, f.Place.Id, CancellationToken.None);
        Assert.Equal(PlaceClaimOutcome.AlreadyPending, again);
        Assert.Equal(claim!.Id, same!.Id);
        var (_, biaClaim) = await f.Service.ClaimAsync(bia, f.TerritoryId, f.Place.Id, CancellationToken.None);

        Assert.Null(await f.Service.StoreForPlaceAsync(f.TerritoryId, f.Place.Id, CancellationToken.None));
        var pending = await f.Service.ListForCurationAsync(curator, f.TerritoryId, PlaceClaimStatus.Pending, CancellationToken.None);
        Assert.Equal(2, pending!.Count);
        Assert.Equal("Padaria do Largo (demo)", pending[0].PlaceName);

        Assert.Equal(PlaceClaimDecisionOutcome.Forbidden,
            await f.Service.DecideAsync(bia, f.TerritoryId, claim.Id, approve: true, CancellationToken.None));
        Assert.Equal(PlaceClaimDecisionOutcome.Done,
            await f.Service.DecideAsync(curator, f.TerritoryId, claim.Id, approve: true, CancellationToken.None));

        var link = await f.Service.StoreForPlaceAsync(f.TerritoryId, f.Place.Id, CancellationToken.None);
        Assert.Equal("Loja de Ana", link!.StoreName);
        Assert.Equal(PlaceClaimDecisionOutcome.PlaceTaken,
            await f.Service.DecideAsync(curator, f.TerritoryId, biaClaim!.Id, approve: true, CancellationToken.None));
        var (late, _) = await f.Service.ClaimAsync(await SellerAsync(f, "Caio"), f.TerritoryId, f.Place.Id, CancellationToken.None);
        Assert.Equal(PlaceClaimOutcome.AlreadyOwned, late);
    }

    [Fact]
    public async Task NotACurator_CannotListClaims()
    {
        var f = await CreateAsync();
        var ana = await SellerAsync(f, "Ana");

        Assert.Null(await f.Service.ListForCurationAsync(ana, f.TerritoryId, null, CancellationToken.None));
    }

    [Fact]
    public async Task PlaceFromAnotherTerritory_IsNotFound()
    {
        var f = await CreateAsync();
        var ana = await SellerAsync(f, "Ana");

        var (outcome, _) = await f.Service.ClaimAsync(ana, Guid.NewGuid(), f.Place.Id, CancellationToken.None);

        Assert.Equal(PlaceClaimOutcome.PlaceNotFound, outcome);
    }
}
