namespace Arah.Api.Contracts.Marketplace;

public sealed record CreateInquiryRequest(string? Message);

/// <summary>Resposta de quem vende a uma pergunta.</summary>
public sealed record ReplyInquiryRequest(string Message);

public sealed record StoreContactResponse(
    string ContactVisibility,
    string? Phone,
    string? Whatsapp,
    string? Email,
    string? Instagram,
    string? Website,
    string? PreferredContactMethod);

public sealed record InquiryResponse(
    Guid Id,
    Guid TerritoryId,
    Guid ListingId,
    Guid StoreId,
    Guid FromUserId,
    string? Message,
    string Status,
    Guid? BatchId,
    DateTime CreatedAtUtc,
    StoreContactResponse? StoreContact,
    string? ReplyMessage = null,
    DateTime? RepliedAtUtc = null);
