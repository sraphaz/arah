using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Wellness;
using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Bem-estar no Postgres. Cadastros gravam no commit da unidade de trabalho. Guardar vaga, confirmar
/// pagamento e cancelar rodam numa transação própria que trava o horário (SELECT ... FOR UPDATE), confere
/// as vagas e grava o aviso no outbox junto.
/// </summary>
public sealed class PostgresWellnessRepository : IWellnessRepository
{
    private const int AwaitingPayment = (int)WellnessBookingStatus.AwaitingPayment;
    private const int Confirmed = (int)WellnessBookingStatus.Confirmed;
    private const int Cancelled = (int)WellnessBookingStatus.Cancelled;
    private const int Scheduled = (int)WellnessSessionStatus.Scheduled;

    private readonly ArahDbContext _db;

    public PostgresWellnessRepository(ArahDbContext db) => _db = db;

    public Task AddSpaceAsync(WellnessSpace space, CancellationToken cancellationToken)
    {
        var record = new WellnessSpaceRecord();
        space.CopyTo(record);
        _db.WellnessSpaces.Add(record);
        return Task.CompletedTask;
    }

    public async Task<WellnessSpace?> GetSpaceAsync(Guid spaceId, CancellationToken cancellationToken) =>
        (await _db.WellnessSpaces.AsNoTracking().FirstOrDefaultAsync(s => s.Id == spaceId, cancellationToken))?.ToDomain();

    public async Task UpdateSpaceAsync(WellnessSpace space, CancellationToken cancellationToken)
    {
        var record = await _db.WellnessSpaces.FirstOrDefaultAsync(s => s.Id == space.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Wellness space {space.Id} not found.");
        space.CopyTo(record);
    }

    public async Task<IReadOnlyList<WellnessSpace>> ListSpacesByIdsAsync(IReadOnlyCollection<Guid> spaceIds, CancellationToken cancellationToken)
    {
        if (spaceIds.Count == 0) return Array.Empty<WellnessSpace>();
        var rows = await _db.WellnessSpaces.AsNoTracking().Where(s => spaceIds.Contains(s.Id)).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<WellnessSpace>> ListSpacesAsync(Guid territoryId, Guid? ownerUserId, int skip, int take, CancellationToken cancellationToken)
    {
        var active = (int)WellnessListingStatus.Active;
        var query = _db.WellnessSpaces.AsNoTracking().Where(s => s.TerritoryId == territoryId);
        query = ownerUserId is null ? query.Where(s => s.Status == active) : query.Where(s => s.OwnerUserId == ownerUserId);
        var rows = await query.OrderBy(s => s.Name).ThenBy(s => s.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public Task AddOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken)
    {
        var record = new WellnessOfferingRecord();
        offering.CopyTo(record);
        _db.WellnessOfferings.Add(record);
        return Task.CompletedTask;
    }

    public async Task<WellnessOffering?> GetOfferingAsync(Guid offeringId, CancellationToken cancellationToken) =>
        (await _db.WellnessOfferings.AsNoTracking().FirstOrDefaultAsync(o => o.Id == offeringId, cancellationToken))?.ToDomain();

    public async Task UpdateOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken)
    {
        var record = await _db.WellnessOfferings.FirstOrDefaultAsync(o => o.Id == offering.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Wellness offering {offering.Id} not found.");
        offering.CopyTo(record);
    }

    public async Task<IReadOnlyList<WellnessOffering>> ListOfferingsByIdsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken cancellationToken)
    {
        if (offeringIds.Count == 0) return Array.Empty<WellnessOffering>();
        var rows = await _db.WellnessOfferings.AsNoTracking().Where(o => offeringIds.Contains(o.Id)).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<WellnessOffering>> ListOfferingsAsync(
        Guid territoryId, Guid? providerUserId, Guid? spaceId, string? category, IReadOnlyCollection<Guid> excludedProviderIds,
        int skip, int take, CancellationToken cancellationToken)
    {
        var active = (int)WellnessListingStatus.Active;
        var query = _db.WellnessOfferings.AsNoTracking().Where(o => o.TerritoryId == territoryId);
        query = providerUserId is null
            ? query.Where(o => o.Status == active && !excludedProviderIds.Contains(o.ProviderUserId))
            : query.Where(o => o.ProviderUserId == providerUserId);
        if (spaceId is not null)
        {
            // Para quem não é o profissional, só os serviços que o espaço recebe (aprovados ou do próprio espaço).
            var notNeeded = (int)WellnessSpaceApproval.NotNeeded;
            var approved = (int)WellnessSpaceApproval.Approved;
            query = providerUserId is null
                ? query.Where(o => o.SpaceId == spaceId && (o.SpaceApproval == notNeeded || o.SpaceApproval == approved))
                : query.Where(o => o.SpaceId == spaceId);
        }
        if (category is not null)
        {
            var lowered = category.ToLower();
            query = query.Where(o => o.Category.ToLower() == lowered);
        }

        var rows = await query.OrderByDescending(o => o.CreatedAtUtc).ThenBy(o => o.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<bool> TryAddSessionAsync(WellnessSession session, CancellationToken cancellationToken) =>
        await InTransactionAsync(async () =>
        {
            // Trava por profissional (até o fim da transação): dois horários do mesmo profissional nunca são
            // conferidos e gravados ao mesmo tempo.
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtext({"wellness-provider:" + session.ProviderUserId}))", cancellationToken);
            // O serviço precisa estar no ar agora, com a linha travada para leitura: a exclusão da conta (que pausa o
            // serviço) espera este horário entrar, e então o encontra ao cancelar; ou chega antes, e ele não entra.
            var offeringStatus = await _db.Database
                .SqlQuery<int>($"""SELECT o."Status" AS "Value" FROM wellness_offerings o WHERE o."Id" = {session.OfferingId} FOR SHARE""")
                .ToListAsync(cancellationToken);
            if (offeringStatus.Count == 0 || offeringStatus[0] != (int)WellnessListingStatus.Active) return WellnessSpotOutcome.NotAllowed;
            var overlaps = await _db.WellnessSessions.AnyAsync(
                s => s.ProviderUserId == session.ProviderUserId && s.Status == Scheduled &&
                     s.StartsAtUtc < session.EndsAtUtc && session.StartsAtUtc < s.EndsAtUtc,
                cancellationToken);
            if (overlaps) return WellnessSpotOutcome.NotAllowed;
            _db.WellnessSessions.Add(session.ToRecord());
            await _db.SaveChangesAsync(cancellationToken);
            return WellnessSpotOutcome.Done;
        }, cancellationToken) == WellnessSpotOutcome.Done;

    public async Task<WellnessSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        (await _db.WellnessSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken))?.ToDomain();

    public async Task<IReadOnlyList<WellnessSession>> ListSessionsByIdsAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken)
    {
        if (sessionIds.Count == 0) return Array.Empty<WellnessSession>();
        var rows = await _db.WellnessSessions.AsNoTracking().Where(s => sessionIds.Contains(s.Id)).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<WellnessSession>> ListSessionsAsync(WellnessSessionQuery q, CancellationToken cancellationToken)
    {
        var query = _db.WellnessSessions.AsNoTracking()
            .Where(s => s.TerritoryId == q.TerritoryId && s.StartsAtUtc >= q.FromUtc && s.StartsAtUtc < q.ToUtc);
        if (q.OfferingId is not null) query = query.Where(s => s.OfferingId == q.OfferingId);
        if (q.SpaceId is not null) query = query.Where(s => s.SpaceId == q.SpaceId);
        if (q.ProviderUserId is not null) query = query.Where(s => s.ProviderUserId == q.ProviderUserId);
        if (!q.IncludeCancelled) query = query.Where(s => s.Status == Scheduled);
        var rows = await query.OrderBy(s => s.StartsAtUtc).ThenBy(s => s.Id).Take(q.Take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountTakenAsync(IReadOnlyCollection<Guid> sessionIds, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (sessionIds.Count == 0) return new Dictionary<Guid, int>();
        var rows = await HoldingSpot(nowUtc)
            .Where(b => sessionIds.Contains(b.SessionId))
            .GroupBy(b => b.SessionId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => r.Count);
    }

    public async Task<WellnessBooking?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken) =>
        (await _db.WellnessBookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken))?.ToDomain();

    public async Task<IReadOnlyList<WellnessBooking>> ListBookingsByUserAsync(
        Guid territoryId, Guid userId, bool past, DateTime nowUtc, int skip, int take, CancellationToken cancellationToken)
    {
        var joined = from b in _db.WellnessBookings.AsNoTracking()
                     join s in _db.WellnessSessions.AsNoTracking() on b.SessionId equals s.Id
                     where b.TerritoryId == territoryId && b.UserId == userId
                     select new { Booking = b, s.StartsAtUtc };
        joined = past ? joined.Where(x => x.StartsAtUtc < nowUtc) : joined.Where(x => x.StartsAtUtc >= nowUtc);
        var ordered = past
            ? joined.OrderByDescending(x => x.StartsAtUtc).ThenBy(x => x.Booking.Id)
            : joined.OrderBy(x => x.StartsAtUtc).ThenBy(x => x.Booking.Id);
        var rows = await ordered.Skip(skip).Take(take).Select(x => x.Booking).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<WellnessBooking>> ListBookingsBySessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var rows = await _db.WellnessBookings.AsNoTracking().Where(b => b.SessionId == sessionId)
            .OrderBy(b => b.CreatedAtUtc).ThenBy(b => b.Id).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    private IQueryable<WellnessBookingRecord> Earnings(Guid territoryId, Guid providerUserId)
    {
        var inApp = (int)WellnessPaymentMode.InApp;
        return _db.WellnessBookings.AsNoTracking()
            .Where(b => b.TerritoryId == territoryId && b.ProviderUserId == providerUserId && b.PaymentMode == inApp &&
                        b.PaidAtUtc != null && b.RefundCents == 0);
    }

    public async Task<IReadOnlyList<WellnessBooking>> ListEarningsAsync(Guid territoryId, Guid providerUserId, int skip, int take, CancellationToken cancellationToken)
    {
        var rows = await Earnings(territoryId, providerUserId)
            .OrderByDescending(b => b.PaidAtUtc).ThenBy(b => b.Id)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<(long Available, long Scheduled, long Fees)> SumEarningsAsync(Guid territoryId, Guid providerUserId, DateTime releasedIfEndedBeforeUtc, CancellationToken cancellationToken)
    {
        // Somas no banco sobre tudo (sem teto de página).
        var rows = from b in Earnings(territoryId, providerUserId)
                   join s in _db.WellnessSessions.AsNoTracking() on b.SessionId equals s.Id
                   select new { Net = b.PriceCents - b.PlatformFeeCents, Fee = b.PlatformFeeCents, s.EndsAtUtc };
        var available = await rows.Where(x => x.EndsAtUtc <= releasedIfEndedBeforeUtc).SumAsync(x => (long?)x.Net, cancellationToken) ?? 0;
        var scheduled = await rows.Where(x => x.EndsAtUtc > releasedIfEndedBeforeUtc).SumAsync(x => (long?)x.Net, cancellationToken) ?? 0;
        var fees = await rows.SumAsync(x => (long?)x.Fee, cancellationToken) ?? 0;
        return (available, scheduled, fees);
    }

    public Task<WellnessSpotOutcome> TryReserveAsync(WellnessBooking booking, int capacity, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            if (await LockSessionAsync(booking.SessionId, cancellationToken) != Scheduled) return WellnessSpotOutcome.NotAllowed;

            // Pix vencido da mesma pessoa: libera antes (o índice único só aceita uma vaga ativa por pessoa).
            await _db.WellnessBookings
                .Where(b => b.SessionId == booking.SessionId && b.UserId == booking.UserId && b.Status == AwaitingPayment &&
                            (b.HoldExpiresAtUtc == null || b.HoldExpiresAtUtc <= nowUtc))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(b => b.Status, Cancelled)
                    .SetProperty(b => b.CancelledAtUtc, nowUtc)
                    .SetProperty(b => b.UpdatedAtUtc, nowUtc), cancellationToken);

            var active = await HoldingSpot(nowUtc).Where(b => b.SessionId == booking.SessionId).Select(b => b.UserId).ToListAsync(cancellationToken);
            if (active.Contains(booking.UserId)) return WellnessSpotOutcome.AlreadyBooked;
            if (active.Count >= capacity) return WellnessSpotOutcome.Full;

            var record = new WellnessBookingRecord();
            booking.CopyTo(record);
            _db.WellnessBookings.Add(record);
            await _db.SaveChangesAsync(cancellationToken);
            await EnqueueAsync(notification, cancellationToken);
            return WellnessSpotOutcome.Done;
        }, cancellationToken);

    public async Task AttachPaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime nowUtc, CancellationToken cancellationToken) =>
        await _db.WellnessBookings.Where(b => b.Id == bookingId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.GatewayPaymentId, gatewayPaymentId).SetProperty(b => b.UpdatedAtUtc, nowUtc), cancellationToken);

    public Task<WellnessSpotOutcome> TryConfirmAsync(Guid bookingId, int capacity, DateTime paidAtUtc, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            var current = await _db.WellnessBookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
            if (current is null) return WellnessSpotOutcome.NotAllowed;
            await LockSessionAsync(current.SessionId, cancellationToken);

            var others = await HoldingSpot(nowUtc).CountAsync(b => b.SessionId == current.SessionId && b.Id != bookingId, cancellationToken);
            if (others >= capacity) return WellnessSpotOutcome.Full;

            var changed = await _db.WellnessBookings
                .Where(b => b.Id == bookingId && b.Status == AwaitingPayment)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(b => b.Status, Confirmed)
                    .SetProperty(b => b.PaidAtUtc, paidAtUtc)
                    .SetProperty(b => b.UpdatedAtUtc, nowUtc), cancellationToken);
            if (changed == 0) return WellnessSpotOutcome.NotAllowed;

            await EnqueueAsync(notification, cancellationToken);
            return WellnessSpotOutcome.Done;
        }, cancellationToken);

    public async Task<bool> TryCancelBookingAsync(WellnessBooking cancelled, WellnessBookingStatus expectedStatus, IReadOnlyList<OutboxMessage> notifications, CancellationToken cancellationToken) =>
        await InTransactionAsync(async () =>
        {
            var changed = await CancelRowAsync(cancelled, (int)expectedStatus, cancellationToken);
            if (changed == 0) return WellnessSpotOutcome.NotAllowed;
            foreach (var message in notifications) await EnqueueAsync(message, cancellationToken);
            return WellnessSpotOutcome.Done;
        }, cancellationToken) == WellnessSpotOutcome.Done;

    public async Task<bool> TryCancelSessionAsync(
        WellnessSession session, IReadOnlyList<WellnessCancellation> cancellations, IReadOnlyList<OutboxMessage> notifications, CancellationToken cancellationToken) =>
        await InTransactionAsync(async () =>
        {
            if (await LockSessionAsync(session.Id, cancellationToken) != Scheduled) return WellnessSpotOutcome.NotAllowed;

            // Com o horário travado, ninguém confirma nem guarda vaga no meio. Só cancela vagas que continuam
            // como foram lidas (mesmo id e mesmo estado); uma que mudou derruba tudo e o serviço lê de novo.
            var current = await _db.WellnessBookings
                .Where(b => b.SessionId == session.Id && (b.Status == Confirmed || b.Status == AwaitingPayment))
                .Select(b => new { b.Id, b.Status }).ToListAsync(cancellationToken);
            var expected = cancellations.ToDictionary(c => c.Cancelled.Id, c => (int)c.ExpectedStatus);
            if (current.Count != expected.Count || current.Any(c => !expected.TryGetValue(c.Id, out var status) || status != c.Status))
                return WellnessSpotOutcome.NotAllowed;

            await _db.WellnessSessions.Where(s => s.Id == session.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, (int)session.Status).SetProperty(s => s.CancelledAtUtc, session.CancelledAtUtc), cancellationToken);
            foreach (var c in cancellations)
            {
                if (await CancelRowAsync(c.Cancelled, (int)c.ExpectedStatus, cancellationToken) == 0) return WellnessSpotOutcome.NotAllowed;
            }

            foreach (var message in notifications) await EnqueueAsync(message, cancellationToken);
            return WellnessSpotOutcome.Done;
        }, cancellationToken) == WellnessSpotOutcome.Done;

    public async Task<bool> TryRecordLatePaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime paidAtUtc, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var pending = (int)WellnessRefundStatus.Pending;
        var changed = await _db.WellnessBookings
            .Where(b => b.Id == bookingId && b.Status == Cancelled && b.PaidAtUtc == null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(b => b.GatewayPaymentId, gatewayPaymentId)
                .SetProperty(b => b.PaidAtUtc, paidAtUtc)
                .SetProperty(b => b.RefundCents, b => b.PriceCents)
                .SetProperty(b => b.RefundStatus, pending)
                .SetProperty(b => b.UpdatedAtUtc, nowUtc), cancellationToken);
        return changed == 1;
    }

    public async Task<IReadOnlyList<WellnessBooking>> ListPendingRefundsAsync(DateTime olderThanUtc, int take, CancellationToken cancellationToken)
    {
        var pending = (int)WellnessRefundStatus.Pending;
        var rows = await _db.WellnessBookings.AsNoTracking()
            .Where(b => b.RefundStatus == pending && b.UpdatedAtUtc <= olderThanUtc)
            .OrderBy(b => b.UpdatedAtUtc).ThenBy(b => b.Id)
            .Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task MarkRefundedAsync(Guid bookingId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var pending = (int)WellnessRefundStatus.Pending;
        await _db.WellnessBookings.Where(b => b.Id == bookingId && b.RefundStatus == pending)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.RefundStatus, (int)WellnessRefundStatus.Refunded).SetProperty(b => b.UpdatedAtUtc, nowUtc), cancellationToken);
    }

    private IQueryable<WellnessBookingRecord> HoldingSpot(DateTime nowUtc) =>
        _db.WellnessBookings.Where(b => b.Status == Confirmed || (b.Status == AwaitingPayment && b.HoldExpiresAtUtc != null && b.HoldExpiresAtUtc > nowUtc));

    private Task<int> CancelRowAsync(WellnessBooking b, int? expectedStatus, CancellationToken cancellationToken)
    {
        var query = _db.WellnessBookings.Where(r => r.Id == b.Id);
        query = expectedStatus is { } expected
            ? query.Where(r => r.Status == expected)
            : query.Where(r => r.Status == Confirmed || r.Status == AwaitingPayment);
        return query.ExecuteUpdateAsync(set => set
            .SetProperty(r => r.Status, (int)b.Status)
            .SetProperty(r => r.PaidAtUtc, b.PaidAtUtc)
            .SetProperty(r => r.CancelledAtUtc, b.CancelledAtUtc)
            .SetProperty(r => r.CancelledByUserId, b.CancelledByUserId)
            .SetProperty(r => r.RefundCents, b.RefundCents)
            .SetProperty(r => r.RefundStatus, (int)b.RefundStatus)
            .SetProperty(r => r.UpdatedAtUtc, b.UpdatedAtUtc), cancellationToken);
    }

    /// <summary>Roda numa transação própria (ou na já aberta) e só confirma quando o desfecho é Done.</summary>
    private async Task<WellnessSpotOutcome> InTransactionAsync(Func<Task<WellnessSpotOutcome>> work, CancellationToken cancellationToken)
    {
        if (_db.Database.CurrentTransaction is not null) return await work();

        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var outcome = await work();
                if (outcome == WellnessSpotOutcome.Done) await transaction.CommitAsync(cancellationToken);
                else await transaction.RollbackAsync(cancellationToken);
                return outcome;
            }
            catch (DbUpdateException)
            {
                // Índice único (uma vaga ativa por pessoa e horário) pegou uma corrida.
                await transaction.RollbackAsync(cancellationToken);
                _db.ChangeTracker.Clear();
                return WellnessSpotOutcome.AlreadyBooked;
            }
        });
    }

    private async Task<int?> LockSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var rows = await _db.Database
            .SqlQuery<int>($"""SELECT s."Status" AS "Value" FROM wellness_sessions s WHERE s."Id" = {sessionId} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    private async Task EnqueueAsync(OutboxMessage? message, CancellationToken cancellationToken)
    {
        if (message is null) return;
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO outbox_messages ("Id", "Type", "PayloadJson", "OccurredAtUtc", "Attempts")
            VALUES ({message.Id}, {message.Type}, CAST({message.PayloadJson} AS jsonb), {message.OccurredAtUtc}, 0)
            """,
            cancellationToken);
    }

    public async Task<IReadOnlyList<WellnessOffering>> ListPendingForSpaceAsync(Guid spaceId, int skip, int take, CancellationToken cancellationToken)
    {
        var rows = await PendingFor(spaceId)
            .OrderBy(o => o.UpdatedAtUtc).ThenBy(o => o.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public Task<int> CountPendingForSpaceAsync(Guid spaceId, CancellationToken cancellationToken) =>
        PendingFor(spaceId).CountAsync(cancellationToken);

    public async Task<bool> TryDecideSpaceRequestAsync(Guid offeringId, Guid spaceId, WellnessSpaceApproval decision, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var pending = (int)WellnessSpaceApproval.Pending;
        var value = (int)decision;
        var changed = await _db.WellnessOfferings
            .Where(o => o.Id == offeringId && o.SpaceId == spaceId && o.SpaceApproval == pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.SpaceApproval, value).SetProperty(o => o.UpdatedAtUtc, nowUtc), cancellationToken);
        return changed == 1;
    }

    private IQueryable<WellnessOfferingRecord> PendingFor(Guid spaceId)
    {
        var pending = (int)WellnessSpaceApproval.Pending;
        var active = (int)WellnessListingStatus.Active;
        return _db.WellnessOfferings.AsNoTracking().Where(o => o.SpaceId == spaceId && o.SpaceApproval == pending && o.Status == active);
    }

    public async Task<bool> TryAddReviewAsync(WellnessReview review, CancellationToken cancellationToken)
    {
        // Índice único em BookingId: a segunda avaliação do mesmo agendamento não entra.
        var changed = await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO wellness_reviews ("Id", "BookingId", "OfferingId", "TerritoryId", "ProviderUserId", "UserId", "Rating", "Comment", "CreatedAtUtc")
            VALUES ({review.Id}, {review.BookingId}, {review.OfferingId}, {review.TerritoryId}, {review.ProviderUserId}, {review.UserId}, {review.Rating}, {review.Comment}, {review.CreatedAtUtc})
            ON CONFLICT ("BookingId") DO NOTHING
            """,
            cancellationToken);
        return changed == 1;
    }

    public async Task<IReadOnlyList<WellnessReview>> ListReviewsAsync(Guid offeringId, IReadOnlyCollection<Guid> excludedUserIds, int skip, int take, CancellationToken cancellationToken)
    {
        var rows = await _db.WellnessReviews.AsNoTracking()
            .Where(r => r.OfferingId == offeringId && !excludedUserIds.Contains(r.UserId))
            .OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, (double Average, int Count)>> RatingsAsync(IReadOnlyCollection<Guid> offeringIds, IReadOnlyCollection<Guid> excludedUserIds, CancellationToken cancellationToken)
    {
        if (offeringIds.Count == 0) return new Dictionary<Guid, (double, int)>();
        var rows = await _db.WellnessReviews.AsNoTracking()
            .Where(r => offeringIds.Contains(r.OfferingId) && !excludedUserIds.Contains(r.UserId))
            .GroupBy(r => r.OfferingId)
            .Select(g => new { g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => (r.Average, r.Count));
    }

    public async Task<IReadOnlySet<Guid>> ReviewedBookingIdsAsync(IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken)
    {
        if (bookingIds.Count == 0) return new HashSet<Guid>();
        var ids = await _db.WellnessReviews.AsNoTracking().Where(r => bookingIds.Contains(r.BookingId)).Select(r => r.BookingId).ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public async Task<IReadOnlyList<WellnessBooking>> ListAllBookingsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var rows = await _db.WellnessBookings.AsNoTracking().Where(b => b.UserId == userId)
            .OrderBy(b => b.CreatedAtUtc).ThenBy(b => b.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<WellnessReview>> ListReviewsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var rows = await _db.WellnessReviews.AsNoTracking().Where(r => r.UserId == userId)
            .OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToDomain()).ToList();
    }

    public Task<int> DeleteReviewsByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.WellnessReviews.Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
