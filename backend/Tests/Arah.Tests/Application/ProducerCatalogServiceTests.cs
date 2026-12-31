using Arah.Application.Common;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Catálogo de produtores (AC-F17-19 e AC-F17-20): quem aparece, com que produtos e quem vê.</summary>
public sealed class ProducerCatalogServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Guid _territoryId = Guid.NewGuid();
    private readonly Guid _member = Guid.NewGuid();
    private readonly InMemorySharedStore _shared = new();
    private readonly InMemoryDataStore _data = new();
    private readonly InMemoryFeatureFlagService _flags = new();
    private readonly InMemoryStoreRepository _stores;
    private readonly InMemoryTerritoryMembershipRepository _memberships;
    private readonly ProducerCatalogService _catalog;

    public ProducerCatalogServiceTests()
    {
        _stores = new InMemoryStoreRepository(_data);
        _memberships = new InMemoryTerritoryMembershipRepository(_shared);
        _flags.SetEnabledFlags(_territoryId, new[] { FeatureFlag.MarketplaceEnabled });
        _catalog = new ProducerCatalogService(_stores, new InMemoryStoreItemRepository(_data), _memberships,
            new TerritoryFeatureFlagGuard(new FeatureFlagCacheService(_flags, CacheTestHelper.CreateDistributedCacheService())));
        _memberships.AddAsync(new TerritoryMembership(Guid.NewGuid(), _member, _territoryId, MembershipRole.Visitor,
            ResidencyVerification.None, null, null, DateTime.UtcNow), Ct).GetAwaiter().GetResult();
    }

    private Store AddStore(string name, bool produces = true, StoreStatus status = StoreStatus.Active, Guid? territoryId = null)
    {
        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), territoryId ?? _territoryId, Guid.NewGuid(), name, null, status, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now, produces);
        _data.TerritoryStores.Add(store);
        return store;
    }

    private void AddItem(Store store, string title, ItemType type = ItemType.Product, ItemStatus status = ItemStatus.Active)
    {
        var now = DateTime.UtcNow;
        _data.StoreItems.Add(new StoreItem(Guid.NewGuid(), store.TerritoryId, store.Id, type, title, null, null, null,
            ItemPricingType.Fixed, 12, "BRL", "kg", null, null, status, now, now));
    }

    private async Task<PagedResult<LocalProducer>> ListAsync(Guid userId, int page = 1, int size = 20) =>
        (await _catalog.ListAsync(_territoryId, userId, new PaginationParameters(page, size), Ct)).Value!;

    [Fact]
    public async Task OnlyActiveStoresThatProduceHere_InThisTerritory_AreListed_ByName()
    {
        AddStore("Sítio do Tião");
        AddStore("horta da Lúcia");
        AddStore("Revenda do Centro", produces: false);
        AddStore("Apiário pausado", status: StoreStatus.Paused);
        AddStore("Granja arquivada", status: StoreStatus.Archived);
        AddStore("Queijaria do outro vale", territoryId: Guid.NewGuid());

        var page = await ListAsync(_member);

        Assert.Equal(new[] { "horta da Lúcia", "Sítio do Tião" }, page.Items.Select(p => p.Store.DisplayName));
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task EachProducer_ShowsOnlyItsProductsForSale()
    {
        var horta = AddStore("Horta da Lúcia");
        var apiary = AddStore("Apiário da serra");
        AddItem(horta, "Tomate");
        AddItem(horta, "Couve");
        AddItem(horta, "Alface", status: ItemStatus.OutOfStock);
        AddItem(horta, "Visita guiada", type: ItemType.Service);
        AddStore("Sem nada à venda");

        var producers = (await ListAsync(_member)).Items;

        Assert.Equal(3, producers.Count);
        Assert.Equal(new[] { "Couve", "Tomate" }, producers.Single(p => p.Store.Id == horta.Id).Products.Select(i => i.Title));
        Assert.Empty(producers.Single(p => p.Store.Id == apiary.Id).Products);
    }

    [Fact]
    public async Task NonMembers_SeeNothing()
    {
        AddStore("Horta da Lúcia");

        var page = await ListAsync(Guid.NewGuid());

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task WithTheMarketOff_ThereIsNoCatalog()
    {
        AddStore("Horta da Lúcia");
        _flags.SetEnabledFlags(_territoryId, Array.Empty<FeatureFlag>());

        var result = await _catalog.ListAsync(_territoryId, _member, new PaginationParameters(), Ct);

        Assert.True(result.IsFailure);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Pages_FollowTheSameOrder()
    {
        foreach (var name in new[] { "C", "A", "B" }) AddStore(name);

        var second = await ListAsync(_member, page: 2, size: 2);

        Assert.Equal("C", Assert.Single(second.Items).Store.DisplayName);
        Assert.Equal(3, second.TotalCount);
        Assert.False(second.HasNextPage);
    }
}
