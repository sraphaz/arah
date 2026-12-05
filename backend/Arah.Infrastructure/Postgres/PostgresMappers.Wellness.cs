using System.Text.Json;
using Arah.Domain.Wellness;
using Arah.Infrastructure.Postgres.Entities;

namespace Arah.Infrastructure.Postgres;

public static partial class PostgresMappers
{
    public static void CopyTo(this WellnessSpace space, WellnessSpaceRecord record)
    {
        record.Id = space.Id;
        record.TerritoryId = space.TerritoryId;
        record.OwnerUserId = space.OwnerUserId;
        record.Name = space.Name;
        record.Description = space.Description;
        record.Address = space.Address;
        record.CategoriesJson = JsonSerializer.Serialize(space.Categories);
        record.OpenToProviders = space.OpenToProviders;
        record.Status = (int)space.Status;
        record.CreatedAtUtc = space.CreatedAtUtc;
        record.UpdatedAtUtc = space.UpdatedAtUtc;
    }

    public static WellnessSpace ToDomain(this WellnessSpaceRecord r) => new(
        r.Id, r.TerritoryId, r.OwnerUserId, r.Name, r.Description, r.Address,
        JsonSerializer.Deserialize<List<string>>(string.IsNullOrWhiteSpace(r.CategoriesJson) ? "[]" : r.CategoriesJson) ?? new List<string>(),
        r.OpenToProviders, (WellnessListingStatus)r.Status, r.CreatedAtUtc, r.UpdatedAtUtc);

    public static void CopyTo(this WellnessOffering o, WellnessOfferingRecord record)
    {
        record.Id = o.Id;
        record.TerritoryId = o.TerritoryId;
        record.ProviderUserId = o.ProviderUserId;
        record.SpaceId = o.SpaceId;
        record.Title = o.Title;
        record.Category = o.Category;
        record.Description = o.Description;
        record.Format = (int)o.Format;
        record.DurationMinutes = o.DurationMinutes;
        record.Capacity = o.Capacity;
        record.PriceCents = o.PriceCents;
        record.PaymentMode = (int)o.PaymentMode;
        record.Audience = (int)o.Audience;
        record.CancellationHours = o.CancellationHours;
        record.SpaceApproval = (int)o.SpaceApproval;
        record.Status = (int)o.Status;
        record.CreatedAtUtc = o.CreatedAtUtc;
        record.UpdatedAtUtc = o.UpdatedAtUtc;
    }

    public static WellnessOffering ToDomain(this WellnessOfferingRecord r) => new(
        r.Id, r.TerritoryId, r.ProviderUserId, r.SpaceId, r.Title, r.Category, r.Description, (WellnessFormat)r.Format,
        r.DurationMinutes, r.Capacity, r.PriceCents, (WellnessPaymentMode)r.PaymentMode, (WellnessAudience)r.Audience,
        r.CancellationHours, (WellnessListingStatus)r.Status, r.CreatedAtUtc, r.UpdatedAtUtc, (WellnessSpaceApproval)r.SpaceApproval);

    public static WellnessSessionRecord ToRecord(this WellnessSession s) => new()
    {
        Id = s.Id,
        OfferingId = s.OfferingId,
        TerritoryId = s.TerritoryId,
        ProviderUserId = s.ProviderUserId,
        SpaceId = s.SpaceId,
        StartsAtUtc = s.StartsAtUtc,
        EndsAtUtc = s.EndsAtUtc,
        DurationMinutes = s.DurationMinutes,
        Capacity = s.Capacity,
        Status = (int)s.Status,
        CreatedAtUtc = s.CreatedAtUtc,
        CancelledAtUtc = s.CancelledAtUtc
    };

    public static WellnessSession ToDomain(this WellnessSessionRecord r) => new(
        r.Id, r.OfferingId, r.TerritoryId, r.ProviderUserId, r.SpaceId, r.StartsAtUtc, r.DurationMinutes, r.Capacity,
        (WellnessSessionStatus)r.Status, r.CreatedAtUtc, r.CancelledAtUtc);

    public static void CopyTo(this WellnessBooking b, WellnessBookingRecord record)
    {
        record.Id = b.Id;
        record.SessionId = b.SessionId;
        record.OfferingId = b.OfferingId;
        record.TerritoryId = b.TerritoryId;
        record.ProviderUserId = b.ProviderUserId;
        record.UserId = b.UserId;
        record.PriceCents = b.PriceCents;
        record.PlatformFeeCents = b.PlatformFeeCents;
        record.PaymentMode = (int)b.PaymentMode;
        record.Status = (int)b.Status;
        record.CancellationDeadlineUtc = b.CancellationDeadlineUtc;
        record.HoldExpiresAtUtc = b.HoldExpiresAtUtc;
        record.CreatedAtUtc = b.CreatedAtUtc;
        record.UpdatedAtUtc = b.UpdatedAtUtc;
        record.GatewayPaymentId = b.GatewayPaymentId;
        record.PaidAtUtc = b.PaidAtUtc;
        record.RefundStatus = (int)b.RefundStatus;
        record.RefundCents = b.RefundCents;
        record.CancelledAtUtc = b.CancelledAtUtc;
        record.CancelledByUserId = b.CancelledByUserId;
    }

    public static WellnessBooking ToDomain(this WellnessBookingRecord r) => new(
        r.Id, r.SessionId, r.OfferingId, r.TerritoryId, r.ProviderUserId, r.UserId, r.PriceCents, r.PlatformFeeCents,
        (WellnessPaymentMode)r.PaymentMode, (WellnessBookingStatus)r.Status, r.CancellationDeadlineUtc, r.HoldExpiresAtUtc,
        r.CreatedAtUtc, r.UpdatedAtUtc, r.GatewayPaymentId, r.PaidAtUtc, (WellnessRefundStatus)r.RefundStatus, r.RefundCents,
        r.CancelledAtUtc, r.CancelledByUserId);

    public static WellnessReviewRecord ToRecord(this WellnessReview r) => new()
    {
        Id = r.Id,
        BookingId = r.BookingId,
        OfferingId = r.OfferingId,
        TerritoryId = r.TerritoryId,
        ProviderUserId = r.ProviderUserId,
        UserId = r.UserId,
        Rating = r.Rating,
        Comment = r.Comment,
        CreatedAtUtc = r.CreatedAtUtc
    };

    public static WellnessReview ToDomain(this WellnessReviewRecord r) => new(
        r.Id, r.BookingId, r.OfferingId, r.TerritoryId, r.ProviderUserId, r.UserId, r.Rating, r.Comment, r.CreatedAtUtc);
}
