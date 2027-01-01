namespace Arah.Api.Contracts.Marketplace;

public sealed record StoreContactPayload(
    string? Phone,
    string? Whatsapp,
    string? Email,
    string? Instagram,
    string? Website,
    string? PreferredContactMethod);

public sealed record UpsertStoreRequest(
    Guid TerritoryId,
    string DisplayName,
    string? Description,
    string ContactVisibility,
    StoreContactPayload? Contact);

public sealed record UpdateStoreRequest(
    string? DisplayName,
    string? Description,
    string? ContactVisibility,
    StoreContactPayload? Contact);

public sealed record StorePaymentRequest(bool Enabled);

/// <summary>"Produzo aqui": true põe a loja no catálogo de produtores, false tira.</summary>
public sealed record StoreProducesLocallyRequest(bool Enabled);

public sealed record StoreResponse(
    Guid Id,
    Guid TerritoryId,
    Guid OwnerUserId,
    string DisplayName,
    string? Description,
    string Status,
    bool PaymentsEnabled,
    string ContactVisibility,
    StoreContactPayload? Contact,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    bool ProducesLocally = false);

/// <summary>Uma loja do catálogo de produtores, com os produtos à venda. Sem contato: ele segue a regra da loja.</summary>
public sealed record LocalProducerResponse(
    Guid StoreId,
    string StoreName,
    string? Description,
    Guid OwnerUserId,
    IReadOnlyList<LocalProductResponse> Products);

public sealed record LocalProductResponse(Guid ItemId, string Title, decimal? PriceAmount, string? Currency, string? Unit);
