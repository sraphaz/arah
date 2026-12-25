using Arah.Domain.Geo;

namespace Arah.Application.Models;

/// <summary>O pedaço do mapa que a pessoa está olhando.</summary>
public sealed record StayArea(double South, double West, double North, double East)
{
    /// <summary>Sem nenhum limite, sem área. Com algum, precisa dos quatro.</summary>
    public static (StayArea? Area, string? Error) Create(double? south, double? west, double? north, double? east)
    {
        if (south is null && west is null && north is null && east is null) return (null, null);
        if (south is not { } s || west is not { } w || north is not { } n || east is not { } e)
            return (null, "south, west, north and east go together.");
        if (!GeoCoordinate.IsValid(s, w) || !GeoCoordinate.IsValid(n, e) || s > n || w > e)
            return (null, "Invalid map area.");
        return (new StayArea(s, w, n, e), null);
    }
}
