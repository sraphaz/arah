using Arah.Application.Interfaces;
using Arah.Domain.Demands;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IDemandRepository usando InMemorySharedStore.</summary>
public sealed class InMemoryDemandRepository : IDemandRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryDemandRepository(InMemorySharedStore store) => _store = store;

    public Task AddAsync(Demand demand, CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            _store.Demands.Add(demand);
        }

        return Task.CompletedTask;
    }

    // Em memória a instância já é a mesma da lista.
    public Task UpdateAsync(Demand demand, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> TryAcceptAsync(Guid demandId, Guid offerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            var demand = _store.Demands.FirstOrDefault(d => d.Id == demandId);
            if (demand is null || demand.Status != DemandStatus.Active)
            {
                return Task.FromResult(false);
            }

            demand.AcceptOffer(offerId, nowUtc);
            return Task.FromResult(true);
        }
    }

    public Task<Demand?> GetByIdAsync(Guid demandId, CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            return Task.FromResult(_store.Demands.FirstOrDefault(d => d.Id == demandId));
        }
    }

    public Task<IReadOnlyList<Demand>> ListByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<DemandStatus> statuses,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            IReadOnlyList<Demand> list = _store.Demands
                .Where(d => d.TerritoryId == territoryId && statuses.Contains(d.Status))
                .OrderByDescending(d => d.CreatedAtUtc)
                .ThenBy(d => d.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<Demand>> ListByCreatorAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            IReadOnlyList<Demand> list = _store.Demands
                .Where(d => d.TerritoryId == territoryId && d.CreatedByUserId == userId)
                .OrderByDescending(d => d.CreatedAtUtc)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task AddOfferAsync(DemandOffer offer, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            _store.DemandOffers.Add(offer);
        }

        return Task.CompletedTask;
    }

    public Task UpdateOfferAsync(DemandOffer offer, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            return Task.FromResult(_store.DemandOffers.FirstOrDefault(o => o.Id == offerId));
        }
    }

    public Task<IReadOnlyList<DemandOffer>> ListOffersAsync(Guid demandId, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            IReadOnlyList<DemandOffer> list = _store.DemandOffers
                .Where(o => o.DemandId == demandId)
                .OrderBy(o => o.CreatedAtUtc)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountOpenOffersAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            IReadOnlyDictionary<Guid, int> counts = _store.DemandOffers
                .Where(o => demandIds.Contains(o.DemandId) && o.Status is DemandOfferStatus.Pending or DemandOfferStatus.Accepted)
                .GroupBy(o => o.DemandId)
                .ToDictionary(g => g.Key, g => g.Count());
            return Task.FromResult(counts);
        }
    }
}
