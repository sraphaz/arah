using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Wellness;

namespace Arah.Infrastructure.InMemory;

/// <summary>
/// Bem-estar em memória. Devolve cópias soltas: quem lê muda a própria cópia e só grava pelos métodos
/// do repositório (como no Postgres), e as trocas condicionais conferem o estado guardado.
/// </summary>
public sealed class InMemoryWellnessRepository : IWellnessRepository
{
    private readonly InMemoryDataStore _store;

    public InMemoryWellnessRepository(InMemoryDataStore store) => _store = store;

    private object Gate => _store.WellnessLock;

    private static WellnessSpace Copy(WellnessSpace s) => new(
        s.Id, s.TerritoryId, s.OwnerUserId, s.Name, s.Description, s.Address, s.Categories.ToList(), s.OpenToProviders, s.Status,
        s.CreatedAtUtc, s.UpdatedAtUtc);

    private static WellnessOffering Copy(WellnessOffering o) => new(
        o.Id, o.TerritoryId, o.ProviderUserId, o.SpaceId, o.Title, o.Category, o.Description, o.Format, o.DurationMinutes, o.Capacity,
        o.PriceCents, o.PaymentMode, o.Audience, o.CancellationHours, o.Status, o.CreatedAtUtc, o.UpdatedAtUtc, o.SpaceApproval);

    private static WellnessSession Copy(WellnessSession s) => new(
        s.Id, s.OfferingId, s.TerritoryId, s.ProviderUserId, s.SpaceId, s.StartsAtUtc, s.DurationMinutes, s.Capacity, s.Status,
        s.CreatedAtUtc, s.CancelledAtUtc);

    private static WellnessBooking Copy(WellnessBooking b) => new(
        b.Id, b.SessionId, b.OfferingId, b.TerritoryId, b.ProviderUserId, b.UserId, b.PriceCents, b.PlatformFeeCents, b.PaymentMode,
        b.Status, b.CancellationDeadlineUtc, b.HoldExpiresAtUtc, b.CreatedAtUtc, b.UpdatedAtUtc, b.GatewayPaymentId, b.PaidAtUtc,
        b.RefundStatus, b.RefundCents, b.CancelledAtUtc, b.CancelledByUserId);

    private static void Replace<T>(List<T> list, Func<T, bool> match, T value)
    {
        var index = list.FindIndex(x => match(x));
        if (index >= 0) list[index] = value;
    }

    public Task AddSpaceAsync(WellnessSpace space, CancellationToken cancellationToken)
    {
        lock (Gate) _store.WellnessSpaces.Add(Copy(space));
        return Task.CompletedTask;
    }

    public Task<WellnessSpace?> GetSpaceAsync(Guid spaceId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var found = _store.WellnessSpaces.FirstOrDefault(s => s.Id == spaceId);
            return Task.FromResult(found is null ? null : Copy(found));
        }
    }

    public Task UpdateSpaceAsync(WellnessSpace space, CancellationToken cancellationToken)
    {
        lock (Gate) Replace(_store.WellnessSpaces, s => s.Id == space.Id, Copy(space));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<WellnessSpace>> ListSpacesByIdsAsync(IReadOnlyCollection<Guid> spaceIds, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessSpace>>(_store.WellnessSpaces.Where(s => spaceIds.Contains(s.Id)).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<WellnessSpace>> ListSpacesAsync(Guid territoryId, Guid? ownerUserId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var rows = _store.WellnessSpaces
                .Where(s => s.TerritoryId == territoryId &&
                            (ownerUserId is null ? s.Status == WellnessListingStatus.Active : s.OwnerUserId == ownerUserId))
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(s => s.Id)
                .Skip(skip).Take(take).Select(Copy).ToList();
            return Task.FromResult<IReadOnlyList<WellnessSpace>>(rows);
        }
    }

    public Task AddOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken)
    {
        lock (Gate) _store.WellnessOfferings.Add(Copy(offering));
        return Task.CompletedTask;
    }

    public Task<WellnessOffering?> GetOfferingAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var found = _store.WellnessOfferings.FirstOrDefault(o => o.Id == offeringId);
            return Task.FromResult(found is null ? null : Copy(found));
        }
    }

    public Task UpdateOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken)
    {
        lock (Gate) Replace(_store.WellnessOfferings, o => o.Id == offering.Id, Copy(offering));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<WellnessOffering>> ListOfferingsByIdsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessOffering>>(_store.WellnessOfferings.Where(o => offeringIds.Contains(o.Id)).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<WellnessOffering>> ListOfferingsAsync(
        Guid territoryId, Guid? providerUserId, Guid? spaceId, string? category, IReadOnlyCollection<Guid> excludedProviderIds,
        int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var rows = _store.WellnessOfferings
                .Where(o => o.TerritoryId == territoryId &&
                            (providerUserId is null
                                ? o.Status == WellnessListingStatus.Active && !excludedProviderIds.Contains(o.ProviderUserId)
                                : o.ProviderUserId == providerUserId) &&
                            (spaceId is null || (o.SpaceId == spaceId && (providerUserId is not null || o.IsHostedBySpace))) &&
                            (category is null || string.Equals(o.Category, category, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(o => o.CreatedAtUtc)
                .ThenBy(o => o.Id)
                .Skip(skip).Take(take).Select(Copy).ToList();
            return Task.FromResult<IReadOnlyList<WellnessOffering>>(rows);
        }
    }

    public Task<bool> TryAddSessionAsync(WellnessSession session, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.WellnessOfferings.FirstOrDefault(o => o.Id == session.OfferingId)?.Status != WellnessListingStatus.Active)
                return Task.FromResult(false);
            if (_store.WellnessSessions.Any(s => s.ProviderUserId == session.ProviderUserId && s.Status == WellnessSessionStatus.Scheduled &&
                                                 s.Overlaps(session.StartsAtUtc, session.EndsAtUtc)))
                return Task.FromResult(false);
            _store.WellnessSessions.Add(Copy(session));
            return Task.FromResult(true);
        }
    }

    public Task<WellnessSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var found = _store.WellnessSessions.FirstOrDefault(s => s.Id == sessionId);
            return Task.FromResult(found is null ? null : Copy(found));
        }
    }

    public Task<IReadOnlyList<WellnessSession>> ListSessionsByIdsAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessSession>>(_store.WellnessSessions.Where(s => sessionIds.Contains(s.Id)).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<WellnessSession>> ListSessionsAsync(WellnessSessionQuery query, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var rows = _store.WellnessSessions
                .Where(s => s.TerritoryId == query.TerritoryId &&
                            (query.OfferingId is null || s.OfferingId == query.OfferingId) &&
                            (query.SpaceId is null || s.SpaceId == query.SpaceId) &&
                            (query.ProviderUserId is null || s.ProviderUserId == query.ProviderUserId) &&
                            s.StartsAtUtc >= query.FromUtc && s.StartsAtUtc < query.ToUtc &&
                            (query.IncludeCancelled || s.Status == WellnessSessionStatus.Scheduled))
                .OrderBy(s => s.StartsAtUtc).ThenBy(s => s.Id)
                .Take(query.Take).Select(Copy).ToList();
            return Task.FromResult<IReadOnlyList<WellnessSession>>(rows);
        }
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountTakenAsync(IReadOnlyCollection<Guid> sessionIds, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var counts = _store.WellnessBookings
                .Where(b => sessionIds.Contains(b.SessionId) && b.HoldsSpot(nowUtc))
                .GroupBy(b => b.SessionId)
                .ToDictionary(g => g.Key, g => g.Count());
            return Task.FromResult<IReadOnlyDictionary<Guid, int>>(counts);
        }
    }

    public Task<WellnessBooking?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var found = _store.WellnessBookings.FirstOrDefault(b => b.Id == bookingId);
            return Task.FromResult(found is null ? null : Copy(found));
        }
    }

    public Task<IReadOnlyList<WellnessBooking>> ListBookingsByUserAsync(
        Guid territoryId, Guid userId, bool past, DateTime nowUtc, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var starts = _store.WellnessSessions.ToDictionary(s => s.Id, s => s.StartsAtUtc);
            var mine = _store.WellnessBookings
                .Where(b => b.TerritoryId == territoryId && b.UserId == userId && starts.ContainsKey(b.SessionId))
                .Where(b => past ? starts[b.SessionId] < nowUtc : starts[b.SessionId] >= nowUtc);
            var ordered = past
                ? mine.OrderByDescending(b => starts[b.SessionId]).ThenBy(b => b.Id)
                : mine.OrderBy(b => starts[b.SessionId]).ThenBy(b => b.Id);
            return Task.FromResult<IReadOnlyList<WellnessBooking>>(ordered.Skip(skip).Take(take).Select(Copy).ToList());
        }
    }

    public Task<IReadOnlyList<WellnessBooking>> ListBookingsBySessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessBooking>>(_store.WellnessBookings
                .Where(b => b.SessionId == sessionId).OrderBy(b => b.CreatedAtUtc).ThenBy(b => b.Id).Select(Copy).ToList());
    }

    private IEnumerable<WellnessBooking> Earnings(Guid territoryId, Guid providerUserId) =>
        _store.WellnessBookings.Where(b => b.TerritoryId == territoryId && b.ProviderUserId == providerUserId &&
                                           b.PaymentMode == WellnessPaymentMode.InApp && b.PaidAtUtc != null && b.RefundCents == 0);

    public Task<IReadOnlyList<WellnessBooking>> ListEarningsAsync(Guid territoryId, Guid providerUserId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessBooking>>(Earnings(territoryId, providerUserId)
                .OrderByDescending(b => b.PaidAtUtc).ThenBy(b => b.Id)
                .Skip(skip).Take(take).Select(Copy).ToList());
    }

    public Task<(long Available, long Scheduled, long Fees)> SumEarningsAsync(Guid territoryId, Guid providerUserId, DateTime releasedIfEndedBeforeUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var ends = _store.WellnessSessions.ToDictionary(s => s.Id, s => s.EndsAtUtc);
            long available = 0, scheduled = 0, fees = 0;
            foreach (var b in Earnings(territoryId, providerUserId))
            {
                fees += b.PlatformFeeCents;
                if (ends.TryGetValue(b.SessionId, out var end) && end <= releasedIfEndedBeforeUtc) available += b.NetToProviderCents;
                else scheduled += b.NetToProviderCents;
            }

            return Task.FromResult((available, scheduled, fees));
        }
    }

    public Task<WellnessSpotOutcome> TryReserveAsync(WellnessBooking booking, int capacity, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var session = _store.WellnessSessions.FirstOrDefault(s => s.Id == booking.SessionId);
            if (session is null || session.Status != WellnessSessionStatus.Scheduled)
                return Task.FromResult(WellnessSpotOutcome.NotAllowed);

            // Pix vencido da mesma pessoa: libera antes de guardar a nova vaga.
            for (var i = 0; i < _store.WellnessBookings.Count; i++)
            {
                var old = _store.WellnessBookings[i];
                if (old.SessionId == booking.SessionId && old.UserId == booking.UserId &&
                    old.Status == WellnessBookingStatus.AwaitingPayment && !old.HoldsSpot(nowUtc))
                {
                    var expired = Copy(old);
                    expired.Cancel(null, 0, nowUtc);
                    _store.WellnessBookings[i] = expired;
                }
            }

            var active = _store.WellnessBookings.Where(b => b.SessionId == booking.SessionId && b.HoldsSpot(nowUtc)).ToList();
            if (active.Any(b => b.UserId == booking.UserId)) return Task.FromResult(WellnessSpotOutcome.AlreadyBooked);
            if (active.Count >= capacity) return Task.FromResult(WellnessSpotOutcome.Full);

            _store.WellnessBookings.Add(Copy(booking));
            if (notification is not null) _store.OutboxMessages.Add(notification);
            return Task.FromResult(WellnessSpotOutcome.Done);
        }
    }

    public Task AttachPaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessBookings.FindIndex(b => b.Id == bookingId);
            if (index >= 0)
            {
                var updated = Copy(_store.WellnessBookings[index]);
                updated.AttachPayment(gatewayPaymentId, nowUtc);
                _store.WellnessBookings[index] = updated;
            }
        }

        return Task.CompletedTask;
    }

    public Task<WellnessSpotOutcome> TryConfirmAsync(Guid bookingId, int capacity, DateTime paidAtUtc, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessBookings.FindIndex(b => b.Id == bookingId);
            if (index < 0 || _store.WellnessBookings[index].Status != WellnessBookingStatus.AwaitingPayment)
                return Task.FromResult(WellnessSpotOutcome.NotAllowed);

            var booking = _store.WellnessBookings[index];
            var others = _store.WellnessBookings.Count(b => b.SessionId == booking.SessionId && b.Id != booking.Id && b.HoldsSpot(nowUtc));
            if (others >= capacity) return Task.FromResult(WellnessSpotOutcome.Full);

            var confirmed = Copy(booking);
            confirmed.Confirm(paidAtUtc, nowUtc);
            _store.WellnessBookings[index] = confirmed;
            if (notification is not null) _store.OutboxMessages.Add(notification);
            return Task.FromResult(WellnessSpotOutcome.Done);
        }
    }

    public Task<bool> TryCancelBookingAsync(WellnessBooking cancelled, WellnessBookingStatus expectedStatus, IReadOnlyList<OutboxMessage> notifications, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessBookings.FindIndex(b => b.Id == cancelled.Id);
            if (index < 0 || _store.WellnessBookings[index].Status != expectedStatus) return Task.FromResult(false);
            _store.WellnessBookings[index] = Copy(cancelled);
            _store.OutboxMessages.AddRange(notifications);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryCancelSessionAsync(
        WellnessSession session, IReadOnlyList<WellnessCancellation> cancellations, IReadOnlyList<OutboxMessage> notifications, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessSessions.FindIndex(s => s.Id == session.Id);
            if (index < 0 || _store.WellnessSessions[index].Status != WellnessSessionStatus.Scheduled) return Task.FromResult(false);

            // Só cancela vagas que continuam como foram lidas (mesmo id e mesmo estado); uma que mudou derruba tudo.
            var expected = cancellations.ToDictionary(c => c.Cancelled.Id, c => c.ExpectedStatus);
            var current = _store.WellnessBookings
                .Where(b => b.SessionId == session.Id && b.Status is WellnessBookingStatus.Confirmed or WellnessBookingStatus.AwaitingPayment)
                .ToDictionary(b => b.Id, b => b.Status);
            if (current.Count != expected.Count || current.Any(c => !expected.TryGetValue(c.Key, out var status) || status != c.Value))
                return Task.FromResult(false);

            _store.WellnessSessions[index] = Copy(session);
            foreach (var c in cancellations)
                Replace(_store.WellnessBookings, b => b.Id == c.Cancelled.Id, Copy(c.Cancelled));
            _store.OutboxMessages.AddRange(notifications);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryRecordLatePaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime paidAtUtc, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessBookings.FindIndex(b => b.Id == bookingId);
            if (index < 0) return Task.FromResult(false);
            var old = _store.WellnessBookings[index];
            if (old.Status != WellnessBookingStatus.Cancelled || old.PaidAtUtc is not null) return Task.FromResult(false);
            _store.WellnessBookings[index] = new WellnessBooking(
                old.Id, old.SessionId, old.OfferingId, old.TerritoryId, old.ProviderUserId, old.UserId, old.PriceCents, old.PlatformFeeCents,
                old.PaymentMode, old.Status, old.CancellationDeadlineUtc, old.HoldExpiresAtUtc, old.CreatedAtUtc, nowUtc, gatewayPaymentId,
                paidAtUtc, WellnessRefundStatus.Pending, old.PriceCents, old.CancelledAtUtc, old.CancelledByUserId);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<WellnessBooking>> ListPendingRefundsAsync(DateTime olderThanUtc, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessBooking>>(_store.WellnessBookings
                .Where(b => b.RefundStatus == WellnessRefundStatus.Pending && b.UpdatedAtUtc <= olderThanUtc)
                .OrderBy(b => b.UpdatedAtUtc).ThenBy(b => b.Id)
                .Take(take).Select(Copy).ToList());
    }

    public Task MarkRefundedAsync(Guid bookingId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var index = _store.WellnessBookings.FindIndex(b => b.Id == bookingId);
            if (index >= 0)
            {
                var updated = Copy(_store.WellnessBookings[index]);
                updated.MarkRefunded(nowUtc);
                _store.WellnessBookings[index] = updated;
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<WellnessOffering>> ListPendingForSpaceAsync(Guid spaceId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessOffering>>(PendingFor(spaceId)
                .OrderBy(o => o.UpdatedAtUtc).ThenBy(o => o.Id).Skip(skip).Take(take).Select(Copy).ToList());
    }

    public Task<int> CountPendingForSpaceAsync(Guid spaceId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(PendingFor(spaceId).Count());
    }

    public Task<bool> TryDecideSpaceRequestAsync(Guid offeringId, Guid spaceId, WellnessSpaceApproval decision, DateTime nowUtc, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            var stored = _store.WellnessOfferings.FirstOrDefault(o => o.Id == offeringId);
            if (stored is null || stored.SpaceId != spaceId || stored.SpaceApproval != WellnessSpaceApproval.Pending) return Task.FromResult(false);
            stored.SetSpaceApproval(decision, nowUtc);
            return Task.FromResult(true);
        }
    }

    private IEnumerable<WellnessOffering> PendingFor(Guid spaceId) => _store.WellnessOfferings
        .Where(o => o.SpaceId == spaceId && o.SpaceApproval == WellnessSpaceApproval.Pending && o.Status == WellnessListingStatus.Active);

    public Task<bool> TryAddReviewAsync(WellnessReview review, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.WellnessReviews.Any(r => r.BookingId == review.BookingId)) return Task.FromResult(false);
            _store.WellnessReviews.Add(review);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<WellnessReview>> ListReviewsAsync(Guid offeringId, IReadOnlyCollection<Guid> excludedUserIds, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessReview>>(_store.WellnessReviews
                .Where(r => r.OfferingId == offeringId && !excludedUserIds.Contains(r.UserId))
                .OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id)
                .Skip(skip).Take(take).ToList());
    }

    public Task<IReadOnlyDictionary<Guid, (double Average, int Count)>> RatingsAsync(IReadOnlyCollection<Guid> offeringIds, IReadOnlyCollection<Guid> excludedUserIds, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyDictionary<Guid, (double Average, int Count)>>(_store.WellnessReviews
                .Where(r => offeringIds.Contains(r.OfferingId) && !excludedUserIds.Contains(r.UserId))
                .GroupBy(r => r.OfferingId)
                .ToDictionary(g => g.Key, g => (g.Average(r => (double)r.Rating), g.Count())));
    }

    public Task<IReadOnlySet<Guid>> ReviewedBookingIdsAsync(IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlySet<Guid>>(_store.WellnessReviews.Where(r => bookingIds.Contains(r.BookingId)).Select(r => r.BookingId).ToHashSet());
    }

    public Task<IReadOnlyList<WellnessBooking>> ListAllBookingsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessBooking>>(_store.WellnessBookings
                .Where(b => b.UserId == userId).OrderBy(b => b.CreatedAtUtc).ThenBy(b => b.Id)
                .Skip(skip).Take(take).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<WellnessReview>> ListReviewsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Gate)
            return Task.FromResult<IReadOnlyList<WellnessReview>>(_store.WellnessReviews.Where(r => r.UserId == userId)
                .OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id).Skip(skip).Take(take).ToList());
    }

    public Task<int> DeleteReviewsByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (Gate) return Task.FromResult(_store.WellnessReviews.RemoveAll(r => r.UserId == userId));
    }
}
