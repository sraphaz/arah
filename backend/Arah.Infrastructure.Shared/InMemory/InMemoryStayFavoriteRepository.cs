using Arah.Application.Interfaces;
using Arah.Domain.Stays;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IStayFavoriteRepository, com o mesmo lock das hospedagens.</summary>
public sealed class InMemoryStayFavoriteRepository : IStayFavoriteRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryStayFavoriteRepository(InMemorySharedStore store) => _store = store;

    private object Gate => _store.StayListings;

    public Task AddAsync(Guid userId, StayFavorite favorite, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (!_store.StayFavorites.Any(f => f.UserId == userId && f.Favorite.ListingId == favorite.ListingId))
            {
                _store.StayFavorites.Add((userId, favorite));
            }
        }

        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayFavorites.RemoveAll(f => f.UserId == userId && f.Favorite.ListingId == listingId);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<Guid>> MarkedAsync(Guid userId, IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlySet<Guid> marked = Mine(userId).Select(f => f.ListingId).Where(id => listingIds.Contains(id)).ToHashSet();
            return Task.FromResult(marked);
        }
    }

    public Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid userId, Guid territoryId, IReadOnlyCollection<Guid> excludedHostIds, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayListing> list = Mine(userId)
                .Join(_store.StayListings, f => f.ListingId, l => l.Id, (_, listing) => listing)
                .Where(l => l.TerritoryId == territoryId && l.Status == StayListingStatus.Active && !excludedHostIds.Contains(l.HostUserId))
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<StayFavorite>> ListAllAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayFavorite> list = Mine(userId).Skip(skip).Take(take).ToList();
            return Task.FromResult(list);
        }
    }

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayFavorites.RemoveAll(f => f.UserId == userId);
        }

        return Task.CompletedTask;
    }

    /// <summary>A marcada por último primeiro.</summary>
    private IEnumerable<StayFavorite> Mine(Guid userId) => _store.StayFavorites
        .Where(f => f.UserId == userId)
        .Select(f => f.Favorite)
        .OrderByDescending(f => f.CreatedAtUtc)
        .ThenBy(f => f.ListingId);
}
