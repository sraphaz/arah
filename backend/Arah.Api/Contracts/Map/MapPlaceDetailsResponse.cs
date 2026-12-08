namespace Arah.Api.Contracts.Map;

/// <summary>
/// Detalhes públicos de um lugar do mapa vindos das fontes abertas (OpenStreetMap, Wikimedia).
/// Campos que a fonte não tem vêm nulos; <see cref="ImageCredit"/> acompanha sempre a foto.
/// </summary>
public sealed record MapPlaceDetailsResponse(
    Guid EntityId,
    string? Description,
    string? ImageUrl,
    string? ImageCredit,
    string? Address,
    string? Phone,
    string? Website,
    string? OpeningHours,
    string Source,
    DateTime UpdatedAtUtc);
