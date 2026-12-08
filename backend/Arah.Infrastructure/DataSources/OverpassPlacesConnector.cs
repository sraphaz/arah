using System.Globalization;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services.DataSources;
using Arah.Domain.DataSources;
using Arah.Domain.Territories;
using Arah.Modules.Map.Domain;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.DataSources;

/// <summary>
/// Lugares do OpenStreetMap pela Overpass API: cachoeiras, praias, mirantes, trilhas com nome,
/// comércios, serviços e órgãos públicos, dentro do contorno do território (ou do raio, sem contorno).
/// Só entram elementos com nome. Licença ODbL: o mapa do app já mostra "© OpenStreetMap contributors".
/// </summary>
public sealed partial class OverpassPlacesConnector : IPlacesSourceConnector
{
    /// <summary>Teto de pontos do contorno mandados na consulta (o resto é simplificado).</summary>
    public const int MaxPolygonPoints = 200;

    private const string EspacoNatural = "espaço natural";
    private const string EspacoPublico = "espaço público";
    private const string Estabelecimento = "estabelecimento";
    private const string OrgaoGoverno = "órgão do governo";

    private static readonly HashSet<string> NaturalValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "peak", "beach", "cave_entrance", "spring", "bay", "cliff", "rock", "hill", "volcano", "wetland", "valley"
    };

    private static readonly HashSet<string> GovernmentAmenities = new(StringComparer.OrdinalIgnoreCase)
    {
        "townhall", "police", "fire_station", "post_office", "courthouse", "prison", "customs"
    };

    private static readonly HashSet<string> PublicAmenities = new(StringComparer.OrdinalIgnoreCase)
    {
        "school", "kindergarten", "college", "university", "hospital", "clinic", "library", "place_of_worship",
        "community_centre", "social_facility", "arts_centre", "public_bookcase", "marketplace", "bus_station", "ferry_terminal"
    };

    /// <summary>Amenidades que não são lugares para o mapa do território (mobiliário urbano, vagas...).</summary>
    private static readonly HashSet<string> IgnoredAmenities = new(StringComparer.OrdinalIgnoreCase)
    {
        "parking", "parking_space", "parking_entrance", "bicycle_parking", "motorcycle_parking", "bench", "waste_basket",
        "waste_disposal", "recycling", "vending_machine", "telephone", "toilets", "shelter", "drinking_water", "atm",
        "fountain", "clock", "grit_bin", "post_box", "charging_station", "taxi", "loading_dock", "hunting_stand"
    };

    private static readonly HashSet<string> PublicTourism = new(StringComparer.OrdinalIgnoreCase)
    {
        "viewpoint", "attraction", "picnic_site", "information", "artwork"
    };

    private static readonly HashSet<string> BusinessTourism = new(StringComparer.OrdinalIgnoreCase)
    {
        "hotel", "guest_house", "hostel", "motel", "camp_site", "caravan_site", "chalet", "apartment", "museum", "gallery", "theme_park", "zoo", "aquarium"
    };

    private static readonly HashSet<string> PublicLeisure = new(StringComparer.OrdinalIgnoreCase)
    {
        "park", "playground", "pitch", "sports_centre", "stadium", "garden", "track", "dog_park", "common", "recreation_ground"
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<OverpassPlacesConnector> _logger;
    private readonly IReadOnlyList<string> _endpoints;
    private readonly WikimediaImageResolver? _wikimedia;

    public OverpassPlacesConnector(
        HttpClient httpClient,
        ILogger<OverpassPlacesConnector> logger,
        DataSourcesOptions? options = null,
        WikimediaImageResolver? wikimedia = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _endpoints = (options ?? new DataSourcesOptions()).EffectiveOverpassEndpoints;
        _wikimedia = wikimedia;
    }

    public string SourceCode => ExternalDataSourceCatalog.OpenStreetMap;

    public async Task<IReadOnlyList<ExternalPlace>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken)
    {
        var query = BuildQuery(territory, defaultRadiusKm);
        var failures = new List<string>();
        foreach (var endpoint in _endpoints)
        {
            try
            {
                using var content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("data", query) });
                using var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    // 429/502/504 são comuns nos servidores públicos: tenta o próximo.
                    _logger.LogWarning("Overpass {Endpoint} HTTP {StatusCode} for territory {TerritoryId}", endpoint, response.StatusCode, territory.Id);
                    failures.Add($"{new Uri(endpoint).Host}: HTTP {(int)response.StatusCode}");
                    continue;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                IReadOnlyList<ExternalPlace> places;
                using (var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken))
                    places = Parse(document.RootElement);
                // Foto e descrição do Wikimedia quando o lugar aponta para elas (falha não derruba a importação).
                return _wikimedia is null ? places : await _wikimedia.EnrichAsync(places, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException
                                       || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogWarning(ex, "Overpass {Endpoint} failed for territory {TerritoryId}", endpoint, territory.Id);
                failures.Add($"{new Uri(endpoint).Host}: {(ex is OperationCanceledException ? "timeout" : ex.GetType().Name)}");
            }
        }

        throw new HttpRequestException($"All Overpass servers failed ({string.Join("; ", failures)}).");
    }

    /// <summary>Consulta Overpass QL recortada pelo território (separada para teste).</summary>
    public static string BuildQuery(Territory territory, double defaultRadiusKm)
    {
        string area;
        if (territory.BoundaryPolygon is { Count: >= 3 } polygon)
        {
            var points = Simplify(polygon, MaxPolygonPoints);
            var poly = string.Join(' ', points.Select(p =>
                $"{p.Latitude.ToString("0.######", CultureInfo.InvariantCulture)} {p.Longitude.ToString("0.######", CultureInfo.InvariantCulture)}"));
            area = $"(poly:\"{poly}\")";
        }
        else
        {
            var radiusMeters = (int)Math.Round((territory.RadiusKm ?? defaultRadiusKm) * 1000);
            area = string.Create(CultureInfo.InvariantCulture,
                $"(around:{radiusMeters},{territory.Latitude:0.######},{territory.Longitude:0.######})");
        }

        var sb = new StringBuilder();
        sb.Append("[out:json][timeout:90];\n(\n");
        foreach (var filter in new[]
                 {
                     "[\"waterway\"=\"waterfall\"]",
                     "[\"natural\"]",
                     "[\"tourism\"]",
                     "[\"leisure\"~\"^(park|nature_reserve|playground|pitch|sports_centre|stadium|garden|recreation_ground)$\"]",
                     "[\"amenity\"]",
                     "[\"shop\"]",
                     "[\"office\"=\"government\"]",
                     "[\"boundary\"=\"protected_area\"]"
                 })
        {
            sb.Append("  nwr").Append(filter).Append("[\"name\"]").Append(area).Append(";\n");
        }

        sb.Append(");\nout center tags 5000;");
        return sb.ToString();
    }

    /// <summary>Lê a resposta da Overpass (elementos com tags e centro).</summary>
    public static IReadOnlyList<ExternalPlace> Parse(JsonElement root)
    {
        var places = new List<ExternalPlace>();
        if (!root.TryGetProperty("elements", out var elements) || elements.ValueKind != JsonValueKind.Array)
        {
            return places;
        }

        foreach (var element in elements.EnumerateArray())
        {
            if (!element.TryGetProperty("tags", out var tagsElement) || tagsElement.ValueKind != JsonValueKind.Object)
                continue;

            var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tag in tagsElement.EnumerateObject())
            {
                if (tag.Value.ValueKind == JsonValueKind.String)
                    tags[tag.Name] = tag.Value.GetString()!;
            }

            var name = tags.GetValueOrDefault("name");
            if (string.IsNullOrWhiteSpace(name))
                continue;

            var category = Categorize(tags);
            if (category is null)
                continue;

            if (!TryGetPosition(element, out var lat, out var lng))
                continue;

            var type = element.TryGetProperty("type", out var t) ? t.GetString() : null;
            var id = element.TryGetProperty("id", out var i) && i.TryGetInt64(out var idValue) ? idValue : 0;
            if (type is null || id == 0)
                continue;

            places.Add(new ExternalPlace($"{type}/{id}", name.Trim(), category, lat, lng, Kind(tags), Details(tags)));
        }

        return places;
    }

    /// <summary>
    /// Descrição, foto, endereço, telefone, site e horário que o OSM tem do lugar; nulo quando não tem nada.
    /// A foto pode vir como arquivo do Commons (resolvido depois, com crédito) ou URL direta.
    /// </summary>
    public static ExternalPlaceDetails? Details(IReadOnlyDictionary<string, string> tags)
    {
        string? Tag(params string[] keys)
        {
            foreach (var key in keys)
                if (tags.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            return null;
        }

        string? commonsFile = null, imageUrl = null, imageCredit = null;
        var image = Tag("image");
        if (image is not null)
        {
            var commonsMark = image.IndexOf("commons.wikimedia.org/wiki/", StringComparison.OrdinalIgnoreCase);
            if (image.StartsWith("File:", StringComparison.OrdinalIgnoreCase))
                commonsFile = image;
            else if (commonsMark >= 0)
                commonsFile = Uri.UnescapeDataString(image[(commonsMark + "commons.wikimedia.org/wiki/".Length)..]);
            else if (image.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                     Uri.TryCreate(image, UriKind.Absolute, out var imageUri) &&
                     new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(Path.GetExtension(imageUri.AbsolutePath), StringComparer.OrdinalIgnoreCase))
            {
                imageUrl = image;
                imageCredit = "Foto: " + imageUri.Host + " · via OpenStreetMap";
            }
        }

        var commons = Tag("wikimedia_commons");
        if (commonsFile is null && commons is not null && commons.StartsWith("File:", StringComparison.OrdinalIgnoreCase))
            commonsFile = commons;

        var wikidata = Tag("wikidata");
        if (wikidata is not null && !WikidataId().IsMatch(wikidata))
            wikidata = null;

        var details = new ExternalPlaceDetails(
            Description: Tag("description:pt", "description"),
            ImageUrl: imageUrl,
            ImageCredit: imageCredit,
            Address: Address(tags),
            Phone: Tag("phone", "contact:phone", "contact:mobile", "contact:whatsapp", "mobile"),
            Website: Website(Tag("website", "contact:website", "url"), Tag("contact:instagram", "instagram")),
            OpeningHours: Tag("opening_hours"),
            WikidataId: wikidata,
            CommonsFile: commonsFile);

        return details.IsEmpty && details.WikidataId is null && details.CommonsFile is null ? null : details;
    }

    /// <summary>"Rua X, 123 – Bairro" a partir das tags addr:*.</summary>
    public static string? Address(IReadOnlyDictionary<string, string> tags)
    {
        string? Tag(string key) => tags.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        var street = Tag("addr:street") ?? Tag("addr:place");
        if (street is null)
            return Tag("addr:full");
        var line = Tag("addr:housenumber") is { } number ? $"{street}, {number}" : street;
        var district = Tag("addr:suburb") ?? Tag("addr:neighbourhood") ?? Tag("addr:quarter");
        return district is null ? line : $"{line} – {district}";
    }

    private static string? Website(string? website, string? instagram)
    {
        static string? Http(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var v = value.Trim();
            if (!v.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !v.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                v = "https://" + v;
            return Uri.TryCreate(v, UriKind.Absolute, out var uri) && uri.Host.Contains('.') ? uri.ToString() : null;
        }

        if (Http(website) is { } site)
            return site;
        if (string.IsNullOrWhiteSpace(instagram))
            return null;
        var handle = instagram.Trim();
        return handle.Contains("instagram.com", StringComparison.OrdinalIgnoreCase)
            ? Http(handle)
            : Http("https://instagram.com/" + handle.TrimStart('@'));
    }

    [System.Text.RegularExpressions.GeneratedRegex("^Q[0-9]+$")]
    private static partial System.Text.RegularExpressions.Regex WikidataId();

    /// <summary>Categoria do mapa do Arah a partir das tags do OSM; nulo quando não é um lugar para o mapa.</summary>
    public static string? Categorize(IReadOnlyDictionary<string, string> tags)
    {
        string? Tag(string key) => tags.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

        if (Tag("waterway") == "waterfall") return EspacoNatural;
        if (Tag("boundary") == "protected_area" || Tag("leisure") == "nature_reserve") return EspacoNatural;
        if (Tag("natural") is { } natural && NaturalValues.Contains(natural)) return EspacoNatural;

        if (Tag("office") == "government") return OrgaoGoverno;
        if (Tag("amenity") is { } amenity)
        {
            if (IgnoredAmenities.Contains(amenity)) return null;
            if (GovernmentAmenities.Contains(amenity)) return OrgaoGoverno;
            if (PublicAmenities.Contains(amenity)) return EspacoPublico;
            return Estabelecimento;
        }

        if (Tag("tourism") is { } tourism)
        {
            if (PublicTourism.Contains(tourism)) return EspacoPublico;
            if (BusinessTourism.Contains(tourism)) return Estabelecimento;
        }

        if (Tag("leisure") is { } leisure && PublicLeisure.Contains(leisure)) return EspacoPublico;
        if (Tag("shop") is not null) return Estabelecimento;

        return null;
    }

    /// <summary>Tipo específico do lugar (ícone e filtro do mapa) a partir das tags do OSM.</summary>
    public static string? Kind(IReadOnlyDictionary<string, string> tags)
    {
        string? Tag(string key) => tags.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToLowerInvariant() : null;

        if (Tag("waterway") == "waterfall") return MapPlaceKind.Waterfall;
        switch (Tag("natural"))
        {
            case "beach" or "bay": return MapPlaceKind.Beach;
            case "peak" or "hill" or "volcano" or "cliff" or "rock": return MapPlaceKind.Peak;
            case { } natural when NaturalValues.Contains(natural): return MapPlaceKind.Nature;
        }

        if (Tag("boundary") == "protected_area" || Tag("leisure") == "nature_reserve") return MapPlaceKind.Nature;

        switch (Tag("tourism"))
        {
            case "viewpoint": return MapPlaceKind.Viewpoint;
            case "camp_site" or "caravan_site": return MapPlaceKind.Camping;
            case "hotel" or "guest_house" or "hostel" or "motel" or "chalet" or "apartment": return MapPlaceKind.Lodging;
            case "attraction" or "museum" or "gallery" or "theme_park" or "zoo" or "aquarium" or "artwork" or "picnic_site": return MapPlaceKind.Attraction;
        }

        if (Tag("office") == "government") return MapPlaceKind.Government;
        switch (Tag("amenity"))
        {
            case "restaurant" or "fast_food" or "cafe" or "bar" or "pub" or "ice_cream" or "food_court" or "biergarten": return MapPlaceKind.Food;
            case "pharmacy" or "hospital" or "clinic" or "doctors" or "dentist" or "veterinary": return MapPlaceKind.Health;
            case "school" or "kindergarten" or "college" or "university" or "library": return MapPlaceKind.School;
            case "place_of_worship": return MapPlaceKind.Worship;
            case "townhall" or "police" or "fire_station" or "post_office" or "courthouse": return MapPlaceKind.Government;
            case "bank" or "bureau_de_change": return MapPlaceKind.Bank;
            case "fuel": return MapPlaceKind.Fuel;
            case "marketplace": return MapPlaceKind.Shop;
            case { }: return MapPlaceKind.Service;
        }

        switch (Tag("leisure"))
        {
            case "park" or "garden" or "playground" or "common" or "recreation_ground" or "dog_park": return MapPlaceKind.Park;
            case "pitch" or "sports_centre" or "stadium" or "track": return MapPlaceKind.Sport;
        }

        return Tag("shop") switch
        {
            "bakery" or "butcher" or "deli" or "pastry" or "confectionery" => MapPlaceKind.Food,
            { } => MapPlaceKind.Shop,
            null => null
        };
    }

    private static bool TryGetPosition(JsonElement element, out double lat, out double lng)
    {
        lat = lng = 0;
        var source = element;
        if (element.TryGetProperty("center", out var center) && center.ValueKind == JsonValueKind.Object)
            source = center;

        return source.TryGetProperty("lat", out var latElement) && latElement.TryGetDouble(out lat)
               && source.TryGetProperty("lon", out var lonElement) && lonElement.TryGetDouble(out lng);
    }

    /// <summary>Reduz o contorno pegando pontos a passos iguais (a consulta tem limite de tamanho).</summary>
    private static IReadOnlyList<TerritoryBoundaryPoint> Simplify(IReadOnlyList<TerritoryBoundaryPoint> polygon, int max)
    {
        if (polygon.Count <= max)
            return polygon;

        var step = (double)polygon.Count / max;
        var result = new List<TerritoryBoundaryPoint>(max);
        for (var k = 0; k < max; k++)
            result.Add(polygon[(int)(k * step)]);
        return result;
    }
}
