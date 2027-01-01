using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Marketplace.Infrastructure.Postgres;

public sealed class PostgresCheckoutRepository : ICheckoutRepository
{
    private readonly MarketplaceDbContext _dbContext;

    public PostgresCheckoutRepository(MarketplaceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Checkout?> GetByIdAsync(Guid checkoutId, CancellationToken cancellationToken)
    {
        // Sem rastreamento, como as outras leituras: UpdateAsync anexa um registro novo, e um registro já
        // rastreado com o mesmo Id faria o EF recusar a atualização.
        var record = await _dbContext.Checkouts
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == checkoutId, cancellationToken);
        return record?.ToDomain();
    }

    public Task AddAsync(Checkout checkout, CancellationToken cancellationToken)
    {
        _dbContext.Checkouts.Add(checkout.ToRecord());
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Checkout checkout, CancellationToken cancellationToken)
    {
        _dbContext.Checkouts.Update(checkout.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Checkout>> ListByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.Checkouts
            .AsNoTracking()
            .Where(c => c.BuyerUserId == userId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Checkout>> ListAllAsync(CancellationToken cancellationToken)
    {
        var records = await _dbContext.Checkouts
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Checkout>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.Checkouts.AsNoTracking()
            .Where(c => c.StoreId == storeId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<Checkout>> ListPaidByStoreAsync(
        Guid storeId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var records = await _dbContext.Checkouts.AsNoTracking()
            .Where(c => c.StoreId == storeId && c.Status == CheckoutStatus.Paid && c.CreatedAtUtc >= fromUtc && c.CreatedAtUtc < toUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<bool> TryTransitionAsync(Guid checkoutId, IReadOnlyCollection<CheckoutStatus> from, CheckoutStatus to,
        string? gatewayPaymentId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var allowed = from.ToList();
        var query = _dbContext.Checkouts.Where(c => c.Id == checkoutId && allowed.Contains(c.Status));
        var changed = string.IsNullOrWhiteSpace(gatewayPaymentId)
            ? await query.ExecuteUpdateAsync(set => set
                .SetProperty(c => c.Status, to)
                .SetProperty(c => c.UpdatedAtUtc, atUtc), cancellationToken)
            : await query.ExecuteUpdateAsync(set => set
                .SetProperty(c => c.Status, to)
                .SetProperty(c => c.GatewayPaymentId, gatewayPaymentId)
                .SetProperty(c => c.UpdatedAtUtc, atUtc), cancellationToken);
        return changed == 1;
    }
}
