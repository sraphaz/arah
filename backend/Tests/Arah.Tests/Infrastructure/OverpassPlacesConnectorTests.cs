using System.Text.Json;
using Arah.Domain.Territories;
using Arah.Infrastructure.DataSources;
using Arah.Modules.Map.Domain;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Conector do OpenStreetMap (Overpass): consulta recortada, leitura e categorias do mapa.</summary>
public sealed class OverpassPlacesConnectorTests
{
    private static Territory TerritoryWith(IReadOnlyList<TerritoryBoundaryPoint>? polygon = null, double? radiusKm = null) => new(
        Guid.NewGuid(), null, "Socorro", null, TerritoryStatus.Active, "Socorro", "SP", -22.5911, -46.5289, DateTime.UtcNow,
        radiusKm, polygon);

    [Fact]
    public void BuildQuery_WithoutBoundary_UsesTheRadiusAroundTheCenter()
    {
        var query = OverpassPlacesConnector.BuildQuery(TerritoryWith(radiusKm: 2.5), 3);

        Assert.Contains("(around:2500,-22.5911,-46.5289)", query);
        Assert.Contains("nwr[\"waterway\"=\"waterfall\"][\"name\"]", query);
        Assert.StartsWith("[out:json]", query);
        Assert.EndsWith("out center tags 5000;", query);
    }

    [Fact]
    public void BuildQuery_WithBoundary_UsesThePolygon_SimplifiedToTheLimit()
    {
        var polygon = Enumerable.Range(0, 1000)
            .Select(i => new TerritoryBoundaryPoint(-22.5 - i * 0.0001, -46.5 - i * 0.0001))
            .ToList();

        var query = OverpassPlacesConnector.BuildQuery(TerritoryWith(polygon), 3);

        Assert.Contains("(poly:\"-22.5 -46.5 ", query);
        var poly = query.Split("poly:\"")[1].Split('"')[0];
        Assert.Equal(OverpassPlacesConnector.MaxPolygonPoints * 2, poly.Split(' ').Length);
    }

    [Theory]
    [InlineData("waterway", "waterfall", "espaço natural")]
    [InlineData("natural", "beach", "espaço natural")]
    [InlineData("tourism", "viewpoint", "espaço público")]
    [InlineData("tourism", "guest_house", "estabelecimento")]
    [InlineData("amenity", "restaurant", "estabelecimento")]
    [InlineData("amenity", "school", "espaço público")]
    [InlineData("amenity", "townhall", "órgão do governo")]
    [InlineData("office", "government", "órgão do governo")]
    [InlineData("leisure", "park", "espaço público")]
    [InlineData("shop", "bakery", "estabelecimento")]
    public void Categorize_MapsOsmTagsToMapCategories(string key, string value, string expected)
    {
        var category = OverpassPlacesConnector.Categorize(new Dictionary<string, string> { [key] = value, ["name"] = "X" });

        Assert.Equal(expected, category);
        Assert.True(MapEntityCategory.TryNormalize(category, out _));
    }

    [Theory]
    [InlineData("amenity", "parking")]
    [InlineData("amenity", "bench")]
    [InlineData("natural", "tree")]
    [InlineData("highway", "bus_stop")]
    public void Categorize_IgnoresWhatIsNotAPlaceForTheMap(string key, string value) =>
        Assert.Null(OverpassPlacesConnector.Categorize(new Dictionary<string, string> { [key] = value }));

    [Theory]
    [InlineData("waterway", "waterfall", "waterfall")]
    [InlineData("natural", "beach", "beach")]
    [InlineData("natural", "peak", "peak")]
    [InlineData("tourism", "viewpoint", "viewpoint")]
    [InlineData("tourism", "guest_house", "lodging")]
    [InlineData("tourism", "camp_site", "camping")]
    [InlineData("amenity", "restaurant", "food")]
    [InlineData("shop", "bakery", "food")]
    [InlineData("shop", "supermarket", "shop")]
    [InlineData("amenity", "pharmacy", "health")]
    [InlineData("amenity", "place_of_worship", "worship")]
    [InlineData("amenity", "townhall", "government")]
    [InlineData("leisure", "park", "park")]
    [InlineData("amenity", "fuel", "fuel")]
    public void Kind_GivesTheSpecificTypeForTheMapIcon(string key, string value, string expected) =>
        Assert.Equal(expected, OverpassPlacesConnector.Kind(new Dictionary<string, string> { [key] = value }));

    [Fact]
    public void Parse_ReadsNodesAndWaysWithCenter_AndSkipsUnnamed()
    {
        const string json = """
            {"elements":[
              {"type":"node","id":101,"lat":-22.6,"lon":-46.5,"tags":{"waterway":"waterfall","name":"Cachoeira A"}},
              {"type":"way","id":202,"center":{"lat":-22.61,"lon":-46.51},"tags":{"amenity":"restaurant","name":" Restaurante B "}},
              {"type":"node","id":303,"lat":-22.6,"lon":-46.5,"tags":{"amenity":"restaurant"}},
              {"type":"node","id":404,"lat":-22.6,"lon":-46.5,"tags":{"amenity":"parking","name":"Estacionamento"}}
            ]}
            """;
        using var doc = JsonDocument.Parse(json);

        var places = OverpassPlacesConnector.Parse(doc.RootElement);

        Assert.Equal(2, places.Count);
        Assert.Equal("node/101", places[0].ExternalId);
        Assert.Equal("espaço natural", places[0].Category);
        Assert.Equal(MapPlaceKind.Waterfall, places[0].Kind);
        Assert.Equal("way/202", places[1].ExternalId);
        Assert.Equal("Restaurante B", places[1].Name);
        Assert.Equal(-22.61, places[1].Latitude);
        Assert.Equal(MapPlaceKind.Food, places[1].Kind);
    }
}
