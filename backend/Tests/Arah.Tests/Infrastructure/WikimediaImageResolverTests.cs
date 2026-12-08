using System.Net;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services.DataSources;
using Arah.Infrastructure.DataSources;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Foto pública e descrição dos lugares pelo Wikidata/Commons, com o crédito da foto.</summary>
public sealed class WikimediaImageResolverTests
{
    private const string WikidataJson = """
        {"entities":{"Q42":{"claims":{"P18":[{"mainsnak":{"datavalue":{"value":"Igreja Matriz de Socorro.jpg"}}}]},
          "descriptions":{"pt":{"value":"igreja em Socorro, São Paulo"}}}}}
        """;

    private const string CommonsJson = """
        {"query":{"pages":[{"title":"File:Igreja Matriz de Socorro.jpg","imageinfo":[{
          "thumburl":"https://upload.wikimedia.org/wikipedia/commons/thumb/a/ab/Igreja.jpg/800px-Igreja.jpg",
          "url":"https://upload.wikimedia.org/wikipedia/commons/a/ab/Igreja.jpg",
          "extmetadata":{"Artist":{"value":"<a href=\"//commons.wikimedia.org/wiki/User:Fulano\">Fulano de Tal</a>"},
                         "LicenseShortName":{"value":"CC BY-SA 4.0"}}}]}]}}
        """;

    private const string GeoSearchJson = """
        {"query":{"geosearch":[{"title":"File:Rua qualquer.jpg"},{"title":"File:Igreja Matriz de Socorro.jpg"}]}}
        """;

    private sealed class FakeHandler : HttpMessageHandler
    {
        public List<string> Requests { get; } = new();
        public bool Fail { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            Requests.Add(url);
            if (Fail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway));
            var body = url.Contains("wikidata") ? WikidataJson : url.Contains("geosearch") ? GeoSearchJson : CommonsJson;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    private static (WikimediaImageResolver Resolver, FakeHandler Handler) Create(bool enabled = true)
    {
        var handler = new FakeHandler();
        var resolver = new WikimediaImageResolver(new HttpClient(handler), NullLogger<WikimediaImageResolver>.Instance,
            new DataSourcesOptions { EnrichPlaceImages = enabled });
        return (resolver, handler);
    }

    private static ExternalPlace Place(ExternalPlaceDetails? details, string kind = "worship", string name = "Igreja Matriz") =>
        new("node/1", name, "espaço público", -22.59, -46.52, kind, details);

    [Fact]
    public async Task Enrich_WikidataItem_GetsPhotoThumbnailCreditAndDescription()
    {
        var (resolver, handler) = Create();

        var result = await resolver.EnrichAsync(new[] { Place(new ExternalPlaceDetails(WikidataId: "Q42")) }, CancellationToken.None);

        var details = result.Single().Details!;
        Assert.Equal("https://upload.wikimedia.org/wikipedia/commons/thumb/a/ab/Igreja.jpg/800px-Igreja.jpg", details.ImageUrl);
        Assert.Equal("Foto: Fulano de Tal · CC BY-SA 4.0 · Wikimedia Commons", details.ImageCredit);
        Assert.Equal("Igreja em Socorro, São Paulo", details.Description);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("ids=Q42", handler.Requests[0]);
        Assert.Contains("titles=File%3AIgreja%20Matriz%20de%20Socorro.jpg", handler.Requests[1]);
    }

    [Fact]
    public async Task Enrich_KeepsWhatOsmAlreadySays_AndSkipsPlacesWithoutPointers()
    {
        var (resolver, handler) = Create();
        var places = new[]
        {
            Place(new ExternalPlaceDetails(Description: "Descrição do OSM.", CommonsFile: "File:Igreja_Matriz_de_Socorro.jpg")),
            Place(new ExternalPlaceDetails(Phone: "19 3895-0000"), kind: "shop"),
            Place(null, kind: "food"),
        };

        var result = await resolver.EnrichAsync(places, CancellationToken.None);

        Assert.Equal("Descrição do OSM.", result[0].Details!.Description);
        Assert.NotNull(result[0].Details!.ImageUrl);
        Assert.Null(result[1].Details!.ImageUrl);
        Assert.Null(result[2].Details);
        Assert.Single(handler.Requests); // só o Commons: ninguém precisava do Wikidata
    }

    [Fact]
    public async Task Enrich_WhenWikimediaFails_PlacesComeBackWithoutPhoto()
    {
        var (resolver, handler) = Create();
        handler.Fail = true;
        var places = new[] { Place(new ExternalPlaceDetails(WikidataId: "Q42", Phone: "19 3895-0000")) };

        var result = await resolver.EnrichAsync(places, CancellationToken.None);

        Assert.Same(places[0], result[0]);
    }

    [Fact]
    public async Task Enrich_Disabled_DoesNotCallWikimedia()
    {
        var (resolver, handler) = Create(enabled: false);

        await resolver.EnrichAsync(new[] { Place(new ExternalPlaceDetails(WikidataId: "Q42")) }, CancellationToken.None);

        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("File:Igreja_matriz.jpg", "Igreja matriz.jpg")]
    [InlineData("Arquivo:cachoeira.JPG", "Cachoeira.JPG")]
    [InlineData("Ponte velha.png", "Ponte velha.png")]
    public void NormalizeFile_MatchesTheCommonsTitle(string input, string expected) =>
        Assert.Equal(expected, WikimediaImageResolver.NormalizeFile(input));

    [Fact]
    public void ParseCommons_IgnoresPagesWithoutImage()
    {
        using var doc = JsonDocument.Parse("""{"query":{"pages":[{"title":"File:Nada.jpg","missing":true}]}}""");
        Assert.Empty(WikimediaImageResolver.ParseCommons(doc.RootElement));
    }

    [Fact]
    public async Task Enrich_LandmarkWithoutPointers_FindsAPhotoTakenNearbyThatNamesIt_ShopDoesNot()
    {
        var (resolver, handler) = Create();
        var places = new[]
        {
            Place(null, kind: "worship", name: "Igreja Matriz de Socorro"),
            Place(new ExternalPlaceDetails(Phone: "19 3895-0000"), kind: "shop", name: "Mercado Matriz"),
        };

        var result = await resolver.EnrichAsync(places, CancellationToken.None);

        Assert.Equal("https://upload.wikimedia.org/wikipedia/commons/thumb/a/ab/Igreja.jpg/800px-Igreja.jpg", result[0].Details!.ImageUrl);
        Assert.Null(result[1].Details!.ImageUrl);
        Assert.Single(handler.Requests, r => r.Contains("geosearch"));
    }

    [Theory]
    [InlineData("Cachoeira dos Sonhos", "File:Cachoeira dos Sonhos - Socorro SP.jpg", true)]
    [InlineData("Igreja Matriz Nossa Senhora do Perpétuo Socorro", "File:Matriz do Perpetuo Socorro.JPG", true)]
    [InlineData("Igreja Matriz Nossa Senhora do Perpétuo Socorro", "File:Vista de Socorro.jpg", false)]
    [InlineData("Cachoeira dos Sonhos", "File:Cachoeira dos Sonhos.svg", false)]
    [InlineData("Praça", "File:Praça.jpg", false)]
    public void MatchNearbyFile_NeedsTheWordsThatIdentifyThePlace(string place, string file, bool matches) =>
        Assert.Equal(matches ? file : null, WikimediaImageResolver.MatchNearbyFile(place, new[] { file }));
}
