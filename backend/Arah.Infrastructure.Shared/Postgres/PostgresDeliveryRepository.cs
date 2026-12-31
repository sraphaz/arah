using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Entregadores e pedidos de entrega no SharedDbContext. As mudanças de andamento são UPDATEs
/// condicionais (WHERE Status = esperado), atômicos no banco: de dois entregadores aceitando ao
/// mesmo tempo, só um atualiza a linha.
/// </summary>
public sealed class PostgresDeliveryRepository : IDeliveryRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresDeliveryRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public async Task<CourierProfile?> GetCourierAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.CourierProfiles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TerritoryId == territoryId && c.UserId == userId, cancellationToken);
        return record?.ToDomain();
    }

    public Task AddCourierAsync(CourierProfile courier, CancellationToken cancellationToken)
    {
        _dbContext.CourierProfiles.Add(courier.ToRecord());
        return Task.CompletedTask;
    }

    public async Task UpdateCourierAsync(CourierProfile courier, CancellationToken cancellationToken)
    {
        var record = await _dbContext.CourierProfiles.FirstOrDefaultAsync(c => c.Id == courier.Id, cancellationToken);
        if (record is null) return;
        record.Vehicle = courier.Vehicle;
        record.IsAvailable = courier.IsAvailable;
        record.UpdatedAtUtc = courier.UpdatedAtUtc;
    }

    public async Task<IReadOnlyList<CourierProfile>> ListAvailableCouriersAsync(Guid territoryId, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.CourierProfiles.AsNoTracking()
            .Where(c => c.TerritoryId == territoryId && c.IsAvailable)
            .OrderBy(c => c.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task AddRequestAsync(DeliveryRequest request, CancellationToken cancellationToken)
    {
        _dbContext.DeliveryRequests.Add(request.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<DeliveryRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DeliveryRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<DeliveryRequest>> ListOpenAsync(Guid territoryId, Guid excludeRequesterId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.DeliveryRequests.AsNoTracking()
            .Where(r => r.TerritoryId == territoryId && r.Status == DeliveryStatus.Open && r.RequesterUserId != excludeRequesterId)
            .OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<DeliveryRequest>> ListByRequesterAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.DeliveryRequests.AsNoTracking()
            .Where(r => r.TerritoryId == territoryId && r.RequesterUserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<DeliveryRequest>> ListByCourierAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.DeliveryRequests.AsNoTracking()
            .Where(r => r.TerritoryId == territoryId && r.CourierUserId == userId)
            .OrderBy(r => r.Status == DeliveryStatus.Delivered || r.Status == DeliveryStatus.Cancelled)
            .ThenByDescending(r => r.UpdatedAtUtc).ThenBy(r => r.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<bool> TryAcceptAsync(Guid requestId, Guid courierUserId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var changed = await _dbContext.DeliveryRequests
            .Where(r => r.Id == requestId && r.Status == DeliveryStatus.Open)
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, DeliveryStatus.Accepted)
                .SetProperty(r => r.CourierUserId, courierUserId)
                .SetProperty(r => r.AcceptedAtUtc, nowUtc)
                .SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken);
        return changed == 1;
    }

    public async Task<bool> TryMoveAsync(
        Guid requestId,
        IReadOnlyCollection<DeliveryStatus> from,
        DeliveryStatus to,
        Guid? courierUserId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var fromList = from.ToList();
        var query = _dbContext.DeliveryRequests.Where(r => r.Id == requestId && fromList.Contains(r.Status));
        if (courierUserId is not null)
        {
            query = query.Where(r => r.CourierUserId == courierUserId);
        }

        var changed = to switch
        {
            DeliveryStatus.Open => await query.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, to)
                .SetProperty(r => r.CourierUserId, (Guid?)null)
                .SetProperty(r => r.AcceptedAtUtc, (DateTime?)null)
                .SetProperty(r => r.CourierLatitude, (double?)null)
                .SetProperty(r => r.CourierLongitude, (double?)null)
                .SetProperty(r => r.CourierLocatedAtUtc, (DateTime?)null)
                .SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken),
            DeliveryStatus.PickedUp => await query.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, to)
                .SetProperty(r => r.PickedUpAtUtc, nowUtc)
                .SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken),
            DeliveryStatus.Delivered => await query.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, to)
                .SetProperty(r => r.DeliveredAtUtc, nowUtc)
                .SetProperty(r => r.CourierLatitude, (double?)null)
                .SetProperty(r => r.CourierLongitude, (double?)null)
                .SetProperty(r => r.CourierLocatedAtUtc, (DateTime?)null)
                .SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken),
            _ => await query.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, to)
                .SetProperty(r => r.CourierLatitude, (double?)null)
                .SetProperty(r => r.CourierLongitude, (double?)null)
                .SetProperty(r => r.CourierLocatedAtUtc, (DateTime?)null)
                .SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken)
        };
        return changed == 1;
    }

    public Task<CourierLocation?> GetCourierLocationAsync(Guid requestId, CancellationToken cancellationToken) =>
        LastLocationAsync(_dbContext.DeliveryRequests.Where(r => r.Id == requestId), cancellationToken);

    public Task<CourierLocation?> GetOwnCourierLocationAsync(Guid requestId, Guid courierUserId, CancellationToken cancellationToken) =>
        LastLocationAsync(
            _dbContext.DeliveryRequests.Where(r => r.Id == requestId && r.CourierUserId == courierUserId), cancellationToken);

    private static async Task<CourierLocation?> LastLocationAsync(IQueryable<DeliveryRequestRecord> request, CancellationToken cancellationToken)
    {
        var last = await request.AsNoTracking()
            .Select(r => new { r.CourierLatitude, r.CourierLongitude, r.CourierLocatedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);
        return last is { CourierLatitude: { } latitude, CourierLongitude: { } longitude, CourierLocatedAtUtc: { } at }
            ? new CourierLocation(latitude, longitude, DateTime.SpecifyKind(at, DateTimeKind.Utc))
            : null;
    }

    // Um comando só: se a entrega termina ao mesmo tempo, ou a posição entra antes e é apagada, ou não entra.
    public async Task<bool> TrySetCourierLocationAsync(Guid requestId, Guid courierUserId, CourierLocation? location, CancellationToken cancellationToken)
    {
        if (location is null)
        {
            var erased = await _dbContext.DeliveryRequests
                .Where(r => r.Id == requestId && r.CourierUserId == courierUserId &&
                            (r.Status == DeliveryStatus.Accepted || r.Status == DeliveryStatus.PickedUp))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.CourierLatitude, (double?)null)
                    .SetProperty(r => r.CourierLongitude, (double?)null)
                    .SetProperty(r => r.CourierLocatedAtUtc, (DateTime?)null), cancellationToken);
            return erased == 1;
        }

        // FOR SHARE na linha da pessoa: a exclusão da conta espera esta gravação (e a apaga depois) ou vem antes, e aí
        // nada é gravado.
        return await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            WITH courier AS (
                SELECT u."Id" FROM users u
                WHERE u."Id" = {courierUserId} AND NOT starts_with(u."ExternalId", {User.DeletedExternalIdPrefix})
                FOR SHARE)
            UPDATE delivery_requests d
            SET "CourierLatitude" = {location.Latitude}, "CourierLongitude" = {location.Longitude}, "CourierLocatedAtUtc" = {location.AtUtc}
            FROM courier
            WHERE d."Id" = {requestId} AND d."CourierUserId" = courier."Id"
              AND d."Status" IN ({(int)DeliveryStatus.Accepted}, {(int)DeliveryStatus.PickedUp})
            """,
            cancellationToken) == 1;
    }

    public Task ClearCourierLocationsAsync(Guid courierUserId, CancellationToken cancellationToken) =>
        _dbContext.DeliveryRequests
            .Where(r => r.CourierUserId == courierUserId && r.CourierLocatedAtUtc != null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.CourierLatitude, (double?)null)
                .SetProperty(r => r.CourierLongitude, (double?)null)
                .SetProperty(r => r.CourierLocatedAtUtc, (DateTime?)null), cancellationToken);
}
