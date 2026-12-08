using Arah.Application.Interfaces;
using Arah.Domain.Territories;

namespace Arah.Infrastructure.Shared.InMemory;

public sealed class InMemoryTerritoryFoundingRepository : ITerritoryFoundingRepository, IMunicipalityTerritoryRepository, INeighborhoodTerritoryRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryTerritoryFoundingRepository(InMemorySharedStore store) => _store = store;

    public Task<TerritoryFounding?> GetAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_store.TerritoryFoundings)
        {
            return Task.FromResult(_store.TerritoryFoundings.GetValueOrDefault(territoryId));
        }
    }

    public Task<bool> TryAddAsync(TerritoryFounding founding, CancellationToken cancellationToken)
    {
        lock (_store.TerritoryFoundings)
        {
            return Task.FromResult(_store.TerritoryFoundings.TryAdd(founding.TerritoryId, founding));
        }
    }

    public Task RemoveAsync(Guid territoryId, Guid founderCapabilityId, CancellationToken cancellationToken)
    {
        lock (_store.TerritoryFoundings)
        {
            if (_store.TerritoryFoundings.TryGetValue(territoryId, out var current) && current.FounderCapabilityId == founderCapabilityId)
                _store.TerritoryFoundings.Remove(territoryId);
        }

        return Task.CompletedTask;
    }

    public Task MarkEstablishedAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (_store.TerritoryFoundings)
        {
            if (_store.TerritoryFoundings.TryGetValue(territoryId, out var founding)) founding.MarkEstablished(nowUtc);
        }

        return Task.CompletedTask;
    }

    public Task<Guid?> GetTerritoryIdAsync(int ibgeCode, CancellationToken cancellationToken)
    {
        lock (_store.MunicipalityTerritories)
        {
            return Task.FromResult(_store.MunicipalityTerritories.TryGetValue(ibgeCode, out var id) ? id : (Guid?)null);
        }
    }

    public Task<Guid> ClaimAsync(int ibgeCode, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (_store.MunicipalityTerritories)
        {
            _store.MunicipalityTerritories.TryAdd(ibgeCode, territoryId);
            return Task.FromResult(_store.MunicipalityTerritories[ibgeCode]);
        }
    }

    public Task<Guid?> GetNeighborhoodTerritoryIdAsync(Guid parentTerritoryId, string slug, CancellationToken cancellationToken)
    {
        lock (_store.NeighborhoodTerritories)
        {
            return Task.FromResult(_store.NeighborhoodTerritories.TryGetValue((parentTerritoryId, slug), out var id) ? id : (Guid?)null);
        }
    }

    public Task<Guid> ClaimNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken, Guid? createdByUserId = null)
    {
        lock (_store.NeighborhoodTerritories)
        {
            if (_store.NeighborhoodTerritories.TryAdd((parentTerritoryId, slug), territoryId) && createdByUserId is { } creator)
            {
                _store.NeighborhoodCreations.Add((creator, territoryId, nowUtc));
            }

            return Task.FromResult(_store.NeighborhoodTerritories[(parentTerritoryId, slug)]);
        }
    }

    public Task<Guid?> ClaimNeighborhoodWithinQuotaAsync(
        Guid parentTerritoryId, string slug, Guid territoryId, DateTime nowUtc,
        Guid createdByUserId, DateTime sinceUtc, int maxPerUser, CancellationToken cancellationToken)
    {
        lock (_store.NeighborhoodTerritories)
        {
            if (_store.NeighborhoodTerritories.TryGetValue((parentTerritoryId, slug), out var owner)) return Task.FromResult<Guid?>(owner);
            var live = _store.NeighborhoodTerritories.Values.ToHashSet();
            var used = _store.NeighborhoodCreations.Count(c => c.UserId == createdByUserId && c.AtUtc >= sinceUtc && live.Contains(c.TerritoryId));
            if (used >= maxPerUser) return Task.FromResult<Guid?>(null);
            _store.NeighborhoodTerritories[(parentTerritoryId, slug)] = territoryId;
            _store.NeighborhoodCreations.Add((createdByUserId, territoryId, nowUtc));
            return Task.FromResult<Guid?>(territoryId);
        }
    }

    public Task<int> CountCreatedByAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        lock (_store.NeighborhoodTerritories)
        {
            // Só reservas que ainda valem (a liberada por falha não conta).
            var live = _store.NeighborhoodTerritories.Values.ToHashSet();
            return Task.FromResult(_store.NeighborhoodCreations.Count(c => c.UserId == userId && c.AtUtc >= sinceUtc && live.Contains(c.TerritoryId)));
        }
    }

    public Task ReleaseNeighborhoodAsync(Guid parentTerritoryId, string slug, Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_store.NeighborhoodTerritories)
        {
            if (_store.NeighborhoodTerritories.TryGetValue((parentTerritoryId, slug), out var current) && current == territoryId)
                _store.NeighborhoodTerritories.Remove((parentTerritoryId, slug));
        }

        return Task.CompletedTask;
    }
}
