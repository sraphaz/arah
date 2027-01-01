namespace Arah.Application.Models;

/// <summary>
/// Modelo para exportação de dados do usuário (LGPD).
/// </summary>
public sealed record UserDataExport
{
    public UserExportData User { get; init; } = null!;
    public IReadOnlyList<MembershipExportData> Memberships { get; init; } = Array.Empty<MembershipExportData>();
    public IReadOnlyList<PostExportData> Posts { get; init; } = Array.Empty<PostExportData>();
    public IReadOnlyList<EventExportData> Events { get; init; } = Array.Empty<EventExportData>();
    public IReadOnlyList<EventParticipationExportData> EventParticipations { get; init; } = Array.Empty<EventParticipationExportData>();
    public IReadOnlyList<NotificationExportData> Notifications { get; init; } = Array.Empty<NotificationExportData>();
    public PreferencesExportData? Preferences { get; init; }
    public IReadOnlyList<TermsAcceptanceExportData> TermsAcceptances { get; init; } = Array.Empty<TermsAcceptanceExportData>();
    public IReadOnlyList<PrivacyPolicyAcceptanceExportData> PrivacyPolicyAcceptances { get; init; } = Array.Empty<PrivacyPolicyAcceptanceExportData>();

    /// <summary>Demandas, ofertas, trocas, compras coletivas, hospedagem, entregas e conta de recebimento.</summary>
    public CommunityExportData? Community { get; init; }

    /// <summary>Conversas, mercado (lojas, produtos e pedidos), pontos do mapa, arquivos enviados e assinaturas.</summary>
    public PlatformExportData? Platform { get; init; }
    public DateTime ExportedAtUtc { get; init; }
}

public sealed record CommunityExportData
{
    public ReceivingAccountExportData? ReceivingAccount { get; init; }
    public IReadOnlyList<DemandExportData> Demands { get; init; } = Array.Empty<DemandExportData>();
    public IReadOnlyList<DemandOfferExportData> DemandOffers { get; init; } = Array.Empty<DemandOfferExportData>();
    public IReadOnlyList<GroupBuyExportData> GroupBuys { get; init; } = Array.Empty<GroupBuyExportData>();
    public IReadOnlyList<StayListingExportData> StayListings { get; init; } = Array.Empty<StayListingExportData>();
    public IReadOnlyList<StayRequestExportData> StayRequests { get; init; } = Array.Empty<StayRequestExportData>();
    public IReadOnlyList<StayFavoriteExportData> StayFavorites { get; init; } = Array.Empty<StayFavoriteExportData>();
    public IReadOnlyList<StayReviewExportData> StayReviews { get; init; } = Array.Empty<StayReviewExportData>();
    public IReadOnlyList<CourierExportData> CourierProfiles { get; init; } = Array.Empty<CourierExportData>();
    public IReadOnlyList<DeliveryExportData> Deliveries { get; init; } = Array.Empty<DeliveryExportData>();

    /// <summary>Lançamentos da carteira territorial (Aratá), em todos os territórios.</summary>
    public IReadOnlyList<WalletEntryExportData> WalletEntries { get; init; } = Array.Empty<WalletEntryExportData>();

    /// <summary>Cadastro fiscal das lojas da pessoa (documento completo: é dado dela).</summary>
    public IReadOnlyList<MerchantFiscalProfileExportData> MerchantFiscalProfiles { get; init; } = Array.Empty<MerchantFiscalProfileExportData>();

    /// <summary>Bem-estar: espaços e serviços da pessoa, os agendamentos que ela fez e as avaliações que escreveu.</summary>
    public IReadOnlyList<WellnessSpaceExportData> WellnessSpaces { get; init; } = Array.Empty<WellnessSpaceExportData>();
    public IReadOnlyList<WellnessOfferingExportData> WellnessOfferings { get; init; } = Array.Empty<WellnessOfferingExportData>();
    public IReadOnlyList<WellnessBookingExportData> WellnessBookings { get; init; } = Array.Empty<WellnessBookingExportData>();
    public IReadOnlyList<WellnessReviewExportData> WellnessReviews { get; init; } = Array.Empty<WellnessReviewExportData>();

    /// <summary>Projetos do território (FASE63) em que a pessoa aparece: o papel, se segue e as ofertas de ajuda dela.</summary>
    public IReadOnlyList<ProjectExportData> Projects { get; init; } = Array.Empty<ProjectExportData>();

    /// <summary>Condições das ofertas da pessoa (modo e condições de uso).</summary>
    public IReadOnlyList<OfferTermsExportData> OfferTerms { get; init; } = Array.Empty<OfferTermsExportData>();
}

public sealed record OfferTermsExportData(
    Guid DemandId, string Mode, string? Conditions, DateTime CreatedAtUtc, IReadOnlyList<WeeklySlotExportData> WeeklySlots);

public sealed record WeeklySlotExportData(string Day, TimeOnly From, TimeOnly To);

public sealed record ProjectExportData(
    Guid Id, Guid TerritoryId, string Title, string Goal, string Status, bool CreatedByMe, string? MyRole, bool Following,
    IReadOnlyList<ProjectCommitmentExportData> MyCommitments, DateTime CreatedAtUtc);

public sealed record ProjectCommitmentExportData(Guid Id, Guid NeedId, int Quantity, string? Note, string Status, DateTime CreatedAtUtc);

public sealed record WellnessSpaceExportData(
    Guid Id, Guid TerritoryId, string Name, string Description, string Address, IReadOnlyList<string> Categories,
    bool OpenToProviders, string Status, DateTime CreatedAtUtc);

public sealed record WellnessOfferingExportData(
    Guid Id, Guid TerritoryId, Guid? SpaceId, string Title, string Category, string Description, string Format,
    int DurationMinutes, int Capacity, long PriceCents, string PaymentMode, string Audience, int CancellationHours,
    string Status, DateTime CreatedAtUtc);

public sealed record WellnessBookingExportData(
    Guid Id, Guid TerritoryId, Guid OfferingId, Guid SessionId, long PriceCents, string PaymentMode, string Status,
    DateTime? PaidAtUtc, long RefundCents, string RefundStatus, DateTime CreatedAtUtc);

public sealed record WellnessReviewExportData(Guid Id, Guid OfferingId, int Rating, string? Comment, DateTime CreatedAtUtc);

public sealed record WalletEntryExportData(
    Guid Id, Guid TerritoryId, string Kind, long Amount, Guid? CounterpartyUserId, string? Note, DateTime CreatedAtUtc);

public sealed record ReceivingAccountExportData(
    string HolderName, string DocumentType, string Document, string PixKeyType, string PixKey, string Status, DateTime CreatedAtUtc);

public sealed record DemandExportData(
    Guid Id, Guid TerritoryId, string Direction, string Kind, string Title, string Description, string? Wants,
    long? BudgetCents, string Status, DateTime CreatedAtUtc);

public sealed record DemandOfferExportData(
    Guid Id, Guid DemandId, string Message, long? PriceCents, string? Availability, string Status, DateTime CreatedAtUtc);

public sealed record GroupBuyExportData(
    Guid Id, Guid TerritoryId, string Role, string Title, string Description, string Unit, int GoalQuantity,
    int? MyQuantity, string Status, DateTime DeadlineUtc, DateTime CreatedAtUtc, string Recurrence,
    IReadOnlyList<string> Items, IReadOnlyList<string> NextItemOptions, IReadOnlyList<string> MyNextItemVotes, string? Pickup,
    Guid? StoreItemId = null);

public sealed record StayListingExportData(
    Guid Id, Guid TerritoryId, string Title, string Description, string Kind, long NightlyPriceCents,
    string HouseRules, string CheckInInstructions, string Status, DateTime CreatedAtUtc,
    IReadOnlyList<StayBlockExportData> Blocks, double? Latitude, double? Longitude, int? RegionRadiusMeters,
    double? RegionLatitude, double? RegionLongitude, IReadOnlyList<string> Amenities,
    long? WeekNightlyPriceCents, long? MonthNightlyPriceCents);

/// <summary>Hospedagem que a pessoa marcou como favorita.</summary>
public sealed record StayFavoriteExportData(Guid ListingId, DateTime CreatedAtUtc);

/// <summary>Avaliação que a pessoa escreveu de uma estadia.</summary>
public sealed record StayReviewExportData(Guid RequestId, Guid ListingId, int Rating, string? Comment, DateTime CreatedAtUtc);

/// <summary>Período que a pessoa bloqueou na agenda; <c>To</c> é o primeiro dia livre.</summary>
public sealed record StayBlockExportData(DateOnly From, DateOnly To, DateTime CreatedAtUtc);

public sealed record StayRequestExportData(
    Guid Id, Guid ListingId, string Role, DateOnly CheckIn, DateOnly CheckOut, int Guests, string Message,
    long NightlyPriceCents, long CleaningFeeCents, string Status, DateTime CreatedAtUtc);

public sealed record CourierExportData(Guid TerritoryId, string Vehicle, bool IsAvailable, DateTime CreatedAtUtc);

public sealed record DeliveryExportData(
    Guid Id, Guid TerritoryId, string Role, string Pickup, string Dropoff, string Description, string Size,
    long? FeeCents, string Status, DateTime CreatedAtUtc, double? MyLatitude = null, double? MyLongitude = null,
    DateTime? MyLocatedAtUtc = null);

public sealed record UserExportData
{
    public Guid Id { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed record MembershipExportData
{
    public Guid Id { get; init; }
    public Guid TerritoryId { get; init; }
    public string Role { get; init; } = string.Empty;
    public string ResidencyVerification { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? LastGeoVerifiedAtUtc { get; init; }
    public DateTime? LastDocumentVerifiedAtUtc { get; init; }
}

public sealed record PostExportData
{
    public Guid Id { get; init; }
    public Guid TerritoryId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Visibility { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? EditedAtUtc { get; init; }
    public int EditCount { get; init; }
}

public sealed record EventExportData
{
    public Guid Id { get; init; }
    public Guid TerritoryId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime StartsAtUtc { get; init; }
    public DateTime? EndsAtUtc { get; init; }
    public string Kind { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}

public sealed record EventParticipationExportData
{
    public Guid EventId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Bringing { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}

public sealed record NotificationExportData
{
    public Guid Id { get; init; }
    public string Kind { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Body { get; init; }
    public string? DataJson { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? ReadAtUtc { get; init; }
}

public sealed record PreferencesExportData
{
    public string ProfileVisibility { get; init; } = string.Empty;
    public string ContactVisibility { get; init; } = string.Empty;
    public bool ShareLocation { get; init; }
    public bool ShowMemberships { get; init; }
    public NotificationPreferencesExportData NotificationPreferences { get; init; } = null!;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}

public sealed record NotificationPreferencesExportData
{
    public bool PostsEnabled { get; init; }
    public bool CommentsEnabled { get; init; }
    public bool EventsEnabled { get; init; }
    public bool AlertsEnabled { get; init; }
    public bool MarketplaceEnabled { get; init; }
    public bool ModerationEnabled { get; init; }
    public bool MembershipRequestsEnabled { get; init; }
}

public sealed record TermsAcceptanceExportData
{
    public Guid Id { get; init; }
    public Guid TermsOfServiceId { get; init; }
    public string AcceptedVersion { get; init; } = string.Empty;
    public DateTime AcceptedAtUtc { get; init; }
    public bool IsRevoked { get; init; }
    public DateTime? RevokedAtUtc { get; init; }
}

public sealed record PrivacyPolicyAcceptanceExportData
{
    public Guid Id { get; init; }
    public Guid PrivacyPolicyId { get; init; }
    public string AcceptedVersion { get; init; } = string.Empty;
    public DateTime AcceptedAtUtc { get; init; }
    public bool IsRevoked { get; init; }
    public DateTime? RevokedAtUtc { get; init; }
}

public sealed record MerchantFiscalProfileExportData(
    Guid StoreId,
    Guid TerritoryId,
    string TaxIdType,
    string TaxId,
    string LegalName,
    string MunicipalityIbge,
    string TaxRegime,
    string? Cnae,
    string KycStatus,
    DateTime SubmittedAtUtc);

/// <summary>O que a pessoa fez nas outras partes do app (LGPD, art. 18: acesso a todos os dados).</summary>
public sealed record PlatformExportData
{
    public IReadOnlyList<ChatMessageExportData> ChatMessages { get; init; } = Array.Empty<ChatMessageExportData>();
    public IReadOnlyList<StoreExportData> Stores { get; init; } = Array.Empty<StoreExportData>();
    public IReadOnlyList<StoreItemExportData> StoreItems { get; init; } = Array.Empty<StoreItemExportData>();

    /// <summary>Pedidos que a pessoa fez (Role = Buyer) e os que recebeu nas lojas dela (Role = Seller).</summary>
    public IReadOnlyList<OrderExportData> Orders { get; init; } = Array.Empty<OrderExportData>();
    public IReadOnlyList<MapEntityExportData> MapEntities { get; init; } = Array.Empty<MapEntityExportData>();
    public IReadOnlyList<MediaAssetExportData> MediaAssets { get; init; } = Array.Empty<MediaAssetExportData>();
    public IReadOnlyList<SubscriptionExportData> Subscriptions { get; init; } = Array.Empty<SubscriptionExportData>();
}

public sealed record ChatMessageExportData(Guid Id, Guid ConversationId, string ContentType, string? Text, DateTime CreatedAtUtc,
    DateTime? EditedAtUtc, DateTime? DeletedAtUtc);

public sealed record StoreExportData(Guid Id, Guid TerritoryId, string DisplayName, string? Description, string Status,
    string? Phone, string? Whatsapp, string? Email, string? Instagram, string? Website, DateTime CreatedAtUtc,
    bool ProducesLocally = false);

public sealed record StoreItemExportData(Guid Id, Guid StoreId, string Type, string Title, string? Description, string? Category,
    decimal? PriceAmount, string? Currency, string Status, DateTime CreatedAtUtc);

public sealed record OrderExportData(Guid Id, string Role, Guid TerritoryId, Guid StoreId, string Status, string Currency,
    decimal? TotalAmount, DateTime CreatedAtUtc);

public sealed record MapEntityExportData(Guid Id, Guid TerritoryId, string Name, string Category, double Latitude, double Longitude,
    string Status, DateTime CreatedAtUtc);

public sealed record MediaAssetExportData(Guid Id, string MediaType, string MimeType, long SizeBytes, DateTime CreatedAtUtc, DateTime? DeletedAtUtc);

public sealed record SubscriptionExportData(Guid Id, Guid? TerritoryId, Guid PlanId, string Status, DateTime CurrentPeriodStart,
    DateTime CurrentPeriodEnd, DateTime? CanceledAt, DateTime CreatedAtUtc);
