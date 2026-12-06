using Arah.Domain.Territories;

namespace Arah.Application.Interfaces.Geo;

/// <summary>
/// Bairro onde fica um ponto (lat/lng → nome do bairro e, quando o mapa tem, o contorno).
/// Implementação padrão: Nominatim/OSM. Devolve null fora de bairro identificável (zona rural).
/// </summary>
public interface INeighborhoodResolver
{
    Task<NeighborhoodPlace?> ResolveAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}

/// <param name="Name">Nome do bairro como o mapa mostra.</param>
/// <param name="Latitude">Centro do bairro (ou o próprio ponto, quando o mapa não tem o centro).</param>
/// <param name="Longitude">Centro do bairro.</param>
/// <param name="BoundaryPolygon">Contorno do bairro, quando o mapa tem; senão o território usa um raio.</param>
public sealed record NeighborhoodPlace(
    string Name,
    double Latitude,
    double Longitude,
    IReadOnlyList<TerritoryBoundaryPoint>? BoundaryPolygon);
