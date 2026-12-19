using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services.Users;

/// <summary>Item do Mercado salvo, como aparece na aba Mercado de Salvos.</summary>
public sealed record SavedStoreItemSummary(
    Guid ItemId,
    Guid TerritoryId,
    Guid StoreId,
    string Title,
    string? StoreName,
    decimal? PriceAmount,
    string? Currency,
    string? Unit,
    bool Available,
    DateTime SavedAtUtc);

public enum SaveStoreItemOutcome
{
    Saved,
    ItemNotFound,

    /// <summary>Já tem <see cref="SavedStoreItemService.MaxSaved"/> itens salvos.</summary>
    LimitReached,
}

/// <summary>
/// Salvos do Mercado: guardar um item para ver depois. Item arquivado ou de loja arquivada some da lista;
/// item esgotado ou de loja pausada continua, marcado como indisponível.
/// </summary>
public sealed class SavedStoreItemService
{
    /// <summary>Teto de itens salvos por pessoa; a lista inteira cabe numa resposta.</summary>
    public const int MaxSaved = 500;
    public const int MaxPageSize = MaxSaved;

    private readonly ISavedStoreItemStore _store;
    private readonly IStoreItemRepository _items;
    private readonly IStoreRepository _stores;
    private readonly TerritoryFeatureFlagGuard? _featureGuard;

    public SavedStoreItemService(
        ISavedStoreItemStore store,
        IStoreItemRepository items,
        IStoreRepository stores,
        TerritoryFeatureFlagGuard? featureGuard = null)
    {
        _store = store;
        _items = items;
        _stores = stores;
        _featureGuard = featureGuard;
    }

    /// <summary>Mercado desligado no território: o item não aparece (como na busca e no detalhe).</summary>
    private bool MarketplaceOff(Guid territoryId) =>
        _featureGuard is not null && _featureGuard.EnsureMarketplaceEnabled(territoryId).IsFailure;

    public async Task<SaveStoreItemOutcome> SaveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        var item = await _items.GetByIdAsync(itemId, cancellationToken);
        if (item is null || item.Status == ItemStatus.Archived || MarketplaceOff(item.TerritoryId))
            return SaveStoreItemOutcome.ItemNotFound;
        var store = await _stores.GetByIdAsync(item.StoreId, cancellationToken);
        if (store is null || store.Status == StoreStatus.Archived)
            return SaveStoreItemOutcome.ItemNotFound;
        var existing = await _store.ListAsync(userId, 0, MaxSaved, cancellationToken);
        if (existing.Count >= MaxSaved && existing.All(e => e.ItemId != itemId))
            return SaveStoreItemOutcome.LimitReached;

        await _store.SaveAsync(userId, itemId, item.TerritoryId, DateTime.UtcNow, cancellationToken);
        return SaveStoreItemOutcome.Saved;
    }

    public Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken) =>
        _store.RemoveAsync(userId, itemId, cancellationToken);

    /// <summary>Mais recentes primeiro (até <see cref="MaxSaved"/>), sem itens ou lojas arquivados.</summary>
    public async Task<IReadOnlyList<SavedStoreItemSummary>> ListAsync(Guid userId, int pageSize, CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var entries = await _store.ListAsync(userId, 0, MaxSaved, cancellationToken);
        if (entries.Count == 0)
            return Array.Empty<SavedStoreItemSummary>();

        var items = (await _items.ListByIdsAsync(entries.Select(e => e.ItemId).ToList(), cancellationToken))
            .ToDictionary(i => i.Id);
        var stores = new Dictionary<Guid, Store?>();
        var result = new List<SavedStoreItemSummary>();
        foreach (var entry in entries)
        {
            if (!items.TryGetValue(entry.ItemId, out var item) || item.Status == ItemStatus.Archived
                || MarketplaceOff(item.TerritoryId))
                continue;
            if (!stores.TryGetValue(item.StoreId, out var store))
            {
                store = await _stores.GetByIdAsync(item.StoreId, cancellationToken);
                stores[item.StoreId] = store;
            }
            if (store is null || store.Status == StoreStatus.Archived)
                continue;

            result.Add(new SavedStoreItemSummary(
                item.Id,
                item.TerritoryId,
                item.StoreId,
                item.Title,
                store.DisplayName,
                item.PriceAmount,
                item.Currency,
                item.Unit,
                item.Status == ItemStatus.Active && store.Status == StoreStatus.Active,
                entry.SavedAtUtc));
            if (result.Count >= size)
                break;
        }
        return result;
    }
}
