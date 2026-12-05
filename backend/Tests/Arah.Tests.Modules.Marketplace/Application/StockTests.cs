using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared.TestHelpers;
using Xunit;

namespace Arah.Tests.Modules.Marketplace.Application;

/// <summary>Estoque opcional: o carrinho e o pedido respeitam as unidades, contando os pedidos ainda não pagos.</summary>
public sealed class StockTests
{
    private static readonly Guid TerritoryB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static CartService CreateService(InMemoryDataStore ds, int holdMinutes = 30)
    {
        var featureFlags = new InMemoryFeatureFlagService();
        featureFlags.SetEnabledFlags(TerritoryB, new List<FeatureFlag> { FeatureFlag.MarketplaceEnabled });
        var guard = new TerritoryFeatureFlagGuard(new FeatureFlagCacheService(featureFlags, CacheTestHelper.CreateDistributedCacheService()));
        return new CartService(new InMemoryCartRepository(ds), new InMemoryCartItemRepository(ds), new InMemoryStoreItemRepository(ds),
            new InMemoryStoreRepository(ds), new InMemoryCheckoutRepository(ds), new InMemoryCheckoutItemRepository(ds),
            new InMemoryInquiryRepository(ds), new InMemoryPlatformFeeConfigRepository(ds), guard, new InMemoryUnitOfWork(),
            options: new MarketplaceOptions { CheckoutHoldMinutes = holdMinutes }.Validate());
    }

    private static StoreItem Seed(InMemoryDataStore ds, int? stock)
    {
        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), TerritoryB, Guid.NewGuid(), "Ateliê da Maré", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        ds.TerritoryStores.Add(store);
        var item = new StoreItem(Guid.NewGuid(), TerritoryB, store.Id, ItemType.Product, "Cesto de palha", null, null, null,
            ItemPricingType.Fixed, 80m, "BRL", null, null, null, ItemStatus.Active, now, now, stock);
        ds.StoreItems.Add(item);
        return item;
    }

    [Fact]
    public async Task Cart_AndCheckout_RespectTheStock_CountingUnpaidOrders()
    {
        var ds = new InMemoryDataStore();
        var service = CreateService(ds);
        var item = Seed(ds, stock: 2);
        var ana = Guid.NewGuid();
        var bia = Guid.NewGuid();

        var tooMany = await service.AddItemAsync(TerritoryB, ana, item.Id, 3, null, CancellationToken.None);
        Assert.True(tooMany.IsFailure);
        Assert.Contains("Only 2", tooMany.Error);

        Assert.True((await service.AddItemAsync(TerritoryB, ana, item.Id, 2, null, CancellationToken.None)).IsSuccess);
        Assert.True((await service.AddItemAsync(TerritoryB, bia, item.Id, 1, null, CancellationToken.None)).IsSuccess);

        var anaCheckout = await service.CheckoutAsync(TerritoryB, ana, null, CancellationToken.None);
        Assert.True(anaCheckout.IsSuccess, anaCheckout.Error);
        Assert.Single(anaCheckout.Value!.Checkouts);

        // As 2 unidades estão seguradas pelo pedido da Ana (ainda não pago): a Bia não consegue fechar.
        var biaCheckout = await service.CheckoutAsync(TerritoryB, bia, null, CancellationToken.None);
        Assert.True(biaCheckout.IsFailure);
        Assert.Contains("out of stock", biaCheckout.Error);
        Assert.Single(ds.Checkouts);
    }

    [Fact]
    public async Task UnpaidOrders_StopHoldingStock_AfterTheConfiguredTime()
    {
        var ds = new InMemoryDataStore();
        var service = CreateService(ds, holdMinutes: 30);
        var item = Seed(ds, stock: 1);
        var old = new Checkout(Guid.NewGuid(), TerritoryB, Guid.NewGuid(), item.StoreId, CheckoutStatus.AwaitingPayment, "BRL",
            80m, 8m, 88m, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-2));
        ds.Checkouts.Add(old);
        ds.CheckoutItems.Add(new CheckoutItem(Guid.NewGuid(), old.Id, item.Id, ItemType.Product, item.Title, 1, 80m, 80m, 8m, 88m, old.CreatedAtUtc));

        Assert.True((await service.AddItemAsync(TerritoryB, Guid.NewGuid(), item.Id, 1, null, CancellationToken.None)).IsSuccess);
    }

    [Fact]
    public void Stock_GoesOutAndBackIn_WithTheItemStatus()
    {
        var now = DateTime.UtcNow;
        var item = new StoreItem(Guid.NewGuid(), TerritoryB, Guid.NewGuid(), ItemType.Product, "Mel", null, null, null,
            ItemPricingType.Fixed, 30m, "BRL", null, null, null, ItemStatus.Active, now, now, 2);

        item.TakeStock(2, now);
        Assert.Equal(0, item.StockQuantity);
        Assert.Equal(ItemStatus.OutOfStock, item.Status);

        item.ReturnStock(1, now);
        Assert.Equal(1, item.StockQuantity);
        Assert.Equal(ItemStatus.Active, item.Status);

        item.SetStock(null, now);
        item.TakeStock(5, now);
        Assert.Null(item.StockQuantity);
        Assert.Equal(ItemStatus.Active, item.Status);
        Assert.Throws<ArgumentException>(() => item.SetStock(-1, now));
    }
}
