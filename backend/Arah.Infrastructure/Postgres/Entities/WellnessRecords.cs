namespace Arah.Infrastructure.Postgres.Entities;

/// <summary>Espaço de bem-estar (tabela wellness_spaces).</summary>
public sealed class WellnessSpaceRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    /// <summary>Categorias como lista JSON.</summary>
    public string CategoriesJson { get; set; } = "[]";

    public bool OpenToProviders { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Serviço de bem-estar (tabela wellness_offerings).</summary>
public sealed class WellnessOfferingRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid ProviderUserId { get; set; }
    public Guid? SpaceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Format { get; set; }
    public int DurationMinutes { get; set; }
    public int Capacity { get; set; }
    public long PriceCents { get; set; }
    public int PaymentMode { get; set; }
    public int Audience { get; set; }
    public int CancellationHours { get; set; }
    public int SpaceApproval { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Horário na agenda (tabela wellness_sessions).</summary>
public sealed class WellnessSessionRecord
{
    public Guid Id { get; set; }
    public Guid OfferingId { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid ProviderUserId { get; set; }
    public Guid? SpaceId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public int Capacity { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}

/// <summary>Agendamento (tabela wellness_bookings).</summary>
public sealed class WellnessBookingRecord
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid OfferingId { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid ProviderUserId { get; set; }
    public Guid UserId { get; set; }
    public long PriceCents { get; set; }
    public long PlatformFeeCents { get; set; }
    public int PaymentMode { get; set; }
    public int Status { get; set; }
    public DateTime CancellationDeadlineUtc { get; set; }
    public DateTime? HoldExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? GatewayPaymentId { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public int RefundStatus { get; set; }
    public long RefundCents { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? CancelledByUserId { get; set; }
}

/// <summary>Avaliação de um agendamento (tabela wellness_reviews).</summary>
public sealed class WellnessReviewRecord
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid OfferingId { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid ProviderUserId { get; set; }
    public Guid UserId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
