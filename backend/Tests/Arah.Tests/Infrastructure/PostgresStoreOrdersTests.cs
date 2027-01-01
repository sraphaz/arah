using Arah.Modules.Marketplace.Domain;
using Arah.Modules.Marketplace.Infrastructure.Postgres;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Pedidos pagos de uma loja num período (AC-F67-18) num Postgres de verdade.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresStoreOrdersTests
{
    private static MarketplaceDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<MarketplaceDbContext>().UseNpgsql(PostgresDatabase.ConnectionString).Options);

    [SkippableFact]
    public async Task PaidOrders_ComeOnlyFromTheStoreAndThePeriod()
    {
        PostgresDatabase.SkipIfMissing();
        var (store, other) = (Guid.NewGuid(), Guid.NewGuid());
        var start = new DateTime(2027, 1, 1, 3, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);
        static Checkout Order(Guid storeId, DateTime atUtc, decimal products, CheckoutStatus status = CheckoutStatus.Paid) =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), storeId, status, "BRL", products, 1m, products + 1m, atUtc, atUtc);
        await using (var context = CreateContext())
        {
            var repository = new PostgresCheckoutRepository(context);
            await repository.AddAsync(Order(store, start, 10), CancellationToken.None);
            await repository.AddAsync(Order(store, end.AddSeconds(-1), 20), CancellationToken.None);
            await repository.AddAsync(Order(store, end, 40), CancellationToken.None);
            await repository.AddAsync(Order(store, start.AddDays(2), 80, CheckoutStatus.Refunded), CancellationToken.None);
            await repository.AddAsync(Order(other, start.AddDays(2), 160), CancellationToken.None);
            await context.SaveChangesAsync();
        }

        await using var reading = CreateContext();
        var paid = await new PostgresCheckoutRepository(reading).ListPaidByStoreAsync(store, start, end, CancellationToken.None);

        Assert.Equal(new decimal?[] { 10, 20 }, paid.Select(o => o.ItemsSubtotalAmount).Order());
    }
}
