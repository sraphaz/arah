using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Implementação Postgres de IStayRepository usando SharedDbContext. Pedir, aceitar, recusar,
/// cancelar e bloquear datas rodam numa transação própria que trava a hospedagem (SELECT ... FOR UPDATE), confere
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

    public async Task<bool> TrySetLocationAsync(
        Guid listingId, StayLocation? location, DateTime seenUpdatedAtUtc, DateTime nowUtc, CancellationToken cancellationToken) =>
        await WriteLocationAsync(
            _dbContext.StayListings.Where(l => l.Id == listingId && l.UpdatedAtUtc == seenUpdatedAtUtc), location, nowUtc, cancellationToken) == 1;

    public Task ClearLocationAsync(Guid listingId, DateTime nowUtc, CancellationToken cancellationToken) =>
        WriteLocationAsync(_dbContext.StayListings.Where(l => l.Id == listingId), null, nowUtc, cancellationToken);

    private static Task<int> WriteLocationAsync(
        IQueryable<StayListingRecord> listing, StayLocation? location, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var (latitude, longitude, radius) = (location?.Latitude, location?.Longitude, location?.RadiusMeters);
        var (regionLatitude, regionLongitude) = (location?.RegionLatitude, location?.RegionLongitude);
        return listing.ExecuteUpdateAsync(
            set => set
                .SetProperty(l => l.Latitude, latitude)
                .SetProperty(l => l.Longitude, longitude)
                .SetProperty(l => l.RegionRadiusMeters, radius)
                .SetProperty(l => l.RegionLatitude, regionLatitude)
                .SetProperty(l => l.RegionLongitude, regionLongitude)
                .SetProperty(l => l.UpdatedAtUtc, nowUtc),
            cancellationToken);
    }

    public async Task<StayListing?> UpdateListingAsync(Guid listingId, Action<StayListing> edit, CancellationToken cancellationToken)
    {
        StayListing? edited = null;
        await InTransactionAsync(ListingRow(listingId), async () =>
        {
            edited = await GetListingAsync(listingId, cancellationToken);
            if (edited is null)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            edit(edited);
            var record = edited.ToRecord();
            await _dbContext.StayListings.Where(l => l.Id == listingId).ExecuteUpdateAsync(
                set => set
                    .SetProperty(l => l.Title, record.Title)
                    .SetProperty(l => l.Description, record.Description)
                    .SetProperty(l => l.Kind, record.Kind)
                    .SetProperty(l => l.MaxGuests, record.MaxGuests)
                    .SetProperty(l => l.NightlyPriceCents, record.NightlyPriceCents)
                    .SetProperty(l => l.MinNights, record.MinNights)
                    .SetProperty(l => l.HouseRules, record.HouseRules)
                    .SetProperty(l => l.CleaningFeeCents, record.CleaningFeeCents)
                    .SetProperty(l => l.InstantBook, record.InstantBook)
                    .SetProperty(l => l.CheckInInstructions, record.CheckInInstructions)
                    .SetProperty(l => l.Amenities, record.Amenities)
                    .SetProperty(l => l.WeekNightlyPriceCents, record.WeekNightlyPriceCents)
                    .SetProperty(l => l.MonthNightlyPriceCents, record.MonthNightlyPriceCents)
                    .SetProperty(l => l.InstantMaxNights, record.InstantMaxNights)
                    .SetProperty(l => l.InstantMinNoticeDays, record.InstantMinNoticeDays)
                    .SetProperty(l => l.InstantVerifiedGuestsOnly, record.InstantVerifiedGuestsOnly)
                    .SetProperty(l => l.Status, record.Status)
                    .SetProperty(l => l.UpdatedAtUtc, record.UpdatedAtUtc),
                cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);
        return edited;
    }

    public async Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedHostIds,
        int skip,
        int take,
        CancellationToken cancellationToken,
        StaySearch? search = null)
    {
        var excluded = excludedHostIds.ToList();
        var query = _dbContext.StayListings
            .AsNoTracking()
            .Where(l => l.TerritoryId == territoryId && l.Status == StayListingStatus.Active && !excluded.Contains(l.HostUserId));
        if (search?.Area is { } area)
        {
            query = query.Where(l =>
                l.RegionLatitude >= area.South && l.RegionLatitude <= area.North &&
                l.RegionLongitude >= area.West && l.RegionLongitude <= area.East);
        }

        if (search?.Guests is { } guests)
        {
            query = query.Where(l => l.MaxGuests >= guests);
        }

        if (search is { Amenities: not StayAmenities.None })
        {
            var wanted = (int)search.Amenities;
            query = query.Where(l => (l.Amenities & wanted) == wanted);
        }

        if (search is { CheckIn: { } from, CheckOut: { } to })
        {
            var nights = search.Nights;
            query = query.Where(l =>
                l.MinNights <= nights &&
                !_dbContext.StayRequests.Any(r =>
                    r.ListingId == l.Id && r.Status == StayRequestStatus.Accepted && r.CheckIn < to && from < r.CheckOut) &&
                !_dbContext.StayBlocks.Any(b => b.ListingId == l.Id && b.From < to && from < b.To));
        }

        var records = await query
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

    public async Task<IReadOnlyList<StayBlock>> ListBlocksAsync(Guid listingId, DateOnly? fromDate, CancellationToken cancellationToken)
    {
        var query = _dbContext.StayBlocks.AsNoTracking().Where(b => b.ListingId == listingId);
        if (fromDate is not null)
        {
            query = query.Where(b => b.To > fromDate.Value);
        }

        var records = await query.OrderBy(b => b.From).ToListAsync(cancellationToken);
        return records.Select(b => b.ToDomain()).ToList();
    }

    public async Task<StayChangeOutcome> TryBlockAsync(StayBlock block, CancellationToken cancellationToken)
    {
        var change = await InTransactionAsync(ListingRow(block.ListingId), async () =>
        {
            if (await ListingStatusAsync(block.ListingId, cancellationToken) is null)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            if (await HasStayAsync(block.ListingId, block.From, block.To, null, cancellationToken))
            {
                return new StayChange(StayChangeOutcome.DatesTaken, null);
            }

            var overlapping = Overlapping(block.ListingId, block.From, block.To);
            var records = await overlapping.AsNoTracking().ToListAsync(cancellationToken);
            await overlapping.ExecuteDeleteAsync(cancellationToken);
            var merged = block.Merge(records.Select(b => b.ToDomain()).ToList());
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO stay_blocks ("Id", "ListingId", "From", "To", "CreatedAtUtc")
                VALUES ({merged.Id}, {merged.ListingId}, {merged.From}, {merged.To}, {merged.CreatedAtUtc})
                """,
                cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);
        return change.Outcome;
    }

    public async Task<StayChangeOutcome> TryUnblockAsync(Guid listingId, Guid blockId, CancellationToken cancellationToken)
    {
        // Travada também aqui: liberar no meio de um bloqueio que junta períodos não se perde.
        var change = await InTransactionAsync(ListingRow(listingId), async () =>
        {
            var removed = await _dbContext.StayBlocks
                .Where(b => b.Id == blockId && b.ListingId == listingId)
                .ExecuteDeleteAsync(cancellationToken);
            return new StayChange(removed == 0 ? StayChangeOutcome.NotAllowed : StayChangeOutcome.Done, null);
        }, cancellationToken);
        return change.Outcome;
    }

    public Task ClearBlocksAsync(Guid listingId, CancellationToken cancellationToken) =>
        // Com a hospedagem travada, um bloqueio em andamento termina antes e sai junto.
        InTransactionAsync(ListingRow(listingId), async () =>
        {
            await _dbContext.StayBlocks.Where(b => b.ListingId == listingId).ExecuteDeleteAsync(cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);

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

    public async Task<IReadOnlyList<StayRequest>> ListHostAcceptedAsync(
        Guid territoryId, Guid hostUserId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var records = await _dbContext.StayRequests.AsNoTracking()
            .Where(r => r.TerritoryId == territoryId && r.HostUserId == hostUserId &&
                        r.Status == StayRequestStatus.Accepted && r.CheckIn < to && r.CheckOut > from)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task<int> CountHostPendingAsync(Guid territoryId, Guid hostUserId, DateOnly fromDate, CancellationToken cancellationToken) =>
        _dbContext.StayRequests.CountAsync(
            r => r.TerritoryId == territoryId && r.HostUserId == hostUserId &&
                 r.Status == StayRequestStatus.Pending && r.CheckIn >= fromDate,
            cancellationToken);

    public Task<StayChange> TryCreateRequestAsync(
        StayRequest request,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken,
        Func<StayListing, bool>? booksInstantly = null) =>
        InTransactionAsync(ListingRow(request.ListingId), async () =>
        {
            var listing = await GetListingAsync(request.ListingId, cancellationToken);
            if (listing is not { Status: StayListingStatus.Active })
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

            if (await TakenAsync(request.ListingId, request.CheckIn, request.CheckOut, null, cancellationToken))
            {
                return new StayChange(StayChangeOutcome.DatesTaken, null);
            }

            var created = booksInstantly?.Invoke(listing) == true ? request.AsAccepted() : request;

            // O índice único parcial (ListingId, GuestUserId) WHERE Status = Pending é a garantia final.
            var inserted = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO stay_requests ("Id", "ListingId", "TerritoryId", "HostUserId", "GuestUserId", "CheckIn", "CheckOut",
                    "Guests", "Message", "NightlyPriceCents", "CleaningFeeCents", "Status", "CreatedAtUtc", "UpdatedAtUtc")
                VALUES ({request.Id}, {request.ListingId}, {request.TerritoryId}, {request.HostUserId}, {request.GuestUserId},
                    {request.CheckIn}, {request.CheckOut}, {request.Guests}, {request.Message}, {request.NightlyPriceCents},
                    {request.CleaningFeeCents}, {(int)created.Status}, {request.CreatedAtUtc}, {request.UpdatedAtUtc})
                ON CONFLICT DO NOTHING
                """,
                cancellationToken);
            if (inserted == 0)
            {
                return new StayChange(StayChangeOutcome.AlreadyPending, null);
            }

            await EnqueueAsync(buildNotification(created), cancellationToken);
            return new StayChange(StayChangeOutcome.Done, null);
        }, cancellationToken);

    public Task<StayChange> TryMoveRequestAsync(
        Guid requestId,
        StayRequestStatus from,
        StayRequestStatus to,
        DateTime nowUtc,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken) =>
        // Trava a hospedagem: dois aceites das mesmas noites nunca passam juntos.
        InTransactionAsync(ListingRowOf(requestId), async () =>
        {
            var current = await GetRequestAsync(requestId, cancellationToken);
            if (current is null)
            {
                return new StayChange(StayChangeOutcome.NotAllowed, null);
            }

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
        InTransactionAsync(RequestRow(requestId), async () =>
        {
            var changed = await _dbContext.StayRequests
                .Where(r => r.Id == requestId && r.Status == StayRequestStatus.Accepted && r.CheckedInAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.CheckedInAtUtc, nowUtc).SetProperty(r => r.UpdatedAtUtc, nowUtc), cancellationToken);
            return await AfterStampAsync(changed, requestId, buildNotification, cancellationToken);
        }, cancellationToken);

    public Task<StayChange> TryCheckOutAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken) =>
        InTransactionAsync(RequestRow(requestId), async () =>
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

    /// <summary>
    /// Roda numa transação própria (ou na já aberta), com <paramref name="rowToLock"/> travada, e só confirma
    /// quando o desfecho é Done.
    /// </summary>
    private async Task<StayChange> InTransactionAsync(
        FormattableString rowToLock,
        Func<Task<StayChange>> work,
        CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(rowToLock, cancellationToken);
            return await work();
        }

        (long Transaction, StayChange Change)? sent = null;
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            // Antes de conferir a tentativa anterior: se ela ainda estiver confirmando, a trava espera o fim.
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(rowToLock, cancellationToken);

            // A tentativa anterior gravou e só a resposta do COMMIT se perdeu: vale o que ela fez. Refazer veria a
            // própria reserva como data ocupada, ou bloquearia de novo o que já foi liberado.
            if (sent is { } previous && await WasCommittedAsync(previous.Transaction, cancellationToken))
            {
                return previous.Change;
            }

            var change = await work();
            if (change.Outcome == StayChangeOutcome.Done)
            {
                sent = (await CurrentTransactionAsync(cancellationToken), change);
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return change;
        });
    }

    private Task<long> CurrentTransactionAsync(CancellationToken cancellationToken) =>
        _dbContext.Database.SqlQuery<long>($"""SELECT txid_current() AS "Value" """).SingleAsync(cancellationToken);

    private Task<bool> WasCommittedAsync(long transaction, CancellationToken cancellationToken) =>
        _dbContext.Database
            .SqlQuery<bool>($"""SELECT COALESCE(txid_status({transaction}), '') = 'committed' AS "Value" """)
            .SingleAsync(cancellationToken);

    private static FormattableString ListingRow(Guid listingId) =>
        $"""SELECT 1 FROM stay_listings WHERE "Id" = {listingId} FOR UPDATE""";

    private static FormattableString ListingRowOf(Guid requestId) =>
        $"""SELECT 1 FROM stay_listings WHERE "Id" = (SELECT "ListingId" FROM stay_requests WHERE "Id" = {requestId}) FOR UPDATE""";

    private static FormattableString RequestRow(Guid requestId) =>
        $"""SELECT 1 FROM stay_requests WHERE "Id" = {requestId} FOR UPDATE""";

    private Task<StayListingStatus?> ListingStatusAsync(Guid listingId, CancellationToken cancellationToken) =>
        _dbContext.StayListings
            .Where(l => l.Id == listingId)
            .Select(l => (StayListingStatus?)l.Status)
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<bool> TakenAsync(Guid listingId, DateOnly checkIn, DateOnly checkOut, Guid? exceptId, CancellationToken cancellationToken) =>
        await HasStayAsync(listingId, checkIn, checkOut, exceptId, cancellationToken) ||
        await Overlapping(listingId, checkIn, checkOut).AnyAsync(cancellationToken);

    private IQueryable<StayBlockRecord> Overlapping(Guid listingId, DateOnly from, DateOnly to) =>
        _dbContext.StayBlocks.Where(b => b.ListingId == listingId && b.From < to && from < b.To);

    private Task<bool> HasStayAsync(Guid listingId, DateOnly checkIn, DateOnly checkOut, Guid? exceptId, CancellationToken cancellationToken) =>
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
