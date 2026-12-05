using Arah.Api.Contracts.Media;

namespace Arah.Api.Contracts.Wellness;

public sealed record WellnessSettingsResponse(
    decimal PlatformFeePercent,
    int DefaultCancellationHours,
    int MaxCancellationHours,
    int MaxCapacity,
    int MinDurationMinutes,
    int MaxDurationMinutes,
    long MaxPriceCents,
    int PaymentHoldMinutes,
    int MinLeadMinutes,
    int MaxDaysAhead,
    bool AllowVisitorAudience,
    bool RequireReceivingAccountForInApp,
    IReadOnlyList<string> Categories,
    bool RequireSpaceApproval,
    int MaxRecurringWeeks,
    int ReviewWindowDays);

public sealed record WellnessSpaceRequest(
    Guid TerritoryId,
    string? Name,
    string? Description,
    string? Address,
    IReadOnlyList<string>? Categories,
    bool OpenToProviders,
    string? Status);

public sealed record WellnessSessionResponse(
    Guid Id,
    Guid OfferingId,
    string OfferingTitle,
    string Category,
    Guid ProviderUserId,
    string ProviderName,
    Guid? SpaceId,
    string? SpaceName,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int DurationMinutes,
    int Capacity,
    int SpotsLeft,
    long PriceCents,
    string PaymentMode,
    string Audience,
    string Status,
    bool IsProvider,
    bool CanBook,
    string? MyBookingStatus);

public sealed record WellnessSpaceResponse(
    Guid Id,
    Guid TerritoryId,
    Guid OwnerUserId,
    string OwnerName,
    string Name,
    string Description,
    string Address,
    IReadOnlyList<string> Categories,
    bool OpenToProviders,
    string Status,
    bool IsOwner,
    int OfferingCount,
    IReadOnlyList<WellnessSessionResponse> Agenda,
    int PendingRequests,
    IReadOnlyList<MediaItemResponse> Media);

public sealed record ListWellnessSpacesResponse(IReadOnlyList<WellnessSpaceResponse> Items, bool HasMore);

public sealed record WellnessOfferingRequest(
    Guid TerritoryId,
    Guid? SpaceId,
    string? Title,
    string? Category,
    string? Description,
    string? Format,
    int DurationMinutes,
    int Capacity,
    long PriceCents,
    string? PaymentMode,
    string? Audience,
    int? CancellationHours,
    string? Status);

public sealed record WellnessOfferingResponse(
    Guid Id,
    Guid TerritoryId,
    Guid ProviderUserId,
    string ProviderName,
    Guid? SpaceId,
    string? SpaceName,
    string Title,
    string Category,
    string Description,
    string Format,
    int DurationMinutes,
    int Capacity,
    long PriceCents,
    string PaymentMode,
    string Audience,
    int CancellationHours,
    string Status,
    bool IsProvider,
    IReadOnlyList<WellnessSessionResponse> Sessions,
    string SpaceApproval,
    double RatingAverage,
    int RatingCount,
    IReadOnlyList<MediaItemResponse> Media);

public sealed record ListWellnessOfferingsResponse(IReadOnlyList<WellnessOfferingResponse> Items, bool HasMore);

public sealed record WellnessSessionRequest(DateTime StartsAtUtc, int? RepeatWeeks = null);

/// <summary>Horários abertos (repetidos por semana) e quantas semanas ficaram de fora por cruzar ou passar do limite.</summary>
public sealed record WellnessSessionBatchResponse(IReadOnlyList<WellnessSessionResponse> Created, int Skipped);

public sealed record WellnessSpaceDecisionRequest(bool Approve);

public sealed record WellnessReviewRequest(int Rating, string? Comment);

public sealed record WellnessReviewResponse(Guid Id, Guid OfferingId, string AuthorName, int Rating, string? Comment, DateTime CreatedAtUtc);

public sealed record ListWellnessReviewsResponse(IReadOnlyList<WellnessReviewResponse> Items, bool HasMore);

public sealed record WellnessBookingResponse(
    Guid Id,
    Guid SessionId,
    Guid OfferingId,
    string OfferingTitle,
    Guid ProviderUserId,
    string ProviderName,
    Guid UserId,
    string ParticipantName,
    string? SpaceName,
    DateTime StartsAtUtc,
    int DurationMinutes,
    long PriceCents,
    long PlatformFeeCents,
    long NetToProviderCents,
    string PaymentMode,
    string Status,
    DateTime CancellationDeadlineUtc,
    DateTime? HoldExpiresAtUtc,
    DateTime? PaidAtUtc,
    string RefundStatus,
    long RefundCents,
    bool IsProvider,
    bool CanCancel,
    bool CancelRefunds,
    string? PixCopyPasteCode,
    string? PixQrCodePngBase64,
    bool CanReview);

public sealed record ListWellnessBookingsResponse(IReadOnlyList<WellnessBookingResponse> Items, bool HasMore);

public sealed record WellnessReceivableResponse(
    Guid BookingId,
    string OfferingTitle,
    string ParticipantName,
    DateTime StartsAtUtc,
    long PriceCents,
    long PlatformFeeCents,
    long NetCents,
    DateTime ReleaseAtUtc,
    bool Available);

public sealed record WellnessReceivablesResponse(
    long ScheduledCents,
    long AvailableCents,
    long FeesCents,
    bool HasReceivingAccount,
    IReadOnlyList<WellnessReceivableResponse> Items,
    bool HasMore);
