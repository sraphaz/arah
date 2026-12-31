using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Uma loja que produz no território e os produtos que ela tem à venda.</summary>
public sealed record LocalProducer(Store Store, IReadOnlyList<StoreItem> Products);

/// <summary>Um produto do catálogo e a loja que o produz.</summary>
public sealed record LocalProduct(StoreItem Item, Store Store);

/// <summary>
/// Catálogo de produtores do território (FASE17): as lojas ativas que marcaram "produzo aqui". Loja sem produto à
/// venda também aparece. Só membros do território veem, como nas compras coletivas, e só com o mercado ligado.
/// </summary>
public sealed class ProducerCatalogService
{
    private readonly IStoreRepository _stores;
    private readonly IStoreItemRepository _items;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly TerritoryFeatureFlagGuard _featureGuard;

    public ProducerCatalogService(
        IStoreRepository stores,
        IStoreItemRepository items,
        ITerritoryMembershipRepository memberships,
        TerritoryFeatureFlagGuard featureGuard)
    {
        _stores = stores;
        _items = items;
        _memberships = memberships;
        _featureGuard = featureGuard;
    }

    public async Task<Result<PagedResult<LocalProducer>>> ListAsync(
        Guid territoryId,
        Guid userId,
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var gate = _featureGuard.EnsureMarketplaceEnabled(territoryId);
        if (gate.IsFailure) return Result<PagedResult<LocalProducer>>.Failure(gate.Error!);

        if (await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is null)
            return Page(Array.Empty<LocalProducer>(), pagination, 0);

        var producers = (await _stores.ListByTerritoryAsync(territoryId, cancellationToken))
            .Where(IsProducer)
            .OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Id)
            .ToList();
        var page = producers.Skip(pagination.Skip).Take(pagination.Take).ToList();
        if (page.Count == 0) return Page(Array.Empty<LocalProducer>(), pagination, producers.Count);

        var products = (await _items.ListActiveProductsByStoresAsync(page.Select(s => s.Id).ToList(), cancellationToken))
            .ToLookup(i => i.StoreId);

        return Page(
            page.Select(s => new LocalProducer(
                s, products[s.Id].OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase).ToList())).ToList(),
            pagination,
            producers.Count);
    }

    /// <summary>
    /// Dos produtos pedidos, os que estão no catálogo agora: à venda, numa loja ativa que produz aqui e com o
    /// mercado ligado. Os outros ficam de fora.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, LocalProduct>> FindProductsAsync(
        IReadOnlyCollection<Guid> itemIds,
        CancellationToken cancellationToken)
    {
        if (itemIds.Count == 0) return new Dictionary<Guid, LocalProduct>();

        var items = (await _items.ListByIdsAsync(itemIds, cancellationToken))
            .Where(i => i.Type == ItemType.Product && i.Status == ItemStatus.Active)
            .ToList();
        var stores = (await _stores.ListByIdsAsync(items.Select(i => i.StoreId).Distinct().ToList(), cancellationToken))
            .Where(s => IsProducer(s) && _featureGuard.EnsureMarketplaceEnabled(s.TerritoryId).IsSuccess)
            .ToDictionary(s => s.Id);
        return items
            .Where(i => stores.ContainsKey(i.StoreId))
            .ToDictionary(i => i.Id, i => new LocalProduct(i, stores[i.StoreId]));
    }

    private static bool IsProducer(Store store) => store.ProducesLocally && store.Status == StoreStatus.Active;

    private static Result<PagedResult<LocalProducer>> Page(IReadOnlyList<LocalProducer> items, PaginationParameters pagination, int total) =>
        Result<PagedResult<LocalProducer>>.Success(new(items, pagination.PageNumber, pagination.PageSize, total));
}
