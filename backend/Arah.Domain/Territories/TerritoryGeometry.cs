namespace Arah.Domain.Territories;

/// <summary>Se um ponto está dentro do território: pelo contorno quando existe, senão pelo raio.</summary>
public static class TerritoryGeometry
{
    private const double EarthRadiusKm = 6371;

    /// <summary>
    /// Com contorno (malha do IBGE ou desenho), vale o polígono; sem contorno, a distância até o
    /// centro dentro do raio do território (ou <paramref name="defaultRadiusKm"/>).
    /// </summary>
    public static bool Contains(Territory territory, double latitude, double longitude, double defaultRadiusKm)
    {
        if (territory.BoundaryPolygon is { Count: >= 3 } polygon)
        {
            return IsInsidePolygon(polygon, latitude, longitude);
        }

        var radius = territory.RadiusKm ?? defaultRadiusKm;
        return DistanceKm(latitude, longitude, territory.Latitude, territory.Longitude) <= radius;
    }

    /// <summary>Ray casting (par/ímpar). Pontos no contorno podem cair de qualquer lado.</summary>
    public static bool IsInsidePolygon(IReadOnlyList<TerritoryBoundaryPoint> polygon, double latitude, double longitude)
    {
        var inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            var pi = polygon[i];
            var pj = polygon[j];
            var crosses = (pi.Latitude > latitude) != (pj.Latitude > latitude) &&
                          longitude < (pj.Longitude - pi.Longitude) * (latitude - pi.Latitude) / (pj.Latitude - pi.Latitude) + pi.Longitude;
            if (crosses) inside = !inside;
        }

        return inside;
    }

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;
}
