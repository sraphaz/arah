using Arah.Modules.Marketplace.Domain;

namespace Arah.Modules.Marketplace.Application.Interfaces;

public interface IStoreItemRepository
{
    Task<StoreItem?> GetByIdAsync(Guid itemId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StoreItem>> ListByIdsAsync(IReadOnlyCollection<Guid> itemIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<StoreItem>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken);
    /// <summary>Os produtos à venda (ativos) destas lojas, numa busca só.</summary>
    Task<IReadOnlyList<StoreItem>> ListActiveProductsByStoresAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<StoreItem>> SearchAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        CancellationToken cancellationToken);
    Task AddAsync(StoreItem item, CancellationToken cancellationToken);
    Task UpdateAsync(StoreItem item, CancellationToken cancellationToken);
    
    /// <summary>
    /// Searches items with pagination.
    /// </summary>
    Task<IReadOnlyList<StoreItem>> SearchPagedAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken);
    
    /// <summary>
    /// Counts items matching search criteria.
    /// </summary>
    Task<int> CountSearchAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        CancellationToken cancellationToken);

    /// <summary>
    /// Baixa unidades de forma atômica (grava na hora): só baixa se houver o bastante e devolve se baixou.
    /// Item sem controle de estoque conta como baixado. Zerado, o item fica esgotado.
    /// </summary>
    Task<bool> TryTakeStockAsync(Guid itemId, int quantity, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Devolve unidades de forma atômica (grava na hora). Esgotado volta a ficar à venda.</summary>
    Task ReturnStockAsync(Guid itemId, int quantity, DateTime nowUtc, CancellationToken cancellationToken);
}
