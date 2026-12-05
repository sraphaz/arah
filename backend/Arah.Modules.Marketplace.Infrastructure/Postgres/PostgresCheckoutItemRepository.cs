using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Marketplace.Infrastructure.Postgres;

public sealed class PostgresCheckoutItemRepository : ICheckoutItemRepository
{
    private readonly MarketplaceDbContext _dbContext;

    public PostgresCheckoutItemRepository(MarketplaceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddRangeAsync(IReadOnlyList<CheckoutItem> items, CancellationToken cancellationToken)
    {
        var records = items.Select(item => item.ToRecord()).ToList();
        _dbContext.CheckoutItems.AddRange(records);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<CheckoutItem>> ListByCheckoutIdAsync(Guid checkoutId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.CheckoutItems.AsNoTracking().Where(i => i.CheckoutId == checkoutId).ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> HeldQuantitiesAsync(IReadOnlyCollection<Guid> itemIds, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        if (itemIds.Count == 0) return new Dictionary<Guid, int>();
        var rows = await _dbContext.CheckoutItems.AsNoTracking()
            .Where(i => itemIds.Contains(i.ItemId))
            .Join(_dbContext.Checkouts.AsNoTracking().Where(c =>
                    (c.Status == CheckoutStatus.Created || c.Status == CheckoutStatus.AwaitingPayment) && c.CreatedAtUtc >= sinceUtc),
                i => i.CheckoutId, c => c.Id, (i, _) => i)
            .GroupBy(i => i.ItemId)
            .Select(g => new { g.Key, Quantity = g.Sum(i => i.Quantity) })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => r.Quantity);
    }
}
