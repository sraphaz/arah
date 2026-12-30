using Arah.Application.Interfaces;
using Arah.Domain.Stays;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Implementação Postgres de IStayFavoriteRepository. Cada mudança é uma instrução só.</summary>
public sealed class PostgresStayFavoriteRepository : IStayFavoriteRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresStayFavoriteRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(Guid userId, StayFavorite favorite, CancellationToken cancellationToken) =>
        // Dois toques ao mesmo tempo não dão erro de chave repetida.
        _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO stay_favorites ("UserId", "ListingId", "CreatedAtUtc")
            VALUES ({userId}, {favorite.ListingId}, {favorite.CreatedAtUtc})
            ON CONFLICT ("UserId", "ListingId") DO NOTHING
            """,
            cancellationToken);

    public Task RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken) =>
        _dbContext.StayFavorites.Where(f => f.UserId == userId && f.ListingId == listingId).ExecuteDeleteAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> MarkedAsync(Guid userId, IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken)
    {
        var ids = listingIds.ToList();
        var marked = await _dbContext.StayFavorites
            .Where(f => f.UserId == userId && ids.Contains(f.ListingId))
            .Select(f => f.ListingId)
            .ToListAsync(cancellationToken);
        return marked.ToHashSet();
    }

    public async Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid userId, Guid territoryId, IReadOnlyCollection<Guid> excludedHostIds, int skip, int take, CancellationToken cancellationToken)
    {
        var excluded = excludedHostIds.ToList();
        var query =
            from favorite in _dbContext.StayFavorites
            join listing in _dbContext.StayListings on favorite.ListingId equals listing.Id
            where favorite.UserId == userId && listing.TerritoryId == territoryId &&
                  listing.Status == StayListingStatus.Active && !excluded.Contains(listing.HostUserId)
            orderby favorite.CreatedAtUtc descending, listing.Id
            select listing;
        var records = await query.AsNoTracking().Skip(skip).Take(take).ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StayFavorite>> ListAllAsync(Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        await _dbContext.StayFavorites
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .ThenBy(f => f.ListingId)
            .Skip(skip)
            .Take(take)
            .Select(f => new StayFavorite(f.ListingId, f.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken) =>
        _dbContext.StayFavorites.Where(f => f.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
