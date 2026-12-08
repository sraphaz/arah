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

    [Fact]
    public void Details_ReadsAddressPhoneSiteHoursDescriptionAndPhoto()
    {
        var tags = new Dictionary<string, string>
        {
            ["name"] = "Pousada Boa Vista",
            ["tourism"] = "guest_house",
            ["addr:street"] = "Rua Coronel Bento",
            ["addr:housenumber"] = "120",
            ["addr:suburb"] = "Centro",
            ["contact:phone"] = "+55 19 3895-0000",
            ["contact:instagram"] = "@pousadaboavista",
            ["opening_hours"] = "Mo-Su 08:00-20:00",
            ["description"] = "Pousada com vista para a serra.",
            ["wikimedia_commons"] = "File:Pousada Boa Vista.jpg",
            ["wikidata"] = "Q123",
        };

        var details = OverpassPlacesConnector.Details(tags)!;

        Assert.Equal("Rua Coronel Bento, 120 – Centro", details.Address);
        Assert.Equal("+55 19 3895-0000", details.Phone);
        Assert.Equal("https://instagram.com/pousadaboavista", details.Website);
        Assert.Equal("Mo-Su 08:00-20:00", details.OpeningHours);
        Assert.Equal("Pousada com vista para a serra.", details.Description);
        Assert.Equal("File:Pousada Boa Vista.jpg", details.CommonsFile);
        Assert.Equal("Q123", details.WikidataId);
        Assert.Null(details.ImageUrl); // a foto do Commons é resolvida depois, com crédito
    }

    [Fact]
    public void Details_DirectPhotoUrl_GetsTheHostAsCredit_AndNothingMeansNull()
    {
        var withPhoto = OverpassPlacesConnector.Details(new Dictionary<string, string>
        {
            ["image"] = "https://exemplo.com.br/fotos/fachada.jpg",
            ["website"] = "padaria.com.br",
        })!;
        Assert.Equal("https://exemplo.com.br/fotos/fachada.jpg", withPhoto.ImageUrl);
        Assert.Equal("Foto: exemplo.com.br · via OpenStreetMap", withPhoto.ImageCredit);
        Assert.Equal("https://padaria.com.br/", withPhoto.Website);

        Assert.Null(OverpassPlacesConnector.Details(new Dictionary<string, string> { ["name"] = "Só o nome", ["shop"] = "bakery" }));
        Assert.Null(OverpassPlacesConnector.Details(new Dictionary<string, string> { ["image"] = "http://inseguro.com/a.jpg", ["wikidata"] = "não é id" }));
    }

    [Fact]
    public void Parse_KeepsTheDetailsWithThePlace()
    {
        using var doc = JsonDocument.Parse("""
            {"elements":[{"type":"node","id":7,"lat":-22.59,"lon":-46.52,
              "tags":{"name":"Restaurante da Serra","amenity":"restaurant","addr:street":"Av. Brasil","phone":"19 3895-1111"}}]}
            """);

        var place = Assert.Single(OverpassPlacesConnector.Parse(doc.RootElement));

        Assert.Equal("Av. Brasil", place.Details!.Address);
        Assert.Equal("19 3895-1111", place.Details.Phone);
    }
}
