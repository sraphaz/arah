using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;

namespace Arah.Infrastructure.Shared.InMemory;

public sealed class InMemoryDeliveryRepository : IDeliveryRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryDeliveryRepository(InMemorySharedStore store) => _store = store;

    public Task<CourierProfile?> GetCourierAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        lock (_store.CourierProfiles)
        {
            return Task.FromResult(_store.CourierProfiles.FirstOrDefault(c => c.TerritoryId == territoryId && c.UserId == userId));
        }
    }

    public Task AddCourierAsync(CourierProfile courier, CancellationToken cancellationToken)
    {
        lock (_store.CourierProfiles)
        {
            if (_store.CourierProfiles.Any(c => c.TerritoryId == courier.TerritoryId && c.UserId == courier.UserId))
                throw new InvalidOperationException("Courier already registered in this territory.");
            _store.CourierProfiles.Add(courier);
        }

        return Task.CompletedTask;
    }

    // O objeto da lista é o mesmo que o serviço alterou.
    public Task UpdateCourierAsync(CourierProfile courier, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<CourierProfile>> ListAvailableCouriersAsync(Guid territoryId, int take, CancellationToken cancellationToken)
    {
        lock (_store.CourierProfiles)
        {
            IReadOnlyList<CourierProfile> list = _store.CourierProfiles
                .Where(c => c.TerritoryId == territoryId && c.IsAvailable)
                .OrderBy(c => c.CreatedAtUtc)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task AddRequestAsync(DeliveryRequest request, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            _store.DeliveryRequests.Add(request);
        }

        return Task.CompletedTask;
    }

    public Task<DeliveryRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            return Task.FromResult(_store.DeliveryRequests.FirstOrDefault(r => r.Id == requestId));
        }
    }

    public Task<IReadOnlyList<DeliveryRequest>> ListOpenAsync(Guid territoryId, Guid excludeRequesterId, int skip, int take, CancellationToken cancellationToken) =>
        Query(r => r.TerritoryId == territoryId && r.Status == DeliveryStatus.Open && r.RequesterUserId != excludeRequesterId,
            q => q.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id), skip, take);

    public Task<IReadOnlyList<DeliveryRequest>> ListByRequesterAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        Query(r => r.TerritoryId == territoryId && r.RequesterUserId == userId,
            q => q.OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id), skip, take);

    public Task<IReadOnlyList<DeliveryRequest>> ListByCourierAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        Query(r => r.TerritoryId == territoryId && r.CourierUserId == userId,
            q => q.OrderBy(r => r.Status == DeliveryStatus.Delivered || r.Status == DeliveryStatus.Cancelled)
                .ThenByDescending(r => r.UpdatedAtUtc).ThenBy(r => r.Id), skip, take);

    public Task<bool> TryAcceptAsync(Guid requestId, Guid courierUserId, DateTime nowUtc, CancellationToken cancellationToken) =>
        Replace(requestId, r => r.Status == DeliveryStatus.Open,
            r => Copy(r, DeliveryStatus.Accepted, courierUserId, nowUtc, acceptedAt: nowUtc));

    public Task<bool> TryMoveAsync(
        Guid requestId,
        IReadOnlyCollection<DeliveryStatus> from,
        DeliveryStatus to,
        Guid? courierUserId,
        DateTime nowUtc,
        CancellationToken cancellationToken) =>
        Replace(requestId, r => from.Contains(r.Status) && (courierUserId == null || r.CourierUserId == courierUserId),
            r => to switch
            {
                // Desistência: volta a ficar aberto, sem entregador.
                DeliveryStatus.Open => Copy(r, to, null, nowUtc),
                DeliveryStatus.PickedUp => Copy(r, to, r.CourierUserId, nowUtc, pickedUpAt: nowUtc),
                DeliveryStatus.Delivered => Copy(r, to, r.CourierUserId, nowUtc, deliveredAt: nowUtc),
                _ => Copy(r, to, r.CourierUserId, nowUtc)
            });

    public Task<CourierLocation?> GetCourierLocationAsync(Guid requestId, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            return Task.FromResult(_store.CourierLocations.GetValueOrDefault(requestId));
        }
    }

    public Task<CourierLocation?> GetOwnCourierLocationAsync(Guid requestId, Guid courierUserId, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            var own = _store.DeliveryRequests.Any(r => r.Id == requestId && r.CourierUserId == courierUserId);
            return Task.FromResult(own ? _store.CourierLocations.GetValueOrDefault(requestId) : null);
        }
    }

    public Task<bool> TrySetCourierLocationAsync(Guid requestId, Guid courierUserId, CourierLocation? location, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            if (!_store.DeliveryRequests.Any(r => r.Id == requestId && r.CourierUserId == courierUserId && r.IsUnderWay) ||
                (location is not null && _store.Users.Any(u => u.Id == courierUserId && u.IsDeleted)))
                return Task.FromResult(false);
            if (location is null) _store.CourierLocations.Remove(requestId);
            else _store.CourierLocations[requestId] = location;
            return Task.FromResult(true);
        }
    }

    public Task ClearCourierLocationsAsync(Guid courierUserId, CancellationToken cancellationToken)
    {
        lock (_store.DeliveryRequests)
        {
            foreach (var request in _store.DeliveryRequests.Where(r => r.CourierUserId == courierUserId))
                _store.CourierLocations.Remove(request.Id);
        }

        return Task.CompletedTask;
    }

    private Task<IReadOnlyList<DeliveryRequest>> Query(
        Func<DeliveryRequest, bool> where,
        Func<IEnumerable<DeliveryRequest>, IOrderedEnumerable<DeliveryRequest>> order,
        int skip,
        int take)
    {
        lock (_store.DeliveryRequests)
        {
            IReadOnlyList<DeliveryRequest> list = order(_store.DeliveryRequests.Where(where)).Skip(skip).Take(take).ToList();
            return Task.FromResult(list);
        }
    }

    private Task<bool> Replace(Guid requestId, Func<DeliveryRequest, bool> when, Func<DeliveryRequest, DeliveryRequest> next)
    {
        lock (_store.DeliveryRequests)
        {
            var index = _store.DeliveryRequests.FindIndex(r => r.Id == requestId);
            if (index < 0 || !when(_store.DeliveryRequests[index])) return Task.FromResult(false);
            _store.DeliveryRequests[index] = next(_store.DeliveryRequests[index]);
            if (!_store.DeliveryRequests[index].IsUnderWay) _store.CourierLocations.Remove(requestId);
            return Task.FromResult(true);
        }
    }

    private static DeliveryRequest Copy(
        DeliveryRequest r,
        DeliveryStatus status,
        Guid? courier,
        DateTime nowUtc,
        DateTime? acceptedAt = default,
        DateTime? pickedUpAt = default,
        DateTime? deliveredAt = default) =>
        new(r.Id, r.TerritoryId, r.RequesterUserId, r.Pickup, r.Dropoff, r.Description, r.Size, r.FeeCents, status, courier,
            r.CreatedAtUtc, nowUtc,
            status == DeliveryStatus.Open ? null : acceptedAt ?? r.AcceptedAtUtc,
            pickedUpAt ?? r.PickedUpAtUtc,
            deliveredAt ?? r.DeliveredAtUtc);
}
