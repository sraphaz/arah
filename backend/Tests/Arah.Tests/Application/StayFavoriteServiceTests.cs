using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Favoritas da hospedagem (AC-F18-21): quem marca, o que aparece e em que ordem.</summary>
public sealed class StayFavoriteServiceTests
{
    private sealed class Fixture
    {
        private readonly InMemoryTerritoryMembershipRepository _memberships;

        public Fixture()
        {
            var shared = new InMemorySharedStore();
            var data = new InMemoryDataStore();
            _memberships = new InMemoryTerritoryMembershipRepository(shared);
            var users = new InMemoryUserRepository(shared);
            var access = new AccessEvaluator(
                _memberships,
                new InMemoryMembershipCapabilityRepository(shared),
                new InMemorySystemPermissionRepository(shared),
                new MembershipAccessRules(_memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
                CacheTestHelper.CreateDistributedCacheService());
            Blocks = new InMemoryUserBlockRepository(data);
            Repo = new InMemoryStayFavoriteRepository(shared);
            Stays = new StayService(
                new InMemoryStayRepository(shared), _memberships, access, users, Blocks, new InMemoryUnitOfWork(), new InMemoryOutbox(data));
            Service = new StayFavoriteService(Repo, Stays, _memberships, Blocks, users);
        }

        public Guid TerritoryId { get; } = Guid.NewGuid();
        public InMemoryUserBlockRepository Blocks { get; }
        public InMemoryStayFavoriteRepository Repo { get; }
        public StayService Stays { get; }
        public StayFavoriteService Service { get; }

        public async Task<Guid> MemberAsync(MembershipRole role)
        {
            var userId = Guid.NewGuid();
            await _memberships.AddAsync(
                new TerritoryMembership(Guid.NewGuid(), userId, TerritoryId, role,
                    role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None, null, null, DateTime.UtcNow),
                CancellationToken.None);
            return userId;
        }

        public async Task<Guid> ListingAsync(Guid host) => (await Stays.CreateListingAsync(
            host, TerritoryId, new StayListingInput("Casa", null, StayKind.WholeHome, 4, 18_000, 1, null, StayListingStatus.Active),
            CancellationToken.None)).Value!.Listing.Id;

        public async Task<Guid[]> FavoritesAsync(Guid userId) =>
            (await Service.ListAsync(userId, TerritoryId, 1, 20, CancellationToken.None)).Items.Select(i => i.Listing.Id).ToArray();
    }

    [Fact]
    public async Task Favorites_AreOnlyMine_LastMarkedFirst_AndMarkingTwiceChangesNothing()
    {
        var f = new Fixture();
        var host = await f.MemberAsync(MembershipRole.Resident);
        var ana = await f.MemberAsync(MembershipRole.Visitor);
        var bia = await f.MemberAsync(MembershipRole.Visitor);
        var (first, second, third) = (await f.ListingAsync(host), await f.ListingAsync(host), await f.ListingAsync(host));
        foreach (var (listing, minutes) in new[] { (second, 1), (first, 2), (second, 3) })
        {
            await f.Repo.AddAsync(ana, new StayFavorite(listing, DateTime.UtcNow.AddMinutes(minutes)), CancellationToken.None);
        }

        Assert.Equal(new[] { first, second }, await f.FavoritesAsync(ana));
        Assert.Empty(await f.FavoritesAsync(bia));
        Assert.Equal(second, Assert.Single(await f.Service.MarkedAsync(ana, new[] { second, third }, CancellationToken.None)));

        await f.Service.RemoveAsync(ana, first, CancellationToken.None);
        Assert.Equal(new[] { second }, await f.FavoritesAsync(ana));
    }

    [Fact]
    public async Task OnlySomeoneWhoSeesTheStay_MarksIt_AndNotTheHost()
    {
        var f = new Fixture();
        var host = await f.MemberAsync(MembershipRole.Resident);
        var ana = await f.MemberAsync(MembershipRole.Visitor);
        var listing = await f.ListingAsync(host);

        Assert.True((await f.Service.AddAsync(ana, listing, CancellationToken.None)).IsSuccess);
        Assert.Equal(CommunityError.Invalid, (await f.Service.AddAsync(host, listing, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.AddAsync(Guid.NewGuid(), listing, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.AddAsync(ana, Guid.NewGuid(), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task PausedOrBlocked_LeavesTheList_AndComesBack()
    {
        var f = new Fixture();
        var host = await f.MemberAsync(MembershipRole.Resident);
        var ana = await f.MemberAsync(MembershipRole.Visitor);
        var listing = await f.ListingAsync(host);
        await f.Service.AddAsync(ana, listing, CancellationToken.None);

        await f.Stays.SetListingStatusAsync(host, listing, StayListingStatus.Paused, CancellationToken.None);
        Assert.Empty(await f.FavoritesAsync(ana));
        await f.Stays.SetListingStatusAsync(host, listing, StayListingStatus.Active, CancellationToken.None);
        Assert.Equal(new[] { listing }, await f.FavoritesAsync(ana));

        await f.Blocks.AddAsync(new UserBlock(ana, host, DateTime.UtcNow), CancellationToken.None);
        Assert.Empty(await f.FavoritesAsync(ana));
    }
}
