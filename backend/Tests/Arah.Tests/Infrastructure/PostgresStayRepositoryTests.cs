using System.Data.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Agenda da hospedagem (AC-F18-11 e AC-F18-12) num Postgres de verdade: bloqueio e reserva nunca ficam com as
/// mesmas noites.
/// </summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresStayRepositoryTests
{
    private static readonly DateOnly From = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    /// <summary>
    /// O banco grava, mas a confirmação se perde uma vez, e a estratégia de repetição tenta de novo.
    /// <paramref name="meanwhile"/> roda entre as duas tentativas.
    /// </summary>
    private sealed class CommitReplyLostOnce(Func<Task>? meanwhile = null) : DbTransactionInterceptor
    {
        private bool _lost;

        public override async Task TransactionCommittedAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            if (_lost) return;
            _lost = true;
            if (meanwhile is not null) await meanwhile();
            throw new TimeoutException("resposta perdida");
        }
    }

    /// <summary>Uma hospedagem no ar e uma pessoa que pode se hospedar.</summary>
    private static async Task<(StayListing Listing, Guid GuestId)> ArrangeAsync()
    {
        PostgresDatabase.SkipIfMissing();
        var now = DateTime.UtcNow;
        await using var context = PostgresDatabase.CreateSharedContext();

        Guid Person()
        {
            var id = Guid.NewGuid();
            context.Users.Add(new UserRecord
            {
                Id = id,
                DisplayName = "Pessoa Teste",
                AuthProvider = "teste",
                ExternalId = id.ToString(),
                IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
                CreatedAtUtc = now
            });
            return id;
        }

        var (host, guest) = (Person(), Person());
        await context.SaveChangesAsync();
        var listing = new StayListing(Guid.NewGuid(), Guid.NewGuid(), host, "Casa caiçara", "", StayKind.WholeHome, 4, 18_000, 1, "",
            StayListingStatus.Active, now, now, instantBook: true);
        await new PostgresStayRepository(context).AddListingAsync(listing, CancellationToken.None);
        await context.SaveChangesAsync();
        return (listing, guest);
    }

    private static async Task<StayChangeOutcome> BlockAsync(StayListing listing, DateOnly from, DateOnly to, params IInterceptor[] interceptors)
    {
        await using var context = PostgresDatabase.CreateSharedContext(interceptors);
        return await new PostgresStayRepository(context)
            .TryBlockAsync(new StayBlock(Guid.NewGuid(), listing.Id, from, to, DateTime.UtcNow), CancellationToken.None);
    }

    private static async Task<StayChangeOutcome> BookAsync(
        StayListing listing,
        Guid guestId,
        DateOnly checkIn,
        DateOnly checkOut,
        params IInterceptor[] interceptors)
    {
        var now = DateTime.UtcNow;
        var request = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guestId, checkIn, checkOut, 1, "",
            listing.NightlyPriceCents, StayRequestStatus.Accepted, now, now);
        await using var context = PostgresDatabase.CreateSharedContext(interceptors);
        return (await new PostgresStayRepository(context).TryCreateRequestAsync(request, _ => null, CancellationToken.None)).Outcome;
    }

    private static async Task<IReadOnlyList<StayBlock>> BlocksAsync(StayListing listing, DateOnly? fromDate = null)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return await new PostgresStayRepository(context).ListBlocksAsync(listing.Id, fromDate, CancellationToken.None);
    }

    [SkippableFact]
    public async Task OverlappingPeriods_BecomeOne_ThatCanBeFreed()
    {
        var (listing, guest) = await ArrangeAsync();
        await BlockAsync(listing, From, From.AddDays(3));
        await BlockAsync(listing, From.AddDays(8), From.AddDays(10));
        // Encostado no último, mas sem cruzar: continua à parte.
        await BlockAsync(listing, From.AddDays(10), From.AddDays(12));

        Assert.Equal(StayChangeOutcome.Done, await BlockAsync(listing, From.AddDays(2), From.AddDays(9)));

        var blocks = await BlocksAsync(listing);
        Assert.Equal(
            new[] { (From, From.AddDays(10)), (From.AddDays(10), From.AddDays(12)) },
            blocks.Select(b => (b.From, b.To)));
        Assert.Equal(blocks[1].Id, Assert.Single(await BlocksAsync(listing, From.AddDays(10))).Id);
        Assert.Equal(StayChangeOutcome.DatesTaken, await BookAsync(listing, guest, From.AddDays(4), From.AddDays(6)));

        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(context);
        Assert.Equal(StayChangeOutcome.NotAllowed, await repository.TryUnblockAsync(Guid.NewGuid(), blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.Done, await repository.TryUnblockAsync(listing.Id, blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.NotAllowed, await repository.TryUnblockAsync(listing.Id, blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From.AddDays(4), From.AddDays(6)));
    }

    [SkippableFact]
    public async Task LostCommitReply_KeepsWhatWasDone_InsteadOfDoingItAgain()
    {
        var (listing, guest) = await ArrangeAsync();

        // Liberado noutro aparelho antes da nova tentativa: continua liberado.
        var freedMeanwhile = new CommitReplyLostOnce(async () =>
        {
            await using var context = PostgresDatabase.CreateSharedContext();
            var repository = new PostgresStayRepository(context);
            var block = Assert.Single(await repository.ListBlocksAsync(listing.Id, null, CancellationToken.None));
            Assert.Equal(StayChangeOutcome.Done, await repository.TryUnblockAsync(listing.Id, block.Id, CancellationToken.None));
        });
        Assert.Equal(StayChangeOutcome.Done, await BlockAsync(listing, From, From.AddDays(3), freedMeanwhile));
        Assert.Empty(await BlocksAsync(listing));

        // A reserva automática gravada não vira "datas ocupadas" por causa dela mesma.
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From, From.AddDays(3), new CommitReplyLostOnce()));
    }

    [SkippableFact] // AC-F18-15
    public async Task Location_IsSavedApartFromTheListing_AndTheAreaLooksAtTheRegion()
    {
        var (listing, _) = await ArrangeAsync();
        var location = new StayLocation(-23.7600, -45.6300, 800, -23.7640, -45.6300);
        await using (var context = PostgresDatabase.CreateSharedContext())
        {
            var repository = new PostgresStayRepository(context);
            var seen = (await repository.GetListingAsync(listing.Id, CancellationToken.None))!.UpdatedAtUtc;
            Assert.True(await repository.TrySetLocationAsync(listing.Id, location, seen, DateTime.UtcNow, CancellationToken.None));
            // Quem leu antes não passa por cima: a primeira região sorteada fica.
            Assert.False(await repository.TrySetLocationAsync(
                listing.Id, location with { RegionLatitude = -23.7580 }, seen, DateTime.UtcNow, CancellationToken.None));
            // Gravar o resto não apaga o ponto.
            await repository.UpdateListingAsync(listing.Id, l => l.SetStatus(StayListingStatus.Active, DateTime.UtcNow), CancellationToken.None);
        }

        await using var fresh = PostgresDatabase.CreateSharedContext();
        var saved = new PostgresStayRepository(fresh);
        Task<IReadOnlyList<StayListing>> InAreaAsync(double south, double north) => saved.ListActiveAsync(
            listing.TerritoryId, Array.Empty<Guid>(), 0, 10, CancellationToken.None, new StaySearch(new StayArea(south, -45.64, north, -45.62)));

        Assert.Equal(location, (await saved.GetListingAsync(listing.Id, CancellationToken.None))!.Location);
        Assert.Single(await InAreaAsync(-23.7650, -23.7630));
        Assert.Empty(await InAreaAsync(-23.7610, -23.7590));
        await saved.ClearLocationAsync(listing.Id, DateTime.UtcNow, CancellationToken.None);
        Assert.Null((await saved.GetListingAsync(listing.Id, CancellationToken.None))!.Location);
        Assert.Empty(await InAreaAsync(-24, -23));
    }

    [SkippableFact] // AC-F18-17
    public async Task SearchByDates_LeavesOutStaysTakenOrBlocked_InAnyOfTheNights()
    {
        var (listing, guest) = await ArrangeAsync();
        await BlockAsync(listing, From.AddDays(10), From.AddDays(12));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From, From.AddDays(3)));

        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(context);
        async Task<int> FoundAsync(int from, int to, int? guests = null) => (await repository.ListActiveAsync(
            listing.TerritoryId, Array.Empty<Guid>(), 0, 10, CancellationToken.None,
            new StaySearch(null, From.AddDays(from), From.AddDays(to), guests))).Count;

        Assert.Equal(0, await FoundAsync(2, 5));
        Assert.Equal(0, await FoundAsync(11, 14));
        Assert.Equal(1, await FoundAsync(3, 10)); // sai um, entra outro no mesmo dia
        Assert.Equal(1, await FoundAsync(3, 10, listing.MaxGuests));
        Assert.Equal(0, await FoundAsync(3, 10, listing.MaxGuests + 1));
    }

    [SkippableFact] // AC-F18-19
    public async Task SearchByAmenities_FindsStaysWithAllOfThem_AsSaved()
    {
        var (listing, _) = await ArrangeAsync();
        await using (var context = PostgresDatabase.CreateSharedContext())
        {
            listing = (await new PostgresStayRepository(context).UpdateListingAsync(
                listing.Id,
                l => l.Update(l.Title, l.Description, l.Kind, l.MaxGuests, l.NightlyPriceCents, l.MinNights, l.HouseRules, l.Status,
                    DateTime.UtcNow, amenities: StayAmenities.Wifi | StayAmenities.StepFreeAccess),
                CancellationToken.None))!;
        }

        await using var fresh = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(fresh);
        async Task<int> FoundAsync(StayAmenities wanted) => (await repository.ListActiveAsync(
            listing.TerritoryId, Array.Empty<Guid>(), 0, 10, CancellationToken.None, new StaySearch(Amenities: wanted))).Count;

        Assert.Equal(listing.Amenities, (await repository.GetListingAsync(listing.Id, CancellationToken.None))!.Amenities);
        Assert.Equal(1, await FoundAsync(StayAmenities.None));
        Assert.Equal(1, await FoundAsync(StayAmenities.Wifi | StayAmenities.StepFreeAccess));
        Assert.Equal(0, await FoundAsync(StayAmenities.Wifi | StayAmenities.Kitchen));
    }

    [SkippableFact] // AC-F18-25 e AC-F18-27
    public async Task LongStayPricesAndInstantRules_AreSavedAndRemoved()
    {
        var (listing, _) = await ArrangeAsync();
        async Task<(StayLongStayPrices, StayInstantRules)> SaveAsync(StayLongStayPrices prices, StayInstantRules rules)
        {
            await EditRulesAsync(listing, _ => rules, prices);

            await using var fresh = PostgresDatabase.CreateSharedContext();
            var saved = (await new PostgresStayRepository(fresh).GetListingAsync(listing.Id, CancellationToken.None))!;
            return (saved.LongStayPrices, saved.InstantRules);
        }

        foreach (var wanted in new[]
                 {
                     (new StayLongStayPrices(15_000, 11_000), new StayInstantRules(5, 3, true)),
                     (new StayLongStayPrices(null, 11_000), new StayInstantRules(null, 3, false))
                 })
        {
            Assert.Equal(wanted, await SaveAsync(wanted.Item1, wanted.Item2));
        }
    }

    private static async Task EditRulesAsync(
        StayListing listing, Func<StayInstantRules, StayInstantRules> change, StayLongStayPrices? prices = null)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        Assert.NotNull(await new PostgresStayRepository(context).UpdateListingAsync(
            listing.Id,
            l => l.Update(l.Title, l.Description, l.Kind, l.MaxGuests, l.NightlyPriceCents, l.MinNights, l.HouseRules, l.Status,
                DateTime.UtcNow, instantBook: true, longStayPrices: prices, instantRules: change(l.InstantRules)),
            CancellationToken.None));
    }

    [SkippableFact] // AC-F18-27
    public async Task InstantRules_ThatChangeWhileAskingOrEditing_AreTheOnesThatCount()
    {
        var (listing, guest) = await ArrangeAsync();

        // Outra edição começa com a primeira ainda aberta: espera, e não desfaz a regra que ela gravou.
        var second = Task.CompletedTask;
        await EditRulesAsync(listing, rules =>
        {
            second = Task.Run(() => EditRulesAsync(listing, current => current.With(null, 3, null)));
            Thread.Sleep(300);
            return rules.With(5, null, null);
        });
        await second;

        // "listing" foi lida antes das regras; quem decide é a que está gravada.
        var (now, told) = (DateTime.UtcNow, new List<StayRequestStatus>());
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(context);
        Assert.Equal(new StayInstantRules(5, 3, false), (await repository.GetListingAsync(listing.Id, CancellationToken.None))!.InstantRules);
        async Task<StayRequestStatus> AskAsync(int inDays, int nights)
        {
            var request = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guest, From.AddDays(inDays),
                From.AddDays(inDays + nights), 1, "", listing.NightlyPriceCents, StayRequestStatus.Pending, now, now);
            var change = await repository.TryCreateRequestAsync(
                request, created => { told.Add(created.Status); return null; }, CancellationToken.None,
                current => current.InstantRules.Allow(nights, 10, false));
            Assert.Equal(StayChangeOutcome.Done, change.Outcome);
            return (await repository.GetRequestAsync(request.Id, CancellationToken.None))!.Status;
        }

        Assert.Equal(StayRequestStatus.Accepted, await AskAsync(inDays: 0, nights: 5));
        Assert.Equal(StayRequestStatus.Pending, await AskAsync(inDays: 10, nights: 6));
        Assert.Equal(new[] { StayRequestStatus.Accepted, StayRequestStatus.Pending }, told);
    }

    [SkippableFact] // AC-F18-21
    public async Task Favorites_MarkedAtOnce_StayOnce_AndLeaveWithThePerson()
    {
        var (listing, guest) = await ArrangeAsync();
        async Task MarkAsync()
        {
            await using var own = PostgresDatabase.CreateSharedContext();
            await new PostgresStayFavoriteRepository(own).AddAsync(guest, new StayFavorite(listing.Id, DateTime.UtcNow), CancellationToken.None);
        }

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => MarkAsync()));

        await using var context = PostgresDatabase.CreateSharedContext();
        var favorites = new PostgresStayFavoriteRepository(context);
        async Task<int> ListedAsync(params Guid[] excludedHosts) =>
            (await favorites.ListActiveAsync(guest, listing.TerritoryId, excludedHosts, 0, 10, CancellationToken.None)).Count;
        Assert.Equal(listing.Id, Assert.Single(await favorites.ListAllAsync(guest, 0, 10, CancellationToken.None)).ListingId);
        Assert.Equal(listing.Id, Assert.Single(await favorites.MarkedAsync(guest, new[] { listing.Id, Guid.NewGuid() }, CancellationToken.None)));
        Assert.Equal(1, await ListedAsync());
        Assert.Equal(0, await ListedAsync(listing.HostUserId));

        await favorites.ClearAsync(guest, CancellationToken.None);
        Assert.Equal(0, await ListedAsync());
    }

    [SkippableFact] // AC-F18-23
    public async Task Reviews_SentAtOnce_StayOne_AndLeaveWithThePerson()
    {
        var (listing, guest) = await ArrangeAsync();
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From, From.AddDays(2)));
        await using var context = PostgresDatabase.CreateSharedContext();
        var stay = Assert.Single(await new PostgresStayRepository(context)
            .ListRequestsAsync(listing.TerritoryId, guest, asHost: false, 0, 10, CancellationToken.None));
        async Task<bool> ReviewAsync(int rating)
        {
            await using var own = PostgresDatabase.CreateSharedContext();
            return await new PostgresStayReviewRepository(own).TryAddAsync(
                new StayReview(Guid.NewGuid(), stay.Id, listing.Id, guest, rating, null, DateTime.UtcNow), CancellationToken.None);
        }

        Assert.Single(await Task.WhenAll(Enumerable.Range(1, 5).Select(ReviewAsync)), added => added);

        var reviews = new PostgresStayReviewRepository(context);
        var saved = Assert.Single(await reviews.ListAsync(listing.Id, Array.Empty<Guid>(), 0, 10, CancellationToken.None));
        async Task<IReadOnlyDictionary<Guid, StayRating>> RatingsAsync(params Guid[] excludedAuthors) =>
            await reviews.RatingsAsync(new[] { listing.Id, Guid.NewGuid() }, excludedAuthors, CancellationToken.None);
        Assert.Equal(new StayRating(saved.Rating, 1), Assert.Single(await RatingsAsync()).Value);
        Assert.Empty(await RatingsAsync(guest));
        Assert.Empty(await reviews.ListAsync(listing.Id, new[] { guest }, 0, 10, CancellationToken.None));
        Assert.Equal(stay.Id, Assert.Single(await reviews.ReviewedAsync(new[] { stay.Id, Guid.NewGuid() }, CancellationToken.None)));
        Assert.Equal(saved.Id, Assert.Single(await reviews.ListByAuthorAsync(guest, 0, 10, CancellationToken.None)).Id);

        await reviews.ClearAsync(guest, CancellationToken.None);
        Assert.Empty(await reviews.ListByAuthorAsync(guest, 0, 10, CancellationToken.None));

        // Com a conta excluída, um envio que ainda estava a caminho não grava nada.
        await context.Users.Where(u => u.Id == guest)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.ExternalId, $"{User.DeletedExternalIdPrefix}{guest}"));
        Assert.False(await ReviewAsync(5));
    }

    [SkippableFact]
    public async Task ClearingTheCalendar_RemovesEveryPeriod_OfThatStayOnly()
    {
        var (listing, _) = await ArrangeAsync();
        var (other, _) = await ArrangeAsync();
        await BlockAsync(listing, From, From.AddDays(2));
        await BlockAsync(listing, From.AddDays(5), From.AddDays(7));
        await BlockAsync(other, From, From.AddDays(2));

        await using var context = PostgresDatabase.CreateSharedContext();
        await new PostgresStayRepository(context).ClearBlocksAsync(listing.Id, CancellationToken.None);

        Assert.Empty(await BlocksAsync(listing));
        Assert.Single(await BlocksAsync(other));
    }

    [SkippableFact]
    public async Task AcceptedStay_RefusesTheBlock_AndChangesNothing()
    {
        var (listing, guest) = await ArrangeAsync();
        await BlockAsync(listing, From, From.AddDays(2));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From.AddDays(2), From.AddDays(4)));

        Assert.Equal(StayChangeOutcome.DatesTaken, await BlockAsync(listing, From.AddDays(1), From.AddDays(3)));

        var block = Assert.Single(await BlocksAsync(listing));
        Assert.Equal((From, From.AddDays(2)), (block.From, block.To));
    }

    [SkippableFact]
    public async Task WaitingRequest_IsAcceptedOnlyAfterTheDatesAreFreed_AndThenChecksIn()
    {
        var (listing, guest) = await ArrangeAsync();
        var now = DateTime.UtcNow;
        var request = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guest, From, From.AddDays(2), 1, "",
            listing.NightlyPriceCents, StayRequestStatus.Pending, now, now);
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(context);
        async Task<StayChangeOutcome> AcceptAsync() => (await repository.TryMoveRequestAsync(
            request.Id, StayRequestStatus.Pending, StayRequestStatus.Accepted, now, _ => null, CancellationToken.None)).Outcome;
        Assert.Equal(StayChangeOutcome.Done, (await repository.TryCreateRequestAsync(request, _ => null, CancellationToken.None)).Outcome);
        await BlockAsync(listing, From.AddDays(1), From.AddDays(3));

        Assert.Equal(StayChangeOutcome.DatesTaken, await AcceptAsync());
        await repository.ClearBlocksAsync(listing.Id, CancellationToken.None);
        Assert.Equal(StayChangeOutcome.Done, await AcceptAsync());
        Assert.Equal(StayChangeOutcome.Done, (await repository.TryCheckInAsync(request.Id, now, _ => null, CancellationToken.None)).Outcome);
    }

    [SkippableFact] // AC-F67-18
    public async Task HostNumbers_ComeFromAcceptedStaysInThePeriod_AndPendingOnesFromTodayOn()
    {
        var (listing, guest) = await ArrangeAsync();
        var (otherListing, otherGuest) = await ArrangeAsync();
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From, From.AddDays(3)));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From.AddDays(20), From.AddDays(22)));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(otherListing, otherGuest, From, From.AddDays(3)));
        var now = DateTime.UtcNow;
        var pending = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guest, From.AddDays(5), From.AddDays(6), 1, "",
            listing.NightlyPriceCents, StayRequestStatus.Pending, now, now);
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresStayRepository(context);
        Assert.Equal(StayChangeOutcome.Done, (await repository.TryCreateRequestAsync(pending, _ => null, CancellationToken.None)).Outcome);

        async Task<IEnumerable<DateOnly>> AcceptedAsync(DateOnly from, DateOnly to) =>
            (await repository.ListHostAcceptedAsync(listing.TerritoryId, listing.HostUserId, from, to, CancellationToken.None)).Select(r => r.CheckIn);
        Task<int> PendingAsync(DateOnly from) =>
            repository.CountHostPendingAsync(listing.TerritoryId, listing.HostUserId, from, CancellationToken.None);

        Assert.Equal(new[] { From }, await AcceptedAsync(From.AddDays(2), From.AddDays(20)));
        Assert.Empty(await AcceptedAsync(From.AddDays(3), From.AddDays(20))); // saiu no dia 3: não dormiu ali
        Assert.Equal(1, await PendingAsync(From.AddDays(5)));
        Assert.Equal(0, await PendingAsync(From.AddDays(6)));
    }

    [SkippableFact]
    public async Task BlockAndBookingAtOnce_OnlyOneTakesTheNights()
    {
        var (listing, guest) = await ArrangeAsync();
        for (var round = 0; round < 10; round++)
        {
            var from = From.AddDays(round * 5);

            var outcomes = await Task.WhenAll(
                BlockAsync(listing, from, from.AddDays(3)),
                BookAsync(listing, guest, from.AddDays(1), from.AddDays(4)));

            Assert.Equal(new[] { StayChangeOutcome.Done, StayChangeOutcome.DatesTaken }, outcomes.OrderBy(o => o));
        }
    }
}
