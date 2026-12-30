using Arah.Application.Interfaces.DataSources;
using Arah.Domain.Territories;
using Arah.Infrastructure.DataSources;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Conectores de alertas oficiais: focos de calor do INPE e avisos (CAP) do INMET.</summary>
public sealed class AlertsConnectorsTests
{
    // Socorro (SP), sem contorno: raio de 3 km.
    private static Territory Socorro() => new(
        Guid.NewGuid(), null, "Socorro", null, TerritoryStatus.Active, "Socorro", "SP", -22.5911, -46.5289, DateTime.UtcNow, 3);

    private const string InpeCsv = """
        id,lat,lon,data_hora_gmt,satelite,municipio,estado,pais,municipio_id,estado_id,pais_id,numero_dias_sem_chuva,precipitacao,risco_fogo,bioma,frp
        aaa-1,-22.600000,-46.530000,2026-12-08 15:20:00,GOES-19,SOCORRO,SÃO PAULO,Brasil,3551603,35,33,4,0.0,0.4,Mata Atlântica,12.0
        bbb-2,-22.640000,-46.530000,2026-12-08 15:30:00,NPP-375,SOCORRO,SÃO PAULO,Brasil,3551603,35,33,4,0.0,0.4,Mata Atlântica,8.0
        ccc-3,-1.347300,-54.537900,2026-12-08 15:00:00,GOES-19,MONTE ALEGRE,PARÁ,Brasil,1504802,15,33,4,4.7,0.37,Amazônia,96.0
        ddd-4,-22.600000,-46.530000,2026-12-06 10:00:00,GOES-19,SOCORRO,SÃO PAULO,Brasil,3551603,35,33,4,0.0,0.4,Mata Atlântica,5.0
        """;

    [Fact]
    public void Inpe_ParsesTheDailyCsvByHeader()
    {
        var focuses = InpeQueimadasConnector.ParseCsv(InpeCsv);

        Assert.Equal(4, focuses.Count);
        Assert.Equal("aaa-1", focuses[0].Id);
        Assert.Equal(-22.6, focuses[0].Latitude);
        Assert.Equal(new DateTime(2026, 12, 8, 15, 20, 0, DateTimeKind.Utc), focuses[0].DetectedAtUtc);
        Assert.Equal("SOCORRO", focuses[0].City);
    }

    [Fact]
    public void Inpe_KeepsRecentFocusesInsideOrNearTheTerritory_AsAlertsThatExpire()
    {
        var now = new DateTime(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc);

        var alerts = InpeQueimadasConnector.Select(InpeQueimadasConnector.ParseCsv(InpeCsv), Socorro(), 3, now);

        // aaa-1 dentro (1 km); bbb-2 a ~5,5 km do centro (2,5 km além do raio, dentro da margem);
        // ccc-3 no Pará; ddd-4 com mais de 24 h.
        Assert.Equal(new[] { "inpe:aaa-1", "inpe:bbb-2" }, alerts.Select(a => a.ExternalId));
        Assert.All(alerts, a => Assert.Single(a.Points));
        Assert.Equal(new DateTime(2026, 12, 10, 15, 20, 0, DateTimeKind.Utc), alerts[0].ExpiresAtUtc);
        Assert.Contains("Socorro/São Paulo", alerts[0].Description);
        Assert.Contains("12:20", alerts[0].Description); // horário de Brasília
    }

    private const string InmetRss = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"><channel><title>Avisos</title>
          <item>
            <title>Aviso de Tempestade. Severidade Grau: Perigo</title>
            <link>https://apiprevmet3.inmet.gov.br/avisos/rss/56631</link>
            <description><![CDATA[<table><tr><th align="left">Evento</th><td>Tempestade</td></tr><tr><th align="left">Fim</th><td>2026-12-08 21:00:00.0</td></tr></table>]]></description>
            <guid>https://apiprevmet3.inmet.gov.br/avisos/rss/56631</guid>
          </item>
        </channel></rss>
        """;

    private const string InmetCap = """
        <?xml version="1.0" encoding="UTF-8"?>
        <alert xmlns="urn:oasis:names:tc:emergency:cap:1.2">
          <identifier>56631</identifier>
          <msgType>Alert</msgType>
          <info>
            <event>Tempestade</event>
            <severity>Severe</severity>
            <onset>2026-12-08T09:00:00-03:00</onset>
            <expires>2026-12-08T21:00:00-03:00</expires>
            <headline>Aviso de Tempestade</headline>
            <description>Chuva entre 30 e 60 mm/h ou 50 e 100 mm/dia, ventos intensos (60-100 km/h).</description>
            <instruction>Em caso de rajadas de vento: não se abrigue debaixo de árvores.</instruction>
            <area>
              <areaDesc>Aviso para as Áreas: Campinas, Piracicaba</areaDesc>
              <polygon>-22.0,-47.0 -22.0,-46.0 -23.0,-46.0 -23.0,-47.0 -22.0,-47.0</polygon>
            </area>
          </info>
        </alert>
        """;

    [Fact]
    public void Inmet_ReadsTheRssItem_AndTheEndInBrasiliaTime()
    {
        var item = Assert.Single(InmetAvisosConnector.ParseRss(InmetRss));

        Assert.Equal("56631", item.Id);
        Assert.Equal("https://apiprevmet3.inmet.gov.br/avisos/rss/56631", item.Link);
        Assert.Equal(new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), item.EndsAtUtc);
    }

    [Fact]
    public void Inmet_ReadsTheCap_AndItTouchesTheTerritoryInsideThePolygon()
    {
        var cap = InmetAvisosConnector.ParseCap(InmetCap);

        Assert.NotNull(cap);
        Assert.Equal("Tempestade", cap!.Event);
        Assert.Equal(new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), cap.ExpiresAtUtc);
        Assert.Equal(5, Assert.Single(cap.Polygons).Count);
        Assert.True(InmetAvisosConnector.Touches(cap, Socorro(), 3));

        var farAway = new Territory(Guid.NewGuid(), null, "Belém", null, TerritoryStatus.Active, "Belém", "PA", -1.45, -48.5, DateTime.UtcNow, 3);
        Assert.False(InmetAvisosConnector.Touches(cap, farAway, 3));
        Assert.False(InmetAvisosConnector.Touches(cap with { MsgType = "Cancel" }, Socorro(), 3));
    }

    [Fact]
    public void Inmet_ANoticeWithoutDetails_OnlyCountsAsReadWhenItIsACancellation()
    {
        const string withoutInfo = "<alert xmlns=\"urn:oasis:names:tc:emergency:cap:1.2\"><msgType>Alert</msgType></alert>";

        Assert.Null(InmetAvisosConnector.ParseCap(withoutInfo));
        Assert.False(InmetAvisosConnector.IsCancellation(withoutInfo));
        Assert.True(InmetAvisosConnector.IsCancellation(withoutInfo.Replace("Alert", "Cancel")));
    }

    /// <summary>A lista traz três avisos: um responde, um perde a conexão e um estoura o tempo.</summary>
    private sealed class FlakyInmet : HttpMessageHandler
    {
        private static string Item(string id) => $"""
            <item><title>Aviso</title><link>https://inmet.test/cap/{id}</link>
            <description><![CDATA[<table><tr><th align="left">Fim</th><td>2099-01-01 21:00:00.0</td></tr></table>]]></description>
            <guid>https://inmet.test/cap/{id}</guid></item>
            """;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            request.RequestUri!.AbsolutePath switch
            {
                "/avisos/rss" => Text($"<rss version=\"2.0\"><channel><title>Avisos</title>{Item("ok-1")}{Item("caiu-2")}{Item("lento-3")}</channel></rss>"),
                "/cap/ok-1" => Text(InmetCap.Replace("2026-12-08", "2099-01-01")),
                "/cap/caiu-2" => throw new HttpRequestException("conexão caiu"),
                _ => throw new TaskCanceledException("tempo esgotado")
            };

        private static Task<HttpResponseMessage> Text(string body) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(body) });
    }

    [Fact]
    public async Task Inmet_ANoticeThatCannotBeReached_DoesNotLoseTheOthers()
    {
        using var http = new HttpClient(new FlakyInmet()) { BaseAddress = new Uri("https://inmet.test/") };
        var connector = new InmetAvisosConnector(http, NullLogger<InmetAvisosConnector>.Instance);

        var partial = await Assert.ThrowsAsync<PartialAlertsFetchException>(() => connector.FetchAsync(Socorro(), 3, CancellationToken.None));

        Assert.Single(partial.Alerts);
        Assert.Contains("2 notice(s)", partial.Message);
        // Cancelar a execução continua cancelando, em vez de contar como aviso sem ler.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connector.FetchAsync(Socorro(), 3, new CancellationToken(canceled: true)));
    }
}
