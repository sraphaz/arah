namespace Arah.Api.Contracts.Journeys.Onboarding;

/// <summary>Onde a pessoa está, para entrar direto no território do bairro.</summary>
public sealed record LocateTerritoryRequest(double Latitude, double Longitude);

/// <summary>Território do bairro (ou do município) e quem já está nele.</summary>
/// <param name="PeopleCount">Pessoas que já estão no território (0 = a pessoa é a primeira).</param>
/// <param name="ResidentCount">Moradores cadastrados (0 = ninguém mora ali pelo app ainda).</param>
public sealed record LocateTerritoryResponse(
    Guid TerritoryId,
    string Name,
    string City,
    string State,
    bool IsNeighborhood,
    bool Created,
    Guid? MunicipalityId,
    string? MunicipalityName,
    int PeopleCount,
    int ResidentCount);

/// <summary>Resultado da busca por nome: território que já existe ou município do IBGE (TerritoryId nulo).</summary>
public sealed record TerritoryPlaceDto(
    Guid? TerritoryId,
    string Name,
    string? City,
    string? State,
    int? IbgeCode,
    bool IsNeighborhood);

public sealed record SearchPlacesResponse(IReadOnlyList<TerritoryPlaceDto> Items);
