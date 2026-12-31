using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Marketplace.Infrastructure.Postgres;

public sealed class PostgresStoreItemRepository : IStoreItemRepository
{
    private readonly MarketplaceDbContext _dbContext;

    public PostgresStoreItemRepository(MarketplaceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StoreItem?> GetByIdAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.StoreItems
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == itemId, cancellationToken);

        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<StoreItem>> ListByIdsAsync(IReadOnlyCollection<Guid> itemIds, CancellationToken cancellationToken)
    {
        if (itemIds.Count == 0)
        {
            return Array.Empty<StoreItem>();
        }

        var records = await _dbContext.StoreItems
            .AsNoTracking()
            .Where(l => itemIds.Contains(l.Id))
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StoreItem>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.StoreItems
            .AsNoTracking()
            .Where(l => l.StoreId == storeId)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StoreItem>> ListActiveProductsByStoresAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken)
    {
        if (storeIds.Count == 0)
        {
            return Array.Empty<StoreItem>();
        }

        var records = await _dbContext.StoreItems
            .AsNoTracking()
            .Where(l => storeIds.Contains(l.StoreId) && l.Type == ItemType.Product && l.Status == ItemStatus.Active)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StoreItem>> SearchAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        CancellationToken cancellationToken)
    {
        var items = _dbContext.StoreItems.AsNoTracking()
            .Where(l => l.TerritoryId == territoryId);

        if (type is not null)
        {
            items = items.Where(l => l.Type == type);
        }

        if (status is not null)
        {
            items = items.Where(l => l.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(l => l.Category != null && l.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(tags))
        {
            items = items.Where(l => l.Tags != null && EF.Functions.ILike(l.Tags, $"%{tags}%"));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var searchQuery = query.Trim();
            try
            {
                items = items.Where(l =>
                    EF.Functions.ToTsVector("portuguese",
                        (l.Title ?? "") + " " + (l.Description ?? ""))
                        .Matches(EF.Functions.PlainToTsQuery("portuguese", searchQuery)));
            }
            catch
            {
                items = items.Where(l =>
                    EF.Functions.ILike(l.Title, $"%{searchQuery}%") ||
                    (l.Description != null && EF.Functions.ILike(l.Description, $"%{searchQuery}%")));
            }
        }

        var records = await items
            .OrderByDescending(l => l.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public Task AddAsync(StoreItem item, CancellationToken cancellationToken)
    {
        _dbContext.StoreItems.Add(item.ToRecord());
        return Task.CompletedTask;
    }

    public Task UpdateAsync(StoreItem item, CancellationToken cancellationToken)
    {
        _dbContext.StoreItems.Update(item.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<StoreItem>> SearchPagedAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var items = _dbContext.StoreItems.AsNoTracking()
            .Where(l => l.TerritoryId == territoryId);

        if (type is not null)
        {
            items = items.Where(l => l.Type == type);
        }

        if (status is not null)
        {
            items = items.Where(l => l.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(l => l.Category != null && l.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(tags))
        {
            items = items.Where(l => l.Tags != null && EF.Functions.ILike(l.Tags, $"%{tags}%"));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var searchQuery = query.Trim();
            try
            {
                items = items.Where(l =>
                    EF.Functions.ToTsVector("portuguese",
                        (l.Title ?? "") + " " + (l.Description ?? ""))
                        .Matches(EF.Functions.PlainToTsQuery("portuguese", searchQuery)));
            }
            catch
            {
                items = items.Where(l =>
                    EF.Functions.ILike(l.Title, $"%{searchQuery}%") ||
                    (l.Description != null && EF.Functions.ILike(l.Description, $"%{searchQuery}%")));
            }
        }

        var records = await items
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<int> CountSearchAsync(
        Guid territoryId,
        ItemType? type,
        string? query,
        string? category,
        string? tags,
        ItemStatus? status,
        CancellationToken cancellationToken)
    {
        var items = _dbContext.StoreItems.AsNoTracking()
            .Where(l => l.TerritoryId == territoryId);

        if (type is not null)
        {
            items = items.Where(l => l.Type == type);
        }

        if (status is not null)
        {
            items = items.Where(l => l.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(l => l.Category != null && l.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(tags))
        {
            items = items.Where(l => l.Tags != null && EF.Functions.ILike(l.Tags, $"%{tags}%"));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var searchQuery = query.Trim();
            try
            {
                items = items.Where(l =>
                    EF.Functions.ToTsVector("portuguese",
                        (l.Title ?? "") + " " + (l.Description ?? ""))
                        .Matches(EF.Functions.PlainToTsQuery("portuguese", searchQuery)));
            }
            catch
            {
                items = items.Where(l =>
                    EF.Functions.ILike(l.Title, $"%{searchQuery}%") ||
                    (l.Description != null && EF.Functions.ILike(l.Description, $"%{searchQuery}%")));
            }
        }

        const int maxInt32 = int.MaxValue;
        var count = await items.CountAsync(cancellationToken);
        return count > maxInt32 ? maxInt32 : (int)count;
    }

    public async Task<bool> TryTakeStockAsync(Guid itemId, int quantity, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var exists = await _dbContext.StoreItems.AsNoTracking().Where(i => i.Id == itemId)
            .Select(i => new { i.StockQuantity }).FirstOrDefaultAsync(cancellationToken);
        if (exists is null) return false;
        if (exists.StockQuantity is null) return true;

        // UPDATE condicional: duas confirmações ao mesmo tempo nunca baixam a mesma unidade.
        var changed = await _dbContext.StoreItems
            .Where(i => i.Id == itemId && i.StockQuantity != null && i.StockQuantity >= quantity)
            .ExecuteUpdateAsync(set => set
                .SetProperty(i => i.Status, i => i.StockQuantity == quantity && i.Status == ItemStatus.Active ? ItemStatus.OutOfStock : i.Status)
                .SetProperty(i => i.StockQuantity, i => i.StockQuantity - quantity)
                .SetProperty(i => i.UpdatedAtUtc, nowUtc), cancellationToken);
        return changed == 1;
    }

    public Task ReturnStockAsync(Guid itemId, int quantity, DateTime nowUtc, CancellationToken cancellationToken) =>
        _dbContext.StoreItems
            .Where(i => i.Id == itemId && i.StockQuantity != null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(i => i.Status, i => i.Status == ItemStatus.OutOfStock ? ItemStatus.Active : i.Status)
                .SetProperty(i => i.StockQuantity, i => i.StockQuantity + quantity)
                .SetProperty(i => i.UpdatedAtUtc, nowUtc), cancellationToken);
}
