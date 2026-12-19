namespace Arah.Application.Interfaces;

/// <summary>Situação de um pedido de "esta loja é minha" sobre um lugar do mapa.</summary>
public enum PlaceClaimStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

/// <summary>
/// Pedido de quem tem loja no território para ligar a loja a um lugar já no mapa (importado das fontes
/// abertas ou sugerido). A curadoria confirma o dono; só então o lugar mostra "Loja na Arah".
/// </summary>
public sealed record PlaceClaim(
    Guid Id,
    Guid TerritoryId,
    Guid MapEntityId,
    Guid ClaimantUserId,
    Guid StoreId,
    PlaceClaimStatus Status,
    DateTime CreatedAtUtc,
    DateTime? DecidedAtUtc,
    Guid? DecidedByUserId);

public interface IPlaceClaimStore
{
    /// <summary>Grava o pedido e devolve o que ficou gravado: se outro pedido aberto igual (mesmo lugar e pessoa) chegou
    /// junto, devolve aquele.</summary>
    Task<PlaceClaim> AddAsync(PlaceClaim claim, CancellationToken cancellationToken);

    Task<PlaceClaim?> GetAsync(Guid claimId, CancellationToken cancellationToken);

    /// <summary>Pedidos do território, mais antigos primeiro; <paramref name="status"/> nulo traz todos.</summary>
    Task<IReadOnlyList<PlaceClaim>> ListByTerritoryAsync(Guid territoryId, PlaceClaimStatus? status, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaceClaim>> ListByPlaceAsync(Guid mapEntityId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaceClaim>> ListByClaimantAsync(Guid claimantUserId, Guid territoryId, CancellationToken cancellationToken);

    /// <summary>Decide só se o pedido ainda está pendente (atômico). Falso se outra decisão chegou antes.</summary>
    Task<bool> DecideAsync(Guid claimId, PlaceClaimStatus status, DateTime decidedAtUtc, Guid decidedByUserId, CancellationToken cancellationToken);
}
