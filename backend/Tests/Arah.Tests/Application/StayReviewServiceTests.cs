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

/// <summary>Avaliações da hospedagem (AC-F18-23): quem avalia, quando, e o que cada pessoa vê.</summary>
public sealed class StayReviewServiceTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed class Fixture
    {
        private readonly InMemorySharedStore _shared = new();
        private readonly InMemoryTerritoryMembershipRepository _memberships;

        public Fixture()
        {
            var data = new InMemoryDataStore();
            _memberships = new InMemoryTerritoryMembershipRepository(_shared);
            var users = new InMemoryUserRepository(_shared);
            var access = new AccessEvaluator(
                _memberships,
                new InMemoryMembershipCapabilityRepository(_shared),
                new InMemorySystemPermissionRepository(_shared),
                new MembershipAccessRules(_memberships, new InMemoryMembershipSettingsRepository(_shared), users, new InMemoryFeatureFlagService()),
                CacheTestHelper.CreateDistributedCacheService());
            var stays = new InMemoryStayRepository(_shared);
            Blocks = new InMemoryUserBlockRepository(data);
            Stays = new StayService(stays, _memberships, access, users, Blocks, new InMemoryUnitOfWork(), new InMemoryOutbox(data));
            Repo = new InMemoryStayReviewRepository(_shared);
            Service = new StayReviewService(Repo, stays, Stays, Blocks, users);
        }

        public Guid TerritoryId { get; } = Guid.NewGuid();
        public InMemoryUserBlockRepository Blocks { get; }
        public InMemoryStayReviewRepository Repo { get; }
        public StayService Stays { get; }
        public StayReviewService Service { get; }

        public async Task<Guid> MemberAsync(MembershipRole role = MembershipRole.Visitor)
        {
            var userId = Guid.NewGuid();
            await _memberships.AddAsync(
                new TerritoryMembership(Guid.NewGuid(), userId, TerritoryId, role,
                    role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None, null, null, DateTime.UtcNow),
                CancellationToken.None);
            return userId;
        }

        public async Task<StayListing> ListingAsync() => (await Stays.CreateListingAsync(
            await MemberAsync(MembershipRole.Resident), TerritoryId,
            new StayListingInput("Casa", null, StayKind.WholeHome, 4, 18_000, 1, null, StayListingStatus.Active),
            CancellationToken.None)).Value!.Listing;

        /// <summary>Uma estadia de duas noites que terminou há <paramref name="daysAgo"/> dias.</summary>
        public StayRequest Ended(StayListing listing, Guid guest, int daysAgo = 1)
        {
            var request = Request(listing, guest, Today.AddDays(-daysAgo));
            _shared.StayRequests.Add(request);
            return request;
        }

        public Task<CommunityResult<StayReviewView>> ReviewAsync(Guid userId, StayRequest request, int rating = 5, string? comment = null) =>
            Service.AddAsync(userId, request.Id, rating, comment, CancellationToken.None);

        public async Task<IReadOnlyList<StayReviewView>> ListAsync(Guid userId, StayListing listing) =>
            (await Service.ListAsync(userId, listing.Id, 1, 20, CancellationToken.None)).Value!.Items;

        public async Task<StayRating?> RatingAsync(Guid userId, StayListing listing) =>
            (await Service.RatingsAsync(userId, new[] { listing.Id }, CancellationToken.None)).GetValueOrDefault(listing.Id);
    }

    private static StayRequest Request(
        StayListing listing, Guid guest, DateOnly checkOut, StayRequestStatus status = StayRequestStatus.Accepted, DateTime? checkedOutAt = null) =>
        new(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guest, checkOut.AddDays(-2), checkOut, 1, "",
            listing.NightlyPriceCents, status, DateTime.UtcNow, DateTime.UtcNow, checkedInAtUtc: checkedOutAt?.AddDays(-1), checkedOutAtUtc: checkedOutAt);

    [Theory]
    [InlineData(1, StayRequestStatus.Accepted, true)]
    [InlineData(StayRequest.ReviewWindowDays, StayRequestStatus.Accepted, true)]
    [InlineData(StayRequest.ReviewWindowDays + 1, StayRequestStatus.Accepted, false)]
    [InlineData(0, StayRequestStatus.Accepted, false)]
    [InlineData(-1, StayRequestStatus.Accepted, false)]
    [InlineData(1, StayRequestStatus.Pending, false)]
    [InlineData(1, StayRequestStatus.Declined, false)]
    [InlineData(1, StayRequestStatus.Cancelled, false)]
    public async Task OnlyAnAcceptedStayThatEnded_CanBeReviewed_ForThirtyDays(int endedDaysAgo, StayRequestStatus status, bool expected)
    {
        var listing = await new Fixture().ListingAsync();

        Assert.Equal(expected, Request(listing, Guid.NewGuid(), Today.AddDays(-endedDaysAgo), status).CanReview(Today));
    }

    [Fact]
    public async Task MarkedCheckOut_OpensTheReviewRightAway_AndNeverStretchesTheWindow()
    {
        var listing = await new Fixture().ListingAsync();
        var now = DateTime.UtcNow;

        Assert.True(Request(listing, Guid.NewGuid(), Today.AddDays(1), checkedOutAt: now).CanReview(Today));
        Assert.False(Request(listing, Guid.NewGuid(), Today.AddDays(-40), checkedOutAt: now).CanReview(Today));
    }

    [Fact]
    public async Task OnlyTheGuest_ReviewsTheStay_Once()
    {
        var f = new Fixture();
        var listing = await f.ListingAsync();
        var guest = await f.MemberAsync();
        var stay = f.Ended(listing, guest);

        Assert.Equal(CommunityError.Forbidden, (await f.ReviewAsync(listing.HostUserId, stay)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.ReviewAsync(await f.MemberAsync(), stay)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.ReviewAsync(guest, stay, rating: 0)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.ReviewAsync(guest, stay, rating: 6)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.ReviewAsync(guest, stay, comment: new string('a', StayReview.MaxCommentLength + 1))).Error);
        Assert.Equal(CommunityError.Conflict, (await f.ReviewAsync(guest, f.Ended(listing, guest, daysAgo: 31))).Error);

        Assert.Equal("Muito bom", (await f.ReviewAsync(guest, stay, 4, "  Muito bom ")).Value!.Review.Comment);
        Assert.Equal(CommunityError.Conflict, (await f.ReviewAsync(guest, stay, 1)).Error);
        Assert.Equal(4, Assert.Single(await f.ListAsync(guest, listing)).Review.Rating);
    }

    [Fact]
    public async Task Reviewable_LeavesOutWhatWasReviewed_AndIsOnlyForTheGuest()
    {
        var f = new Fixture();
        var listing = await f.ListingAsync();
        var guest = await f.MemberAsync();
        var (reviewed, open, late) = (f.Ended(listing, guest), f.Ended(listing, guest, daysAgo: 5), f.Ended(listing, guest, daysAgo: 60));
        await f.ReviewAsync(guest, reviewed);
        var all = new[] { reviewed, open, late };

        Assert.Equal(open.Id, Assert.Single(await f.Service.ReviewableAsync(guest, all, CancellationToken.None)));
        Assert.Empty(await f.Service.ReviewableAsync(listing.HostUserId, all, CancellationToken.None));
    }

    [Fact]
    public async Task RatingAndComments_LeaveOutWhoThePersonBlocked()
    {
        var f = new Fixture();
        var (listing, other) = (await f.ListingAsync(), await f.ListingAsync());
        var (ana, bia, reader) = (await f.MemberAsync(), await f.MemberAsync(), await f.MemberAsync());
        await f.ReviewAsync(ana, f.Ended(listing, ana), 5);
        await f.ReviewAsync(bia, f.Ended(listing, bia), 2);

        Assert.Equal(new StayRating(3.5, 2), await f.RatingAsync(reader, listing));
        Assert.Null(await f.RatingAsync(reader, other));
        Assert.Equal(new[] { bia, ana }, (await f.ListAsync(reader, listing)).Select(r => r.Review.AuthorUserId));

        await f.Blocks.AddAsync(new UserBlock(reader, bia, DateTime.UtcNow), CancellationToken.None);
        Assert.Equal(new StayRating(5, 1), await f.RatingAsync(reader, listing));
        Assert.Equal(ana, Assert.Single(await f.ListAsync(reader, listing)).Review.AuthorUserId);
    }

    [Fact]
    public async Task Export_ReadsTheOldestFirst_SoANewReviewDoesNotShiftThePages()
    {
        var f = new Fixture();
        var (guest, listing, now) = (await f.MemberAsync(), await f.ListingAsync(), DateTime.UtcNow);
        async Task<Guid> AddAsync(int minutes)
        {
            var review = new StayReview(Guid.NewGuid(), Guid.NewGuid(), listing.Id, guest, 5, null, now.AddMinutes(minutes));
            await f.Repo.TryAddAsync(review, CancellationToken.None);
            return review.Id;
        }

        var (first, second) = (await AddAsync(1), await AddAsync(2));
        Assert.Equal(first, Assert.Single(await f.Repo.ListByAuthorAsync(guest, 0, 1, CancellationToken.None)).Id);
        var third = await AddAsync(3);
        Assert.Equal(new[] { second, third }, (await f.Repo.ListByAuthorAsync(guest, 1, 5, CancellationToken.None)).Select(r => r.Id));
    }

    [Fact]
    public async Task PausedStay_StillTakesTheReview_ButOnlyWhoSeesItReads()
    {
        var f = new Fixture();
        var listing = await f.ListingAsync();
        var guest = await f.MemberAsync();
        var stay = f.Ended(listing, guest);
        await f.Stays.SetListingStatusAsync(listing.HostUserId, listing.Id, StayListingStatus.Paused, CancellationToken.None);

        Assert.True((await f.ReviewAsync(guest, stay)).IsSuccess);
        Assert.Equal(CommunityError.NotFound, (await f.Service.ListAsync(guest, listing.Id, 1, 20, CancellationToken.None)).Error);
        Assert.Single(await f.ListAsync(listing.HostUserId, listing));
        Assert.Equal(CommunityError.NotFound, (await f.Service.ListAsync(Guid.NewGuid(), listing.Id, 1, 20, CancellationToken.None)).Error);
    }
}
