using Arah.Application.Interfaces;
using Arah.Application.Models;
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
        CancellationToken cancellationToken,
        DemandKind? kind = null,
        DemandDirection? direction = null,
        DemandSearch? search = null)
    {
        lock (_store.Demands)
        {
            IReadOnlyList<Demand> list = _store.Demands
                .Where(d => d.TerritoryId == territoryId && statuses.Contains(d.Status))
                .Where(d => (kind == null || d.Kind == kind) && (direction == null ? d.Direction != DemandDirection.Trade : d.Direction == direction))
                .Where(d => search == null || search.Matches(d))
                .OrderByDescending(d => d.CreatedAtUtc)
                .ThenBy(d => d.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<Demand>> ListByCreatorAsync(
        Guid territoryId,
        Guid userId,
        DemandKind? kind,
        int skip,
        int take,
        CancellationToken cancellationToken,
        DemandDirection? direction = null,
        DemandSearch? search = null)
    {
        lock (_store.Demands)
        {
            IReadOnlyList<Demand> list = _store.Demands
                .Where(d => d.TerritoryId == territoryId && d.CreatedByUserId == userId && (kind == null || d.Kind == kind))
                .Where(d => direction == null ? d.Direction != DemandDirection.Trade : d.Direction == direction)
                .Where(d => search == null || search.Matches(d))
                .OrderByDescending(d => d.CreatedAtUtc)
                .ThenBy(d => d.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<bool> TryChangeStatusAsync(
        Guid demandId,
        IReadOnlyCollection<DemandStatus> from,
        DemandStatus to,
        Guid? acceptedOfferId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            var demand = _store.Demands.FirstOrDefault(d => d.Id == demandId);
            return Task.FromResult(demand is not null && demand.TryMove(from, to, acceptedOfferId, nowUtc));
        }
    }

    public Task<bool> TryAddOfferAsync(DemandOffer offer, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            var hasOpen = _store.DemandOffers.Any(o =>
                o.DemandId == offer.DemandId &&
                o.OfferedByUserId == offer.OfferedByUserId &&
                o.Status is DemandOfferStatus.Pending or DemandOfferStatus.Accepted);
            if (hasOpen)
            {
                return Task.FromResult(false);
            }

            _store.DemandOffers.Add(offer);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryChangeOfferStatusAsync(
        Guid offerId,
        DemandOfferStatus from,
        DemandOfferStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        return ChangeOffer(offerId, offer => offer.TryMove(from, to, nowUtc));
    }

    public Task<bool> TryProposeCounterAsync(Guid offerId, DemandCounterProposal counter, DateTime nowUtc, CancellationToken cancellationToken) =>
        ChangeOffer(offerId, offer => offer.TryPropose(counter, nowUtc));

    public Task<bool> TrySelectOfferAsync(Guid demandId, Guid offerId, Guid? counterId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (_store.Demands)
        {
            var demand = _store.Demands.FirstOrDefault(d => d.Id == demandId);
            return ChangeOffer(offerId, offer =>
                demand is not null &&
                offer.DemandId == demandId &&
                offer.CanBeChosen(counterId) &&
                demand.TryMove(new[] { DemandStatus.Active }, DemandStatus.Accepted, offerId, nowUtc) &&
                offer.TryChoose(counterId, nowUtc));
        }
    }

    public Task<bool> TryDeclineCounterAsync(Guid offerId, Guid counterId, DateTime nowUtc, CancellationToken cancellationToken) =>
        ChangeOffer(offerId, offer => offer.TryDeclineCounter(counterId, nowUtc));

    private Task<bool> ChangeOffer(Guid offerId, Func<DemandOffer, bool> change)
    {
        lock (_store.DemandOffers)
        {
            var offer = _store.DemandOffers.FirstOrDefault(o => o.Id == offerId);
            return Task.FromResult(offer is not null && change(offer));
        }
    }

    public Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            return Task.FromResult(_store.DemandOffers.FirstOrDefault(o => o.Id == offerId));
        }
    }

    public Task<IReadOnlyList<DemandOffer>> ListOffersByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (_store.DemandOffers)
        {
            IReadOnlyList<DemandOffer> list = _store.DemandOffers
                .Where(o => o.OfferedByUserId == userId)
                .OrderByDescending(o => o.CreatedAtUtc)
                .ThenBy(o => o.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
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
