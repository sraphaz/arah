using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services;
using Arah.Application.Services.DataSources;
using Arah.Domain.DataSources;
using Arah.Domain.Feed;
using Arah.Domain.Territories;
using Arah.Infrastructure.DataSources;
using Arah.Infrastructure.Geo;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Map.Domain;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Abstractions;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Só roda com <c>ARAH_LIVE_SMOKE=1</c> (workflow "Fontes de dados — teste ao vivo"): no CI normal
/// fica pulado, porque depende da internet e de serviços de terceiros.
/// </summary>
public sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("ARAH_LIVE_SMOKE") != "1")
            Skip = "Teste ao vivo: defina ARAH_LIVE_SMOKE=1 (workflow data-sources-live).";
    }
}

/// <summary>
/// Teste ao vivo em Socorro (SP): contorno real do IBGE, lugares reais do OpenStreetMap, focos do INPE
/// e avisos do INMET, passando pelo serviço como em produção. Escreve um resumo no job do GitHub.
/// </summary>
[Trait("Category", "LiveSmoke")]
public sealed class DataSourcesLiveSmokeTests
{
    private const string UserAgent = "ArahPlatform/1.0 (territory-seeding live smoke; github.com/sraphaz/arah)";
    private readonly ITestOutputHelper _output;

    public DataSourcesLiveSmokeTests(ITestOutputHelper output) => _output = output;

    private static HttpClient Client(string baseUrl, int timeoutSeconds = 180)
    {
        var client = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        client.DefaultRequestHeaders.Add("User-Agent", UserAgent);
        return client;
    }

    [LiveFact]
    public async Task Socorro_GetsRealPlacesWithIconsAndRealOfficialAlerts()
    {
        var ct = CancellationToken.None;
        var report = new StringBuilder("## Fontes de dados — Socorro (SP), ao vivo\n\n");

        // 1. Contorno oficial do IBGE (como na criação do território).
        var ibge = new IbgeBoundaryResolver(Client("https://servicodados.ibge.gov.br/api/"), NullLogger<IbgeBoundaryResolver>.Instance);
        var boundary = await ibge.ResolveByCityAsync("Socorro", "SP", ct);
        Assert.NotNull(boundary);
        report.AppendLine($"- Contorno IBGE: município {boundary!.IbgeCode}, {boundary.BoundaryPolygon.Count} pontos");

        var territory = new Territory(
            Guid.NewGuid(), null, "Socorro", "Teste ao vivo", TerritoryStatus.Active, "Socorro", "SP",
            boundary.CentroidLatitude, boundary.CentroidLongitude, DateTime.UtcNow, null, boundary.BoundaryPolygon);

        // 2. Serviço como em produção (memória no lugar do banco), com os conectores reais.
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        shared.Territories.Clear(); // só Socorro: o agendador roda os territórios ativos
        shared.Territories.Add(territory);
        var map = new InMemoryMapRepository(data);
        var feed = new InMemoryFeedRepository(data);
        var anchors = new InMemoryPostGeoAnchorRepository(data);
        var membership = new InMemoryTerritoryMembershipRepository(shared);
        var access = new AccessEvaluator(
            membership,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(membership, new InMemoryMembershipSettingsRepository(shared), new InMemoryUserRepository(shared), new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var store = new InMemoryTerritoryDataSourceStore();
        var service = new TerritoryDataSourceService(
            store,
            new InMemoryTerritoryRepository(shared),
            map,
            new IPlacesSourceConnector[] { new OverpassPlacesConnector(Client("https://overpass.private.coffee/"), NullLogger<OverpassPlacesConnector>.Instance,
                wikimedia: new WikimediaImageResolver(Client("https://www.wikidata.org/"), NullLogger<WikimediaImageResolver>.Instance)) },
            access,
            new InMemoryAuditLogger(data),
            new InMemoryUnitOfWork(),
            new DataSourcesOptions { MaxRunsPerTick = 10 },
            alertConnectors: new IAlertsSourceConnector[]
            {
                new InpeQueimadasConnector(Client("https://dataserver-coids.inpe.br/queimadas/queimadas/focos/csv/diario/Brasil/"), NullLogger<InpeQueimadasConnector>.Instance),
                new InmetAvisosConnector(Client("https://apiprevmet3.inmet.gov.br/"), NullLogger<InmetAvisosConnector>.Instance)
            },
            feed: feed,
            anchors: anchors);

        var ran = await service.RunDueAsync(DateTime.UtcNow, ct);
        report.AppendLine($"- Fontes que rodaram: {ran}");
        foreach (var code in new[] { ExternalDataSourceCatalog.OpenStreetMap, ExternalDataSourceCatalog.InpeQueimadas, ExternalDataSourceCatalog.InmetAvisos })
        {
            var s = await store.GetSettingAsync(territory.Id, code, ct);
            report.AppendLine($"  - `{code}`: {s?.LastStatus ?? "não rodou"}, {s?.LastItemCount ?? 0} novos{(s?.LastError is { } e ? $" — erro: {e}" : string.Empty)}");
        }

        // 3. Lugares no mapa, públicos, com o tipo (ícone e filtro).
        var mapService = new MapService(map, access, new InMemoryAuditLogger(data), new InMemoryUserBlockRepository(data),
            new InMemoryMapEntityRelationRepository(data), new InMemoryUnitOfWork(), dataSources: service);
        var visible = await mapService.ListEntitiesAsync(territory.Id, null, ct);
        report.AppendLine($"\n### Mapa: {visible.Count} lugares visíveis para quem não está logado\n");
        report.AppendLine("| Tipo (ícone) | Lugares | Exemplos |");
        report.AppendLine("| --- | ---: | --- |");
        foreach (var group in visible.GroupBy(e => e.Kind ?? "(sem tipo)").OrderByDescending(g => g.Count()))
        {
            var examples = string.Join(", ", group.Select(e => e.Name).Distinct().Take(4));
            report.AppendLine($"| {group.Key} | {group.Count()} | {examples} |");
        }

        // 3b. Detalhes ao tocar no pin: foto pública (Wikimedia), descrição, endereço, telefone, site, horário.
        var details = new Dictionary<Guid, MapPlaceDetails>();
        foreach (var e in visible)
            if (await service.GetPlaceDetailsAsync(territory.Id, e.Id, null, ct) is { } d)
                details[e.Id] = d;
        report.AppendLine($"\n### Detalhes: {details.Count} lugares com algo além do nome\n");
        report.AppendLine($"- Com foto: {details.Values.Count(d => d.ImageUrl is not null)}");
        report.AppendLine($"- Com descrição: {details.Values.Count(d => d.Description is not null)}");
        report.AppendLine($"- Com endereço: {details.Values.Count(d => d.Address is not null)}");
        report.AppendLine($"- Com telefone: {details.Values.Count(d => d.Phone is not null)}");
        report.AppendLine($"- Com site ou Instagram: {details.Values.Count(d => d.Website is not null)}");
        report.AppendLine($"- Com horário: {details.Values.Count(d => d.OpeningHours is not null)}");
        foreach (var (id, d) in details.Where(x => x.Value.ImageUrl is not null).Take(8))
            report.AppendLine($"  - {visible.First(e => e.Id == id).Name}: [foto]({d.ImageUrl}) — {d.ImageCredit}");

        // 3c. Diagnóstico das fotos: o que o Commons tem perto dos pontos de referência (e se casou pelo nome).
        report.AppendLine("\n#### Fotos do Commons perto dos pontos de referência\n");
        using (var commons = Client("https://commons.wikimedia.org/"))
        {
            foreach (var landmark in visible.Where(e => e.Kind is not null && WikimediaImageResolver.LandmarkKinds.Contains(e.Kind)).Take(12))
            {
                try
                {
                    var url = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                        $"https://commons.wikimedia.org/w/api.php?action=query&format=json&formatversion=2&list=geosearch&gsnamespace=6&gsradius=200&gslimit=30&gscoord={landmark.Latitude:0.######}%7C{landmark.Longitude:0.######}");
                    using var response = await commons.GetAsync(url, ct);
                    var body = await response.Content.ReadAsStringAsync(ct);
                    if (!body.TrimStart().StartsWith('{'))
                    {
                        report.AppendLine($"- {landmark.Name}: HTTP {(int)response.StatusCode}, resposta não é JSON: {body.Trim()[..Math.Min(160, body.Trim().Length)]}");
                        continue;
                    }

                    using var doc = JsonDocument.Parse(body);
                    var titles = WikimediaImageResolver.ParseGeoSearch(doc.RootElement);
                    var match = WikimediaImageResolver.MatchNearbyFile(landmark.Name, titles);
                    report.AppendLine($"- {landmark.Name} ({landmark.Kind}): HTTP {(int)response.StatusCode}, {titles.Count} fotos a 200 m; casou: {match ?? "nenhuma"}; ex.: {string.Join(" | ", titles.Take(3))}");
                }
                catch (Exception ex)
                {
                    report.AppendLine($"- {landmark.Name}: erro {ex.GetType().Name}: {ex.Message}");
                }
            }
        }

        // 4. Alertas oficiais no feed, para todos.
        var alerts = (await feed.ListByTerritoryAsync(territory.Id, ct)).Where(p => p.Type == PostType.Alert).ToList();
        report.AppendLine($"\n### Alertas no feed: {alerts.Count}\n");
        foreach (var post in alerts.Take(10))
        {
            var pins = await anchors.ListByPostIdsAsync(new[] { post.Id }, ct);
            report.AppendLine($"- **{post.Title}** ({pins.Count} pin(s) no mapa, {post.Visibility})");
        }

        // 5. Dados reais para o teste de tela (Playwright): território, contorno e os pins como a API devolve.
        if (Environment.GetEnvironmentVariable("ARAH_SOCORRO_FIXTURE") is { Length: > 0 } fixturePath)
        {
            var pins = new List<object>();
            pins.AddRange(visible.Select(e => (object)new
            {
                pinType = "entity",
                latitude = e.Latitude,
                longitude = e.Longitude,
                title = e.Name,
                entityId = e.Id,
                status = e.Status.ToString().ToUpperInvariant(),
                kind = e.Kind
            }));
            var placeDetails = details.ToDictionary(x => x.Key.ToString(), x => new
            {
                entityId = x.Key,
                description = x.Value.Description,
                imageUrl = x.Value.ImageUrl,
                imageCredit = x.Value.ImageCredit,
                address = x.Value.Address,
                phone = x.Value.Phone,
                website = x.Value.Website,
                openingHours = x.Value.OpeningHours,
                source = x.Value.SourceCode,
                updatedAtUtc = x.Value.UpdatedAtUtc
            });
            foreach (var post in alerts)
            {
                foreach (var anchor in await anchors.ListByPostIdsAsync(new[] { post.Id }, ct))
                    pins.Add(new { pinType = "alert", latitude = anchor.Latitude, longitude = anchor.Longitude, title = post.Title, postId = post.Id, status = "PUBLISHED" });
            }

            var fixture = new
            {
                territory = new
                {
                    id = "socorro",
                    name = "Socorro",
                    latitude = territory.Latitude,
                    longitude = territory.Longitude,
                    boundaryPolygon = boundary.BoundaryPolygon.Select(p => new { latitude = p.Latitude, longitude = p.Longitude })
                },
                pins,
                details = placeDetails,
                counts = visible.GroupBy(e => e.Kind ?? "none").ToDictionary(g => g.Key, g => g.Count()),
                alerts = alerts.Count
            };
            await File.WriteAllTextAsync(fixturePath, JsonSerializer.Serialize(fixture), ct);
            report.AppendLine($"\n- Dados do teste de tela gravados: {pins.Count} pins");
        }

        _output.WriteLine(report.ToString());
        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
            await File.AppendAllTextAsync(summary, report.ToString(), ct);

        // O que precisa valer de verdade em Socorro:
        var osm = await store.GetSettingAsync(territory.Id, ExternalDataSourceCatalog.OpenStreetMap, ct);
        Assert.Equal(TerritoryDataSourceSetting.StatusOk, osm!.LastStatus);
        Assert.True(visible.Count >= 20, $"Esperava pelo menos 20 lugares do OSM em Socorro; vieram {visible.Count}.");
        Assert.All(visible, e => Assert.Equal(MapEntityVisibility.Public, e.Visibility));
        Assert.True(visible.Select(e => e.Kind).Where(k => k is not null).Distinct().Count() >= 4,
            "Esperava pelo menos 4 tipos de lugar diferentes (ícones) em Socorro.");
        Assert.All(alerts, p => Assert.Equal(PostVisibility.Public, p.Visibility));
        foreach (var code in new[] { ExternalDataSourceCatalog.InpeQueimadas, ExternalDataSourceCatalog.InmetAvisos })
            Assert.Equal(TerritoryDataSourceSetting.StatusOk, (await store.GetSettingAsync(territory.Id, code, ct))!.LastStatus);
    }
}
