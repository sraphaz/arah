using System.Globalization;
using System.Text.Json;
using Arah.Application.Interfaces.Geo;
using Arah.Domain.Territories;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Geo;

/// <summary>
/// Bairro pelo Nominatim: reverse no nível de bairro (zoom 14) com o contorno, quando o OSM tem.
/// Sem bairro (o resultado é a própria cidade), procura o nome do bairro no endereço do ponto.
/// </summary>
public sealed class NominatimNeighborhoodResolver : INeighborhoodResolver
{
    /// <summary>Tipos do OSM que contam como bairro no Arah.</summary>
    private static readonly HashSet<string> NeighborhoodTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "suburb", "neighbourhood", "quarter", "city_district", "borough", "hamlet", "village", "isolated_dwelling"
    };

    private static readonly string[] AddressKeys = { "suburb", "neighbourhood", "quarter", "city_district", "hamlet", "village" };

    /// <summary>Contornos do OSM podem ter milhares de pontos; o território guarda no máximo isto.</summary>
    public const int MaxPolygonPoints = 400;

    private readonly HttpClient _httpClient;
    private readonly ILogger<NominatimNeighborhoodResolver> _logger;

    public NominatimNeighborhoodResolver(HttpClient httpClient, ILogger<NominatimNeighborhoodResolver> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<NeighborhoodPlace?> ResolveAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var url =
            $"reverse?lat={latitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&lon={longitude.ToString(CultureInfo.InvariantCulture)}" +
            "&format=jsonv2&zoom=14&addressdetails=1&polygon_geojson=1&accept-language=pt-BR";

        // Um pedido por segundo e cache por ponto (regra de uso do Nominatim público).
        var body = await NominatimGate.GetAsync(NominatimGate.Key("neighborhood", latitude, longitude), async ct =>
        {
            using var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Nominatim (bairro) HTTP {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadAsStringAsync(ct);
        }, cancellationToken);
        if (body is null)
        {
            return null;
        }

        using var doc = JsonDocument.Parse(body);
        return Parse(doc.RootElement, latitude, longitude);
    }

    /// <summary>Lê a resposta do reverse (separado para teste).</summary>
    public static NeighborhoodPlace? Parse(JsonElement root, double latitude, double longitude)
    {
        var type = GetString(root, "addresstype") ?? GetString(root, "type");
        var name = GetString(root, "name");
        if (type is not null && NeighborhoodTypes.Contains(type) && !string.IsNullOrWhiteSpace(name))
        {
            var lat = ParseDouble(GetString(root, "lat")) ?? latitude;
            var lng = ParseDouble(GetString(root, "lon")) ?? longitude;
            return new NeighborhoodPlace(name.Trim(), lat, lng, ReadPolygon(root));
        }

        // O resultado foi a cidade: o bairro pode estar só no endereço (sem contorno).
        if (root.TryGetProperty("address", out var address) && address.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in AddressKeys)
            {
                if (GetString(address, key) is { Length: > 0 } fromAddress)
                {
                    return new NeighborhoodPlace(fromAddress.Trim(), latitude, longitude, null);
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<TerritoryBoundaryPoint>? ReadPolygon(JsonElement root)
    {
        if (!root.TryGetProperty("geojson", out var geo) || geo.ValueKind != JsonValueKind.Object) return null;
        var geoType = GetString(geo, "type");
        if (!geo.TryGetProperty("coordinates", out var coords) || coords.ValueKind != JsonValueKind.Array) return null;

        JsonElement? ring = null;
        if (geoType == "Polygon" && coords.GetArrayLength() > 0)
        {
            ring = coords[0];
        }
        else if (geoType == "MultiPolygon")
        {
            // A maior parte (por número de pontos) representa o bairro.
            foreach (var poly in coords.EnumerateArray())
            {
                if (poly.ValueKind != JsonValueKind.Array || poly.GetArrayLength() == 0) continue;
                var outer = poly[0];
                if (ring is null || outer.GetArrayLength() > ring.Value.GetArrayLength()) ring = outer;
            }
        }

        if (ring is null) return null;
        var points = new List<TerritoryBoundaryPoint>();
        foreach (var pair in ring.Value.EnumerateArray())
        {
            if (pair.ValueKind != JsonValueKind.Array || pair.GetArrayLength() < 2) continue;
            // GeoJSON é [longitude, latitude].
            points.Add(new TerritoryBoundaryPoint(pair[1].GetDouble(), pair[0].GetDouble()));
        }

        if (points.Count < 3) return null;
        if (points.Count <= MaxPolygonPoints) return points;
        var step = (double)points.Count / MaxPolygonPoints;
        return Enumerable.Range(0, MaxPolygonPoints).Select(i => points[(int)(i * step)]).ToList();
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double? ParseDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
}
