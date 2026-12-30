using Arah.Domain.Stays;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Hospedagem (tabela stay_listings, FASE18).</summary>
public sealed class StayListingRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid HostUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public StayKind Kind { get; set; }
    public int MaxGuests { get; set; }
    public long NightlyPriceCents { get; set; }
    public int MinNights { get; set; }
    public string HouseRules { get; set; } = string.Empty;
    public long CleaningFeeCents { get; set; }
    public bool InstantBook { get; set; }
    public int? InstantMaxNights { get; set; }
    public int? InstantMinNoticeDays { get; set; }
    public bool InstantVerifiedGuestsOnly { get; set; }
    public string CheckInInstructions { get; set; } = string.Empty;
    /// <summary>Os bits de <see cref="StayAmenities"/>.</summary>
    public int Amenities { get; set; }

    /// <summary>Por noite, a partir de 7 noites.</summary>
    public long? WeekNightlyPriceCents { get; set; }

    /// <summary>Por noite, a partir de 28 noites.</summary>
    public long? MonthNightlyPriceCents { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int? RegionRadiusMeters { get; set; }
    public double? RegionLatitude { get; set; }
    public double? RegionLongitude { get; set; }
    public StayListingStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Pedido de estadia (tabela stay_requests, FASE18).</summary>
public sealed class StayRequestRecord
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid HostUserId { get; set; }
    public Guid GuestUserId { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int Guests { get; set; }
    public string Message { get; set; } = string.Empty;
    public long NightlyPriceCents { get; set; }
    public long CleaningFeeCents { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime? CheckedOutAtUtc { get; set; }
    public StayRequestStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Período bloqueado por quem hospeda (tabela stay_blocks, FASE18).</summary>
public sealed class StayBlockRecord
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Hospedagem favorita de alguém (tabela stay_favorites, FASE18).</summary>
public sealed class StayFavoriteRecord
{
    public Guid UserId { get; set; }
    public Guid ListingId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Avaliação de uma estadia (tabela stay_reviews, FASE18).</summary>
public sealed class StayReviewRecord
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ListingId { get; set; }
    public Guid AuthorUserId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
