using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Uma loja que produz no território e os produtos que ela tem à venda.</summary>
public sealed record LocalProducer(Store Store, IReadOnlyList<StoreItem> Products);

/// <summary>
/// Catálogo de produtores do território (FASE17): as lojas ativas que marcaram "produzo aqui". Loja sem produto à
/// venda também aparece. Só membros do território veem, como nas compras coletivas.
/// </summary>
public sealed class ProducerCatalogService
{
    private readonly IStoreRepository _stores;
    private readonly IStoreItemRepository _items;
    private readonly ITerritoryMembershipRepository _memberships;

    public ProducerCatalogService(
        IStoreRepository stores,
        IStoreItemRepository items,
        ITerritoryMembershipRepository memberships)
    {
        _stores = stores;
        _items = items;
        _memberships = memberships;
    }

    public async Task<PagedResult<LocalProducer>> ListAsync(
        Guid territoryId,
        Guid userId,
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        if (await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is null)
            return Page(Array.Empty<LocalProducer>(), pagination, 0);

        var producers = (await _stores.ListByTerritoryAsync(territoryId, cancellationToken))
            .Where(s => s.ProducesLocally && s.Status == StoreStatus.Active)
            .OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Id)
            .ToList();
        var page = producers.Skip(pagination.Skip).Take(pagination.Take).ToList();
        if (page.Count == 0) return Page(Array.Empty<LocalProducer>(), pagination, producers.Count);

        // Uma busca só para a página inteira, em vez de uma por loja.
        var products = (await _items.SearchAsync(
                territoryId, ItemType.Product, null, null, null, ItemStatus.Active, cancellationToken))
            .ToLookup(i => i.StoreId);

        return Page(
            page.Select(s => new LocalProducer(
                s, products[s.Id].OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase).ToList())).ToList(),
            pagination,
            producers.Count);
    }

    private static PagedResult<LocalProducer> Page(IReadOnlyList<LocalProducer> items, PaginationParameters pagination, int total) =>
        new(items, pagination.PageNumber, pagination.PageSize, total);
}
