using Arah.Application.Services.Users;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Xunit;

namespace Arah.Tests.Modules.Marketplace.Application;

/// <summary>Salvos do Mercado: guardar, não duplicar, tirar e sumir com o que foi arquivado.</summary>
public sealed class SavedStoreItemServiceTests
{
    private sealed record Setup(SavedStoreItemService Service, InMemoryStoreRepository Stores, InMemoryStoreItemRepository Items, Store Store);

    private static async Task<Setup> CreateAsync()
    {
        var ds = new InMemoryDataStore();
        var stores = new InMemoryStoreRepository(ds);
        var items = new InMemoryStoreItemRepository(ds);
        var store = new Store(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Peixaria", "Peixe fresco", StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        await stores.AddAsync(store, CancellationToken.None);
        return new Setup(new SavedStoreItemService(new SavedStoreItemMemory(), items, stores), stores, items, store);
    }

    private static async Task<StoreItem> AddItemAsync(Setup s, string title, ItemStatus status = ItemStatus.Active)
    {
        var item = new StoreItem(
            Guid.NewGuid(), s.Store.TerritoryId, s.Store.Id, ItemType.Product, title, null, null, null,
            ItemPricingType.Fixed, 25m, "BRL", "kg", null, null, status, DateTime.UtcNow, DateTime.UtcNow);
        await s.Items.AddAsync(item, CancellationToken.None);
        return item;
    }

    [Fact]
    public async Task Save_ListsWithStoreAndPrice_AndSavingAgainDoesNotDuplicate()
    {
        var s = await CreateAsync();
        var user = Guid.NewGuid();
        var robalo = await AddItemAsync(s, "Robalo");

        Assert.Equal(SaveStoreItemOutcome.Saved, await s.Service.SaveAsync(user, robalo.Id, CancellationToken.None));
        Assert.Equal(SaveStoreItemOutcome.Saved, await s.Service.SaveAsync(user, robalo.Id, CancellationToken.None));

        var saved = Assert.Single(await s.Service.ListAsync(user, 50, CancellationToken.None));
        Assert.Equal("Robalo", saved.Title);
        Assert.Equal("Peixaria", saved.StoreName);
        Assert.Equal(25m, saved.PriceAmount);
        Assert.True(saved.Available);
        // Salvos são de cada pessoa.
        Assert.Empty(await s.Service.ListAsync(Guid.NewGuid(), 50, CancellationToken.None));
    }

    [Fact]
    public async Task Remove_TakesItOut()
    {
        var s = await CreateAsync();
        var user = Guid.NewGuid();
        var robalo = await AddItemAsync(s, "Robalo");
        await s.Service.SaveAsync(user, robalo.Id, CancellationToken.None);

        await s.Service.RemoveAsync(user, robalo.Id, CancellationToken.None);

        Assert.Empty(await s.Service.ListAsync(user, 50, CancellationToken.None));
    }

    [Fact]
    public async Task UnknownOrArchived_IsNotFound_AndArchivedLaterLeavesTheList()
    {
        var s = await CreateAsync();
        var user = Guid.NewGuid();
        var archived = await AddItemAsync(s, "Antigo", ItemStatus.Archived);
        Assert.Equal(SaveStoreItemOutcome.ItemNotFound, await s.Service.SaveAsync(user, Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(SaveStoreItemOutcome.ItemNotFound, await s.Service.SaveAsync(user, archived.Id, CancellationToken.None));

        var robalo = await AddItemAsync(s, "Robalo");
        await s.Service.SaveAsync(user, robalo.Id, CancellationToken.None);
        robalo.Archive(DateTime.UtcNow);
        await s.Items.UpdateAsync(robalo, CancellationToken.None);

        Assert.Empty(await s.Service.ListAsync(user, 50, CancellationToken.None));
    }

    [Fact]
    public async Task OutOfStock_StaysInTheList_AsUnavailable()
    {
        var s = await CreateAsync();
        var user = Guid.NewGuid();
        var item = await AddItemAsync(s, "Camarão", ItemStatus.OutOfStock);
        await s.Service.SaveAsync(user, item.Id, CancellationToken.None);

        var saved = Assert.Single(await s.Service.ListAsync(user, 50, CancellationToken.None));
        Assert.False(saved.Available);
    }
}
