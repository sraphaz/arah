using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryCheckoutRepository : ICheckoutRepository
{
    private readonly InMemoryDataStore _dataStore;

    public InMemoryCheckoutRepository(InMemoryDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public Task<Checkout?> GetByIdAsync(Guid checkoutId, CancellationToken cancellationToken)
    {
        var checkout = _dataStore.Checkouts.FirstOrDefault(c => c.Id == checkoutId);
        return Task.FromResult(checkout);
    }

    public Task AddAsync(Checkout checkout, CancellationToken cancellationToken)
    {
        _dataStore.Checkouts.Add(checkout);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Checkout checkout, CancellationToken cancellationToken)
    {
        var index = _dataStore.Checkouts.FindIndex(c => c.Id == checkout.Id);
        if (index >= 0)
        {
            _dataStore.Checkouts[index] = checkout;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Checkout>> ListByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var checkouts = _dataStore.Checkouts
            .Where(c => c.BuyerUserId == userId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToList();

        return Task.FromResult<IReadOnlyList<Checkout>>(checkouts);
    }

    public Task<IReadOnlyList<Checkout>> ListAllAsync(CancellationToken cancellationToken)
    {
        var checkouts = _dataStore.Checkouts
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToList();

        return Task.FromResult<IReadOnlyList<Checkout>>(checkouts);
    }

    public Task<IReadOnlyList<Checkout>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Checkout>>(_dataStore.Checkouts.Where(c => c.StoreId == storeId)
            .OrderByDescending(c => c.CreatedAtUtc).ToList());

    public Task<IReadOnlyList<Checkout>> ListPaidByStoreAsync(Guid storeId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Checkout>>(_dataStore.Checkouts
            .Where(c => c.StoreId == storeId && c.Status == CheckoutStatus.Paid && c.CreatedAtUtc >= fromUtc && c.CreatedAtUtc < toUtc)
            .ToList());

    private static readonly object TransitionGate = new();

    public Task<bool> TryTransitionAsync(Guid checkoutId, IReadOnlyCollection<CheckoutStatus> from, CheckoutStatus to, string? gatewayPaymentId,
        DateTime atUtc, CancellationToken cancellationToken)
    {
        lock (TransitionGate)
        {
            var stored = _dataStore.Checkouts.FirstOrDefault(c => c.Id == checkoutId);
            if (stored is null || !from.Contains(stored.Status)) return Task.FromResult(false);
            stored.SetStatus(to, atUtc);
            if (!string.IsNullOrWhiteSpace(gatewayPaymentId)) stored.AttachGatewayPayment(gatewayPaymentId, atUtc);
            return Task.FromResult(true);
        }
    }
}
