using Arah.Modules.Marketplace.Domain;
using Arah.Modules.Marketplace.Infrastructure.Postgres;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>"Produzo aqui" (AC-F17-19) num Postgres de verdade: a marca é gravada e pode ser tirada.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresStoreProducerTests
{
    private static MarketplaceDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<MarketplaceDbContext>().UseNpgsql(PostgresDatabase.ConnectionString).Options);

    [SkippableFact]
    public async Task TheMark_IsSaved_AndCanBeRemoved()
    {
        PostgresDatabase.SkipIfMissing();
        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Horta da Lúcia", null, StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        await using (var context = CreateContext())
        {
            await new PostgresStoreRepository(context).AddAsync(store, CancellationToken.None);
            await context.SaveChangesAsync();
        }

        Assert.False(await SavedMarkAsync());
        await SaveMarkAsync(true);
        Assert.True(await SavedMarkAsync());
        await SaveMarkAsync(false);
        Assert.False(await SavedMarkAsync());

        async Task SaveMarkAsync(bool produces)
        {
            await using var context = CreateContext();
            store.SetProducesLocally(produces, DateTime.UtcNow);
            await new PostgresStoreRepository(context).UpdateAsync(store, CancellationToken.None);
            await context.SaveChangesAsync();
        }

        async Task<bool> SavedMarkAsync()
        {
            await using var context = CreateContext();
            var saved = Assert.Single(await new PostgresStoreRepository(context).ListByTerritoryAsync(store.TerritoryId, CancellationToken.None));
            return saved.ProducesLocally;
        }
    }

    [SkippableFact]
    public async Task ProductsForSale_ComeOnlyFromTheAskedStores()
    {
        PostgresDatabase.SkipIfMissing();
        var (asked, other, now) = (Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        StoreItem Item(Guid storeId, string title, ItemType type = ItemType.Product, ItemStatus status = ItemStatus.Active) =>
            new(Guid.NewGuid(), Guid.NewGuid(), storeId, type, title, null, null, null, ItemPricingType.Fixed, 12, "BRL", "kg",
                null, null, status, now, now);
        await using (var context = CreateContext())
        {
            var repository = new PostgresStoreItemRepository(context);
            foreach (var item in new[]
                     {
                         Item(asked, "Tomate"), Item(other, "Mel"), Item(asked, "Visita", ItemType.Service),
                         Item(asked, "Alface", status: ItemStatus.OutOfStock)
                     })
            {
                await repository.AddAsync(item, CancellationToken.None);
            }

            await context.SaveChangesAsync();
        }

        await using var reading = CreateContext();
        var products = await new PostgresStoreItemRepository(reading).ListActiveProductsByStoresAsync(new[] { asked }, CancellationToken.None);

        Assert.Equal("Tomate", Assert.Single(products).Title);
    }
}
