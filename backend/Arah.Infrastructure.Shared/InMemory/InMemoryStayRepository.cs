using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IStayRepository usando InMemorySharedStore (um lock para hospedagens e pedidos).</summary>
public sealed class InMemoryStayRepository : IStayRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryStayRepository(InMemorySharedStore store) => _store = store;

    private object Gate => _store.StayListings;

    public Task AddListingAsync(StayListing listing, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayListings.Add(listing);
        }

        return Task.CompletedTask;
    }

    public Task<StayListing?> GetListingAsync(Guid listingId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.StayListings.FirstOrDefault(l => l.Id == listingId));
        }
    }

    public Task<IReadOnlyList<StayListing>> ListListingsByIdsAsync(IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayListing> list = _store.StayListings.Where(l => listingIds.Contains(l.Id)).ToList();
            return Task.FromResult(list);
        }
    }

    public Task<bool> SetListingStatusAsync(Guid listingId, StayListingStatus status, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var listing = _store.StayListings.FirstOrDefault(l => l.Id == listingId);
            listing?.SetStatus(status, nowUtc);
            return Task.FromResult(listing is not null);
        }
    }

    public Task<bool> TrySetLocationAsync(
        Guid listingId, StayLocation? location, DateTime seenUpdatedAtUtc, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var listing = _store.StayListings.FirstOrDefault(l => l.Id == listingId && l.UpdatedAtUtc == seenUpdatedAtUtc);
            listing?.SetLocation(location, nowUtc);
            return Task.FromResult(listing is not null);
        }
    }

    public Task ClearLocationAsync(Guid listingId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayListings.FirstOrDefault(l => l.Id == listingId)?.SetLocation(null, nowUtc);
        }

        return Task.CompletedTask;
    }

    public Task<StayListing?> UpdateListingAsync(Guid listingId, Action<StayListing> edit, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var listing = _store.StayListings.FirstOrDefault(l => l.Id == listingId);
            if (listing is not null) edit(listing);
            return Task.FromResult(listing);
        }
    }

    public Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedHostIds,
        int skip,
        int take,
        CancellationToken cancellationToken,
        StaySearch? search = null)
    {
        lock (Gate)
        {
            IReadOnlyList<StayListing> list = _store.StayListings
                .Where(l => l.TerritoryId == territoryId && l.Status == StayListingStatus.Active && !excludedHostIds.Contains(l.HostUserId))
                .Where(l => search is null || search.Fits(l))
                .Where(l => search is not { CheckIn: { } from, CheckOut: { } to } || !Taken(l.Id, from, to, exceptId: null))
                .Where(l => search?.Area is not { } area || (l.Location is { } p &&
                    p.RegionLatitude >= area.South && p.RegionLatitude <= area.North &&
                    p.RegionLongitude >= area.West && p.RegionLongitude <= area.East))
                .OrderByDescending(l => l.CreatedAtUtc)
                .ThenBy(l => l.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<StayListing>> ListByHostAsync(Guid territoryId, Guid hostUserId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayListing> list = _store.StayListings
                .Where(l => l.TerritoryId == territoryId && l.HostUserId == hostUserId)
                .OrderByDescending(l => l.CreatedAtUtc)
                .ThenBy(l => l.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<StayBookedRange>> ListBookedAsync(Guid listingId, DateOnly fromDate, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayBookedRange> list = _store.StayRequests
                .Where(r => r.ListingId == listingId && r.Status == StayRequestStatus.Accepted && r.CheckOut > fromDate)
                .OrderBy(r => r.CheckIn)
                .Select(r => new StayBookedRange(r.CheckIn, r.CheckOut))
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<StayBlock>> ListBlocksAsync(Guid listingId, DateOnly? fromDate, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayBlock> list = _store.StayBlocks
                .Where(b => b.ListingId == listingId && (fromDate is null || b.To > fromDate))
                .OrderBy(b => b.From)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<StayChangeOutcome> TryBlockAsync(StayBlock block, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.StayListings.All(l => l.Id != block.ListingId))
            {
                return Task.FromResult(StayChangeOutcome.NotAllowed);
            }

            if (HasStay(block.ListingId, block.From, block.To, exceptId: null))
            {
                return Task.FromResult(StayChangeOutcome.DatesTaken);
            }

            var overlapping = _store.StayBlocks.Where(b => b.ListingId == block.ListingId && b.Overlaps(block.From, block.To)).ToList();
            _store.StayBlocks.RemoveAll(overlapping.Contains);
            _store.StayBlocks.Add(block.Merge(overlapping));
            return Task.FromResult(StayChangeOutcome.Done);
        }
    }

    public Task<StayChangeOutcome> TryUnblockAsync(Guid listingId, Guid blockId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var removed = _store.StayBlocks.RemoveAll(b => b.Id == blockId && b.ListingId == listingId);
            return Task.FromResult(removed == 0 ? StayChangeOutcome.NotAllowed : StayChangeOutcome.Done);
        }
    }

    public Task ClearBlocksAsync(Guid listingId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayBlocks.RemoveAll(b => b.ListingId == listingId);
        }

        return Task.CompletedTask;
    }

    public Task<StayRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.StayRequests.FirstOrDefault(r => r.Id == requestId));
        }
    }

    public Task<IReadOnlyList<StayRequest>> ListRequestsAsync(
        Guid territoryId,
        Guid userId,
        bool asHost,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyList<StayRequest> list = _store.StayRequests
                .Where(r => r.TerritoryId == territoryId && (asHost ? r.HostUserId == userId : r.GuestUserId == userId))
                .OrderByDescending(r => r.CreatedAtUtc)
                .ThenBy(r => r.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<IReadOnlyList<StayRequest>> ListHostAcceptedAsync(
        Guid territoryId, Guid hostUserId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult<IReadOnlyList<StayRequest>>(_store.StayRequests
                .Where(r => r.TerritoryId == territoryId && r.HostUserId == hostUserId &&
                            r.Status == StayRequestStatus.Accepted && r.Overlaps(from, to))
                .ToList());
        }
    }

    public Task<int> CountHostPendingAsync(Guid territoryId, Guid hostUserId, DateOnly fromDate, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            return Task.FromResult(_store.StayRequests.Count(r =>
                r.TerritoryId == territoryId && r.HostUserId == hostUserId &&
                r.Status == StayRequestStatus.Pending && r.CheckIn >= fromDate));
        }
    }

    public Task<StayChange> TryCreateRequestAsync(
        StayRequest request,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken,
        Func<StayListing, bool>? booksInstantly = null)
    {
        lock (Gate)
        {
            var listing = _store.StayListings.FirstOrDefault(l => l.Id == request.ListingId);
            if (listing is null || listing.Status != StayListingStatus.Active)
            {
                return Task.FromResult(new StayChange(StayChangeOutcome.NotAllowed, null));
            }

            if (Taken(request.ListingId, request.CheckIn, request.CheckOut, exceptId: null))
            {
                return Task.FromResult(new StayChange(StayChangeOutcome.DatesTaken, null));
            }

            if (_store.StayRequests.Any(r => r.ListingId == request.ListingId && r.GuestUserId == request.GuestUserId &&
                                              r.Status == StayRequestStatus.Pending))
            {
                return Task.FromResult(new StayChange(StayChangeOutcome.AlreadyPending, null));
            }

            var created = booksInstantly?.Invoke(listing) == true ? request.AsAccepted() : request;
            _store.StayRequests.Add(created);
            // Sem outbox neste repositório: o serviço enfileira o aviso.
            return Task.FromResult(new StayChange(StayChangeOutcome.Done, buildNotification(created)));
        }
    }

    public Task<StayChange> TryMoveRequestAsync(
        Guid requestId,
        StayRequestStatus from,
        StayRequestStatus to,
        DateTime nowUtc,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var request = _store.StayRequests.FirstOrDefault(r => r.Id == requestId);
            if (request is null || request.Status != from)
            {
                return Task.FromResult(new StayChange(StayChangeOutcome.NotAllowed, null));
            }

            if (to == StayRequestStatus.Accepted && Taken(request.ListingId, request.CheckIn, request.CheckOut, request.Id))
            {
                return Task.FromResult(new StayChange(StayChangeOutcome.DatesTaken, null));
            }

            request.TryMove(from, to, nowUtc);
            return Task.FromResult(new StayChange(StayChangeOutcome.Done, buildNotification(request)));
        }
    }

    public Task<StayChange> TryCheckInAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var request = _store.StayRequests.FirstOrDefault(r => r.Id == requestId);
            return Task.FromResult(request is not null && request.TryCheckIn(nowUtc)
                ? new StayChange(StayChangeOutcome.Done, buildNotification(request))
                : new StayChange(StayChangeOutcome.NotAllowed, null));
        }
    }

    public Task<StayChange> TryCheckOutAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var request = _store.StayRequests.FirstOrDefault(r => r.Id == requestId);
            return Task.FromResult(request is not null && request.TryCheckOut(nowUtc)
                ? new StayChange(StayChangeOutcome.Done, buildNotification(request))
                : new StayChange(StayChangeOutcome.NotAllowed, null));
        }
    }

    private bool Taken(Guid listingId, DateOnly checkIn, DateOnly checkOut, Guid? exceptId) =>
        HasStay(listingId, checkIn, checkOut, exceptId) ||
        _store.StayBlocks.Any(b => b.ListingId == listingId && b.Overlaps(checkIn, checkOut));

    private bool HasStay(Guid listingId, DateOnly checkIn, DateOnly checkOut, Guid? exceptId) =>
        _store.StayRequests.Any(r => r.ListingId == listingId && r.Id != exceptId &&
                                     r.Status == StayRequestStatus.Accepted && r.Overlaps(checkIn, checkOut));
}
