using Arah.Application.Services.Insights;
using Arah.Domain.Stays;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>MP-20 (FASE67): os números do mês de quem vende ou hospeda, e só os da própria pessoa.</summary>
public sealed class OwnerNumbersServiceTests
{
    private static readonly Guid Territory = Guid.NewGuid();
    private static readonly Guid Owner = Guid.NewGuid();

    /// <summary>15 de janeiro, meio-dia em Brasília.</summary>
    private static readonly DateTime Now = new(2027, 1, 15, 15, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture
    {
        private readonly InMemoryDataStore _data = new();
        private readonly InMemorySharedStore _shared = new();

        public async Task<OwnerNumbers> NumbersAsync(Guid? userId = null, DateTime? nowUtc = null)
        {
            var service = new OwnerNumbersService(
                new InMemoryStoreRepository(_data), new InMemoryCheckoutRepository(_data), new InMemoryStayRepository(_shared));
            return await service.GetAsync(userId ?? Owner, Territory, nowUtc ?? Now, CancellationToken.None);
        }

        public Guid AddStore(Guid? owner = null)
        {
            var store = new Store(Guid.NewGuid(), Territory, owner ?? Owner, "Horta da Lúcia", null, StoreStatus.Active, true,
                StoreContactVisibility.Public, null, null, null, null, null, null, Now, Now);
            _data.TerritoryStores.Add(store);
            return store.Id;
        }

        public void AddOrder(Guid storeId, DateTime atUtc, decimal products, CheckoutStatus status = CheckoutStatus.Paid, string currency = "BRL") =>
            _data.Checkouts.Add(new Checkout(
                Guid.NewGuid(), Territory, Guid.NewGuid(), storeId, status, currency, products, 1m, products + 1m, atUtc, atUtc));

        public Guid AddListing(Guid? host = null)
        {
            var listing = new StayListing(Guid.NewGuid(), Territory, host ?? Owner, "Casa caiçara", "", StayKind.WholeHome, 4, 10_000, 1, "",
                StayListingStatus.Active, Now, Now);
            _shared.StayListings.Add(listing);
            return listing.Id;
        }

        public void AddStay(Guid listingId, DateOnly checkIn, int nights, StayRequestStatus status = StayRequestStatus.Accepted, Guid? host = null) =>
            _shared.StayRequests.Add(new StayRequest(
                Guid.NewGuid(), listingId, Territory, host ?? Owner, Guid.NewGuid(), checkIn, checkIn.AddDays(nights), 2, "", 10_000,
                status, Now, Now, cleaningFeeCents: 5_000));
    }

    [Fact]
    public async Task WhoNeitherSellsNorHosts_GetsNothingToShow()
    {
        var f = new Fixture();
        f.AddOrder(f.AddStore(Guid.NewGuid()), Now, 50);
        var other = Guid.NewGuid();
        f.AddStay(f.AddListing(other), new DateOnly(2027, 1, 10), 2, host: other);

        var numbers = await f.NumbersAsync();

        Assert.Null(numbers.Store);
        Assert.Null(numbers.Stays);
    }

    [Fact]
    public async Task Store_CountsPaidOrders_OfThisMonthAndOfTheWholeLastOne()
    {
        var f = new Fixture();
        var store = f.AddStore();
        f.AddOrder(store, Now.AddDays(-1), 30);
        f.AddOrder(store, Now.AddDays(-2), 12.5m);
        f.AddOrder(store, Now.AddDays(-20), 100);
        f.AddOrder(store, Now.AddDays(-60), 999);
        f.AddOrder(store, Now, 70, CheckoutStatus.AwaitingPayment);
        f.AddOrder(store, Now, 80, CheckoutStatus.Refunded);

        var numbers = await f.NumbersAsync();

        Assert.Equal(new DateOnly(2027, 1, 1), numbers.Month);
        Assert.Equal(new StoreMonth(2, 42.5m, "BRL"), numbers.Store!.Current);
        Assert.Equal(new StoreMonth(1, 100m, "BRL"), numbers.Store.Previous);
    }

    [Fact]
    public async Task TheMonth_TurnsAtMidnightInBrazil()
    {
        var f = new Fixture();
        var store = f.AddStore();
        // 31/12 às 23h em Brasília, já 1º/1 em UTC.
        var lastNight = new DateTime(2027, 1, 1, 2, 0, 0, DateTimeKind.Utc);
        f.AddOrder(store, lastNight, 20);

        Assert.Equal(1, (await f.NumbersAsync()).Store!.Previous.Sales);
        Assert.Equal(new DateOnly(2026, 12, 1), (await f.NumbersAsync(nowUtc: lastNight)).Month);
    }

    [Fact]
    public async Task Store_WithMoreThanOneCurrency_DoesNotAddThemUp()
    {
        var f = new Fixture();
        var store = f.AddStore();
        f.AddOrder(store, Now, 20);
        f.AddOrder(store, Now, 20, currency: "USD");

        Assert.Equal(new StoreMonth(2, null, null), (await f.NumbersAsync()).Store!.Current);
    }

    [Fact]
    public async Task Stays_AcrossTwoMonths_SplitTheNights_AndCountWhereTheyStart()
    {
        var f = new Fixture();
        var listing = f.AddListing();
        f.AddStay(listing, new DateOnly(2026, 12, 30), 5); // 2 noites em dezembro, 3 em janeiro
        f.AddStay(listing, new DateOnly(2027, 1, 20), 2);
        f.AddStay(listing, new DateOnly(2027, 1, 25), 3, StayRequestStatus.Cancelled);
        f.AddStay(listing, new DateOnly(2027, 2, 1), 4);
        f.AddStay(listing, new DateOnly(2027, 2, 10), 2, StayRequestStatus.Pending);
        f.AddStay(listing, new DateOnly(2027, 1, 14), 2, StayRequestStatus.Pending); // a chegada já passou

        var stays = (await f.NumbersAsync()).Stays!;

        Assert.Equal(new StayMonth(1, 5, 25_000), stays.Months.Current);
        Assert.Equal(new StayMonth(1, 2, 55_000), stays.Months.Previous);
        Assert.Equal(1, stays.WaitingReply);
    }
}
