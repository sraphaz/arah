using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryCheckoutItemRepository : ICheckoutItemRepository
{
    private readonly InMemoryDataStore _dataStore;

    public InMemoryCheckoutItemRepository(InMemoryDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public Task AddRangeAsync(IReadOnlyList<CheckoutItem> items, CancellationToken cancellationToken)
    {
        _dataStore.CheckoutItems.AddRange(items);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CheckoutItem>> ListByCheckoutIdAsync(Guid checkoutId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CheckoutItem>>(_dataStore.CheckoutItems.Where(i => i.CheckoutId == checkoutId).ToList());

    public Task<IReadOnlyDictionary<Guid, int>> HeldQuantitiesAsync(IReadOnlyCollection<Guid> itemIds, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var open = _dataStore.Checkouts
            .Where(c => c.Status is CheckoutStatus.Created or CheckoutStatus.AwaitingPayment && c.CreatedAtUtc >= sinceUtc)
            .Select(c => c.Id)
            .ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<Guid, int>>(_dataStore.CheckoutItems
            .Where(i => itemIds.Contains(i.ItemId) && open.Contains(i.CheckoutId))
            .GroupBy(i => i.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity)));
    }
}
