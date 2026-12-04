using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Implementação Postgres de IStayRepository usando SharedDbContext. Pedir, aceitar, recusar e
/// cancelar rodam numa transação própria que trava a hospedagem (SELECT ... FOR UPDATE), confere
/// as datas e grava o pedido e o aviso no outbox juntos.
/// </summary>
public sealed class PostgresStayRepository : IStayRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresStayRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task AddListingAsync(StayListing listing, CancellationToken cancellationToken)
    {
        _dbContext.StayListings.Add(listing.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<StayListing?> GetListingAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.StayListings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<StayListing>> ListListingsByIdsAsync(IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken)
    {
        var ids = listingIds.ToList();
        var records = await _dbContext.StayListings.AsNoTracking().Where(l => ids.Contains(l.Id)).ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<bool> SetListingStatusAsync(Guid listingId, StayListingStatus status, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var changed = await _dbContext.StayListings
            .Where(l => l.Id == listingId)
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.Status, status).SetProperty(l => l.UpdatedAtUtc, nowUtc), cancellationToken);
        return changed == 1;
    }

    public async Task UpdateListingAsync(StayListing listing, CancellationToken cancellationToken)
    {
        var record = await _dbContext.StayListings.FirstOrDefaultAsync(l => l.Id == listing.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.Title = listing.Title;
        record.Description = listing.Description;
        record.Kind = listing.Kind;
        record.MaxGuests = listing.MaxGuests;
        record.NightlyPriceCents = listing.NightlyPriceCents;
        record.MinNights = listing.MinNights;
        record.HouseRules = listing.HouseRules;
        record.CleaningFeeCents = listing.CleaningFeeCents;
        record.InstantBook = listing.InstantBook;
        record.CheckInInstructions = listing.CheckInInstructions;
        record.Status = listing.Status;
        record.UpdatedAtUtc = listing.UpdatedAtUtc;
    }

    public async Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedHostIds,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var excluded = excludedHostIds.ToList();
        var records = await _dbContext.StayListings
            .AsNoTracking()
            .Where(l => l.TerritoryId == territoryId && l.Status == StayListingStatus.Active && !excluded.Contains(l.HostUserId))
            .OrderByDescending(l => l.CreatedAtUtc)
            .ThenBy(l => l.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StayListing>> ListByHostAsync(Guid territoryId, Guid hostUserId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.StayListings
            .AsNoTracking()
            .Where(l => l.TerritoryId == territoryId && l.HostUserId == hostUserId)
            .OrderByDescending(l => l.CreatedAtUtc)
            .ThenBy(l => l.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<StayBookedRange>> ListBookedAsync(Guid listingId, DateOnly fromDate, CancellationToken cancellationToken)
    {
        var rows = await _dbContext.StayRequests
            .AsNoTracking()
            .Where(r => r.ListingId == listingId && r.Status == StayRequestStatus.Accepted && r.CheckOut > fromDate)
            .OrderBy(r => r.CheckIn)
            .Select(r => new { r.CheckIn, r.CheckOut })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new StayBookedRange(r.CheckIn, r.CheckOut)).ToList();
    }

    public async Task<StayRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.StayRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<StayRequest>> ListRequestsAsync(
        Guid territoryId,
        Guid userId,
        bool asHost,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.StayRequests.AsNoTracking().Where(r => r.TerritoryId == territoryId);
        query = asHost ? query.Where(r => r.HostUserId == userId) : query.Where(r => r.GuestUserId == userId);
        var records = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ThenBy(r => r.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task<StayChange> TryCreateRequestAsync(
        StayRequest request,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            var status = await LockListingAsync(request.ListingId, cancellationToken);
            if (status != StayListingStatus.Active)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            if (await TakenAsync(request.ListingId, request.CheckIn, request.CheckOut, null, cancellationToken))
            {
                return new StayChange(StayChangeOutcome.DatesTaken, null);
            }

            // O índice único parcial (ListingId, GuestUserId) WHERE Status = Pending é a garantia final.
            var inserted = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO stay_requests ("Id", "ListingId", "TerritoryId", "HostUserId", "GuestUserId", "CheckIn", "CheckOut",
                    "Guests", "Message", "NightlyPriceCents", "CleaningFeeCents", "Status", "CreatedAtUtc", "UpdatedAtUtc")
                VALUES ({request.Id}, {request.ListingId}, {request.TerritoryId}, {request.HostUserId}, {request.GuestUserId},
                    {request.CheckIn}, {request.CheckOut}, {request.Guests}, {request.Message}, {request.NightlyPriceCents},
                    {request.CleaningFeeCents}, {(int)request.Status}, {request.CreatedAtUtc}, {request.UpdatedAtUtc})
                ON CONFLICT DO NOTHING
                """,
                cancellationToken);
            if (inserted == 0)
            {
                return new StayChange(StayChangeOutcome.AlreadyPending, null);
            }

            await EnqueueAsync(buildNotification(request), cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);

    public Task<StayChange> TryMoveRequestAsync(
        Guid requestId,
        StayRequestStatus from,
        StayRequestStatus to,
        DateTime nowUtc,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            var current = await GetRequestAsync(requestId, cancellationToken);
            if (current is null)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            // Trava a hospedagem: dois aceites das mesmas noites nunca passam juntos.
            await LockListingAsync(current.ListingId, cancellationToken);
            if (to == StayRequestStatus.Accepted &&
                await TakenAsync(current.ListingId, current.CheckIn, current.CheckOut, current.Id, cancellationToken))
            {
                return new StayChange(StayChangeOutcome.DatesTaken, null);
            }

            var changed = await _dbContext.StayRequests
                .Where(r => r.Id == requestId && r.Status == from)
                .ExecuteUpdateAsync(
                    set => set.SetProperty(r => r.Status, to).SetProperty(r => r.UpdatedAtUtc, nowUtc),
                    cancellationToken);
            if (changed == 0)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            current.TryMove(from, to, nowUtc);
            await EnqueueAsync(buildNotification(current), cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);

    public Task<StayChange> TryCheckInAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            var changed = await _dbContext.StayRequests
                .Where(r => r.Id == requestId && r.Status == StayRequestStatus.Accepted && r.CheckedInAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.CheckedInAtUtc, nowUtc).SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken);
            return await AfterStampAsync(changed, requestId, buildNotification, cancellationToken);
        }, cancellationToken);

    public Task<StayChange> TryCheckOutAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            var changed = await _dbContext.StayRequests
                .Where(r => r.Id == requestId && r.Status == StayRequestStatus.Accepted && r.CheckedInAtUtc != null && r.CheckedOutAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.CheckedOutAtUtc, nowUtc).SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken);
            return await AfterStampAsync(changed, requestId, buildNotification, cancellationToken);
        }, cancellationToken);

    private async Task<StayChange> AfterStampAsync(int changed, Guid requestId, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken)
    {
        if (changed == 0)
        {
            return new StayChange(StayChangeOutcome.NotAllowed, null);
        }

        var request = await GetRequestAsync(requestId, cancellationToken);
        await EnqueueAsync(buildNotification(request!), cancellationToken);
        return new StayChange(StayChangeOutcome.Done, null);
    }

    /// <summary>Roda numa transação própria (ou na já aberta) e só confirma quando o desfecho é Done.</summary>
    private async Task<StayChange> InTransactionAsync(Func<Task<StayChange>> work, CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            var change = await work();
            if (change.Outcome == StayChangeOutcome.Done)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return change;
        });
    }

    private async Task<StayListingStatus?> LockListingAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var rows = await _dbContext.Database
            .SqlQuery<int>($"""SELECT l."Status" AS "Value" FROM stay_listings l WHERE l."Id" = {listingId} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        return rows.Count == 0 ? null : (StayListingStatus)rows[0];
    }

    private Task<bool> TakenAsync(Guid listingId, DateOnly checkIn, DateOnly checkOut, Guid? exceptId, CancellationToken cancellationToken) =>
        _dbContext.StayRequests.AnyAsync(
            r => r.ListingId == listingId && r.Id != exceptId && r.Status == StayRequestStatus.Accepted &&
                 r.CheckIn < checkOut && checkIn < r.CheckOut,
            cancellationToken);

    private async Task EnqueueAsync(OutboxMessage? message, CancellationToken cancellationToken)
    {
        if (message is null)
        {
            return;
        }

        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO outbox_messages ("Id", "Type", "PayloadJson", "OccurredAtUtc", "Attempts")
            VALUES ({message.Id}, {message.Type}, CAST({message.PayloadJson} AS jsonb), {message.OccurredAtUtc}, 0)
            """,
            cancellationToken);
    }
}
