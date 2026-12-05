using Arah.Domain.Territories;

namespace Arah.Application.Interfaces.Geo;

public interface ITerritoryProposalService
{
    Task<TerritoryProposalResult?> ProposeAsync(
        Guid proposerUserId,
        string name,
        string city,
        string stateCode,
        double latitude,
        double longitude,
        double? radiusKm,
        IReadOnlyList<TerritoryBoundaryPoint>? boundaryPolygon,
        Guid? parentTerritoryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Territory>> ListPendingAsync(CancellationToken cancellationToken = default);

    Task<bool> ReviewAsync(
        Guid territoryId,
        bool approve,
        CancellationToken cancellationToken = default);

    /// <summary>Revisão da administração, registrando quem decidiu.</summary>
    Task<bool> ReviewAsync(
        Guid territoryId,
        bool approve,
        Guid reviewerUserId,
        CancellationToken cancellationToken = default) =>
        ReviewAsync(territoryId, approve, cancellationToken);

    /// <summary>
    /// A curadoria do território-mãe aprova ou recusa uma proposta que está na fila dela (item de
    /// trabalho <c>TerritoryProposal</c>). Quem propôs é avisado.
    /// </summary>
    Task<TerritoryProposalDecision> DecideByCuratorAsync(
        Guid curatorUserId,
        Guid parentTerritoryId,
        Guid workItemId,
        bool approve,
        string? notes,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(TerritoryProposalDecision.NotFound);
}

/// <summary>Resultado da decisão da curadoria sobre uma proposta.</summary>
public enum TerritoryProposalDecision
{
    Done,
    NotFound,
    Forbidden,

    /// <summary>Dados inválidos (ex.: motivo longo demais).</summary>
    Invalid,

    /// <summary>A proposta já foi decidida (pela administração ou por outra pessoa da curadoria).</summary>
    AlreadyDecided
}

public sealed record TerritoryProposalResult(
    Guid TerritoryId,
    string Name,
    string City,
    string StateCode,
    string? Description,
    double Latitude,
    double Longitude,
    double DistanceKm,
    TerritoryStatus Status,
    bool Created,
    IReadOnlyList<TerritoryBoundaryPoint>? BoundaryPolygon)
{
    public bool IsPending => Status == TerritoryStatus.Pending;

    public static TerritoryProposalResult FromTerritory(
        Territory territory,
        double distanceKm,
        bool created) =>
        new(
            territory.Id,
            territory.Name,
            territory.City,
            territory.State,
            territory.Description,
            territory.Latitude,
            territory.Longitude,
            Math.Round(distanceKm, 2),
            territory.Status,
            created,
            territory.BoundaryPolygon);
}
