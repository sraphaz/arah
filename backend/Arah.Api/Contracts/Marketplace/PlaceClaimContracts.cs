namespace Arah.Api.Contracts.Marketplace;

/// <summary>Pedido "esta loja é minha" sobre um lugar do mapa.</summary>
public sealed record CreatePlaceClaimRequest(Guid MapEntityId);

/// <summary>Status: Pending | Approved | Rejected.</summary>
public sealed record PlaceClaimResponse(
    Guid Id,
    Guid MapEntityId,
    string PlaceName,
    string? PlaceCategory,
    Guid StoreId,
    string StoreName,
    string ClaimantName,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? DecidedAtUtc);

/// <summary>Loja confirmada de um lugar do mapa.</summary>
public sealed record PlaceStoreResponse(Guid StoreId, string StoreName);
