using System.Net;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Intelligence;
using Arah.Infrastructure.Intelligence;
using Arah.Infrastructure.Intelligence.Providers.WorldMonitor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Intelligence;

/// <summary>TI-1: ingestão de sinais externos (TI-101 normalização e dedup, TI-102 cota e emergência, TI-103 adaptador).</summary>
public sealed class IntelligenceIngestionTests
{
    private static readonly DateTime Now = new(2026, 1, 14, 12, 0, 0, DateTimeKind.Utc);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Arah.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Arah.sln não encontrado");
    }

    private static string ContractFixtures => Path.Combine(RepoRoot(), "docs", "contracts", "world-monitor", "fixtures");

    private static IntelligenceOptions Options(int quota = 10) => new()
    {
        Enabled = true,
        DefaultDailyQuota = quota,
        Providers = new(StringComparer.OrdinalIgnoreCase) { [WorldMonitorApi.Key] = new IntelligenceProviderOptions { Enabled = true } },
    };

    private static SignalDraft Draft(string id, double[]? bbox = null, string? title = "Chuva forte", string? severity = "alerta") =>
        new(id, "clima", "rain", severity, title, "resumo", "INMET", null, 0.7,
            bbox ?? new[] { -46.6, -22.65, -46.5, -22.55 }, null, new[] { "Socorro" },
            DateTimeOffset.Parse("2026-01-14T09:00:00Z"), DateTimeOffset.Parse("2026-01-14T10:00:00Z"), DateTimeOffset.Parse("2026-01-15T10:00:00Z"));

    /// <summary>Provedor de teste que conta as buscas.</summary>
    private sealed class CountingProvider : ISignalProvider
    {
        private readonly Func<IReadOnlyList<SignalDraft>> _drafts;
        public CountingProvider(Func<IReadOnlyList<SignalDraft>> drafts, int callsPerFetch = 1) { _drafts = drafts; CallsPerFetch = callsPerFetch; }
        public int Fetches { get; private set; }
        public string Key => WorldMonitorApi.Key;
        public int CallsPerFetch { get; }
        public Task<SignalBatch> FetchAsync(GeoBoundingBox area, CancellationToken ct) { Fetches++; return Task.FromResult(new SignalBatch(_drafts(), "dados via teste")); }
        public Task<ProviderHealth> CheckHealthAsync(CancellationToken ct) => Task.FromResult(new ProviderHealth(ProviderHealthStatus.Healthy, "ok", Now));
    }

    [Fact]
    public void Mapper_ReadsTheContractFixtures_WithPerSourceAttributionAndArea()
    {
        var disasters = WorldMonitorMapper.Map(File.ReadAllText(Path.Combine(ContractFixtures, "natural-disasters.gdacs-socorro.json")));
        var flood = Assert.Single(disasters.Signals);
        Assert.Equal("GDACS-FL-2026-SOC-001", flood.ExternalId);
        Assert.Equal(new[] { -46.60, -22.65, -46.48, -22.54 }, flood.BoundingBox);
        Assert.Equal(0.78, flood.Confidence);
        Assert.Equal("dados via World Monitor · fonte: GDACS", flood.Attribution);

        var climate = WorldMonitorMapper.Map(File.ReadAllText(Path.Combine(ContractFixtures, "climate.sample.json")));
        var rain = Assert.Single(climate.Signals);
        Assert.Equal(new[] { -46.529, -22.591, -46.529, -22.591 }, rain.BoundingBox); // Point vira área de um ponto
        Assert.Equal("dados via World Monitor · fonte: amostra-clima", rain.Attribution);

        var health = WorldMonitorMapper.MapHealth(File.ReadAllText(Path.Combine(ContractFixtures, "health.json")), Now);
        Assert.Equal(ProviderHealthStatus.Healthy, health.Status);
    }

    [Fact]
    public void Normalizer_RejectsBadGeometry_MapsSeverity_AndKeepsAStableHash()
    {
        Assert.Null(SignalNormalizer.Normalize("p", Draft("a", new[] { -46.5, -22.5, -46.6, -22.6 }), "x", Now, out var why));
        Assert.Equal("área inválida", why);
        Assert.Null(SignalNormalizer.Normalize("p", Draft("a", new[] { 1.0, 2.0 }), "x", Now, out why));
        Assert.Null(SignalNormalizer.Normalize("p", Draft("a", title: " "), "x", Now, out why));
        Assert.Equal("sem título", why);

        var one = SignalNormalizer.Normalize("p", Draft("a"), "x", Now, out _)!;
        var again = SignalNormalizer.Normalize("p", Draft("a"), "x", Now.AddHours(3), out _)!;
        Assert.Equal("warning", one.Severity);
        Assert.Equal(one.ContentHash, again.ContentHash);          // mesmo evento, mesmo hash
        Assert.NotEqual(one.Id, again.Id);
        Assert.Equal(64, one.ContentHash.Length);
        Assert.NotEqual(one.ContentHash, SignalNormalizer.Normalize("p", Draft("b"), "x", Now, out _)!.ContentHash);

        var longTitle = SignalNormalizer.Normalize("p", Draft("c", title: new string('t', 500)), "x", Now, out _)!;
        Assert.Equal(SignalNormalizer.MaxTitle, longTitle.Title.Length);
    }

    [Fact]
    public async Task Ingest_StoresNormalized_AndDropsDuplicatesOnTheNextRun()
    {
        var store = new InMemoryIntelligenceStore();
        var provider = new CountingProvider(() => new[] { Draft("a"), Draft("b"), Draft("bad", new[] { 9.0, 9.0, 1.0, 1.0 }) });
        var service = new SignalIngestionService(new[] { provider }, store, Options());

        var first = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.Done, first.Outcome);
        Assert.Equal((3, 2, 0, 1), (first.Fetched, first.Stored, first.Duplicates, first.Rejected));

        var second = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal((0, 2), (second.Stored, second.Duplicates));
        Assert.Equal(2, (await store.ListSignalsAsync(10, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Quota_Counts_AlarmsAt80Percent_AndBlocksBeforeTheCap()
    {
        var store = new InMemoryIntelligenceStore();
        var provider = new CountingProvider(() => new[] { Draft("a") }, callsPerFetch: 2);
        var now = Now;
        var service = new SignalIngestionService(new[] { provider }, store, Options(quota: 5), clock: () => now);

        var r1 = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None); // 2/5
        Assert.False(r1.QuotaAlarm);
        var r2 = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None); // 4/5 = 80%
        Assert.True(r2.QuotaAlarm);
        Assert.Equal(4, r2.QuotaUsed);

        var r3 = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None); // 4+2 > 5: bloqueia antes
        Assert.Equal(IngestOutcome.QuotaExhausted, r3.Outcome);
        Assert.Equal(2, provider.Fetches);
        Assert.Equal(4, await store.GetQuotaUsageAsync(WorldMonitorApi.Key, DateOnly.FromDateTime(Now), CancellationToken.None));

        // Outro dia (o relógio é lido na hora da decisão), cota nova.
        now = Now.AddDays(1);
        var nextDay = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.Done, nextDay.Outcome);
    }

    [Fact]
    public async Task EmergencyOff_StopsIngestionRightAway_WithoutSpendingQuota()
    {
        var store = new InMemoryIntelligenceStore();
        var provider = new CountingProvider(() => new[] { Draft("a") });
        var service = new SignalIngestionService(new[] { provider }, store, Options());

        await service.SetEmergencyOffAsync(true, Guid.NewGuid(), CancellationToken.None);
        var off = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.EmergencyOff, off.Outcome);
        Assert.Equal(0, provider.Fetches);
        Assert.Equal(0, off.QuotaUsed);

        await service.SetEmergencyOffAsync(false, Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(IngestOutcome.Done, (await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None)).Outcome);

        // Pela configuração também.
        var byConfig = Options();
        byConfig.EmergencyOff = true;
        var configured = new SignalIngestionService(new[] { provider }, new InMemoryIntelligenceStore(), byConfig);
        Assert.Equal(IngestOutcome.EmergencyOff, (await configured.IngestAsync(WorldMonitorApi.Key, CancellationToken.None)).Outcome);
    }

    [Fact]
    public async Task EmergencyOff_PressedDuringAnIngestion_StopsBeforeTheNextSignal()
    {
        var store = new InMemoryIntelligenceStore();
        // O botão é apertado enquanto a busca acontece.
        var provider = new CountingProvider(() =>
        {
            store.SetEmergencyOffAsync(true, null, CancellationToken.None).GetAwaiter().GetResult();
            return new[] { Draft("a"), Draft("b") };
        });
        var service = new SignalIngestionService(new[] { provider }, store, Options());

        var result = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.EmergencyOff, result.Outcome);
        Assert.Equal(0, result.Stored);
        Assert.Empty(await store.ListSignalsAsync(10, CancellationToken.None));
    }

    [Fact]
    public async Task Disabled_ByDefault_NeverCallsTheProvider()
    {
        var provider = new CountingProvider(() => new[] { Draft("a") });
        var service = new SignalIngestionService(new[] { provider }, new InMemoryIntelligenceStore(), new IntelligenceOptions());
        var result = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.Disabled, result.Outcome);
        Assert.Equal(0, provider.Fetches);
    }

    [Fact]
    public async Task FixtureProvider_EndToEnd_IngestsTheSocorroSamples()
    {
        var store = new InMemoryIntelligenceStore();
        var service = new SignalIngestionService(new ISignalProvider[] { new WorldMonitorFixtureProvider(ContractFixtures) }, store, Options());

        var result = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.Equal(IngestOutcome.Done, result.Outcome);
        Assert.Equal(2, result.Stored);

        var signals = await store.ListSignalsAsync(10, CancellationToken.None);
        var flood = Assert.Single(signals, s => s.ExternalId == "GDACS-FL-2026-SOC-001");
        Assert.Equal("warning", flood.Severity);
        Assert.Equal("dados via World Monitor · fonte: GDACS", flood.Attribution);
        Assert.Equal(new DateTime(2026, 1, 14, 9, 0, 0, DateTimeKind.Utc), flood.StartsAtUtc); // -03:00 vira UTC
        Assert.Contains("\"Polygon\"", flood.GeometryJson);
        Assert.Contains(signals, s => s.Category == "clima" && s.Severity == "watch");

        var health = await service.ProbeHealthAsync(CancellationToken.None);
        Assert.Equal(ProviderHealthStatus.Healthy, health[WorldMonitorApi.Key].Status);
    }

    [Fact]
    public void ShippedFixtures_AreTheSameAsTheTi0Contract()
    {
        var shipped = Path.Combine(RepoRoot(), "backend", "Arah.Infrastructure", "Intelligence", "Providers", "WorldMonitor", "Fixtures");
        foreach (var file in new[] { "health.json", "natural-disasters.gdacs-socorro.json", "climate.sample.json" })
            Assert.Equal(File.ReadAllText(Path.Combine(ContractFixtures, file)), File.ReadAllText(Path.Combine(shipped, file)));
    }

    [Fact]
    public void Registration_UsesTheRecordedResponses_UnlessRestIsFullyConfigured()
    {
        static ISignalProvider ProviderFor(Dictionary<string, string?> settings)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            var services = new ServiceCollection();
            services.AddIntelligenceServices(configuration);
            return services.BuildServiceProvider().GetServices<ISignalProvider>().Single();
        }

        Assert.IsType<WorldMonitorFixtureProvider>(ProviderFor(new()));
        // Modo rest sem chave continua nas respostas gravadas (nunca chama a API sem querer).
        Assert.IsType<WorldMonitorFixtureProvider>(ProviderFor(new()
        {
            ["Intelligence:Providers:world-monitor:Mode"] = "rest",
            ["Intelligence:Providers:world-monitor:BaseUrl"] = "https://api.worldmonitor.app",
        }));
        Assert.IsType<WorldMonitorRestProvider>(ProviderFor(new()
        {
            ["Intelligence:Providers:world-monitor:Mode"] = "rest",
            ["Intelligence:Providers:world-monitor:BaseUrl"] = "https://api.worldmonitor.app",
            ["Intelligence:Providers:world-monitor:ApiKey"] = "chave-de-teste",
        }));
    }

    /// <summary>Responde as fixtures como se fosse a API; guarda os pedidos.</summary>
    private sealed class FixtureHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            var path = request.RequestUri!.AbsolutePath;
            var file = path.Contains("natural-disasters") ? "natural-disasters.gdacs-socorro.json"
                : path.Contains("climate") ? "climate.sample.json"
                : path.Contains("health") ? "health.json" : null;
            return Task.FromResult(file is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(Path.Combine(ContractFixtures, file))) });
        }
    }

    [Fact]
    public async Task RestProvider_SendsTheKeyHeaderAndArea_AndMapsTheResponses()
    {
        var handler = new FixtureHandler();
        var http = new HttpClient(handler);
        WorldMonitorRestProvider.Configure(http, "https://wm.example", "chave-de-teste");
        var provider = new WorldMonitorRestProvider(http);

        var batch = await provider.FetchAsync(new GeoBoundingBox(-46.75, -22.75, -46.35, -22.45), CancellationToken.None);
        Assert.Equal(2, batch.Signals.Count);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(provider.CallsPerFetch, handler.Requests.Count);
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal("wm.example", r.RequestUri!.Host);
            Assert.Equal("chave-de-teste", r.Headers.GetValues(WorldMonitorApi.AuthHeader).Single());
            Assert.Contains("bbox=-46.75,-22.75,-46.35,-22.45", r.RequestUri.Query);
        });

        Assert.Equal(ProviderHealthStatus.Healthy, (await provider.CheckHealthAsync(CancellationToken.None)).Status);

        // Fora da área, nada entra.
        var far = await provider.FetchAsync(new GeoBoundingBox(10, 10, 11, 11), CancellationToken.None);
        Assert.Empty(far.Signals);
    }

    // AC-TI-101-2: item ruim não derruba o lote e conta como rejeitado, pelo caminho provedor → ingestão.
    [Fact]
    public async Task AcTi1012_BadItemsFromTheProvider_AreCountedAsRejected_AndValidSiblingsAreKept()
    {
        var dir = Directory.CreateTempSubdirectory("wm-bad-").FullName;
        await File.WriteAllTextAsync(Path.Combine(dir, "natural-disasters.gdacs-socorro.json"), """
            {
              "attributionText": "dados via World Monitor · fonte: GDACS",
              "events": [
                { "externalId": "OK-1", "sourceName": "GDACS", "title": "Enchente", "severity": "alerta",
                  "geometry": { "type": "Polygon", "bbox": [-46.6, -22.65, -46.5, -22.55] } },
                { "sourceName": "GDACS", "title": "Sem id", "geometry": { "bbox": [-46.6, -22.65, -46.5, -22.55] } },
                { "externalId": "BAD-BBOX", "title": "bbox com texto", "geometry": { "bbox": ["x", -22.65, -46.5, -22.55] } },
                { "externalId": "NO-AREA", "title": "sem geometria" },
                { "externalId": "BACKWARDS", "title": "termina antes", "startsAt": "2026-01-15T00:00:00Z", "expiresAt": "2026-01-14T00:00:00Z",
                  "geometry": { "bbox": [-46.6, -22.65, -46.5, -22.55] } },
                { "externalId": "FAR", "title": "longe", "geometry": { "bbox": [10, 10, 11, 11] } },
                "não é objeto",
                { "externalId": "INMET-1", "sourceName": "INMET", "title": "Chuva", "geometry": { "type": "Point", "coordinates": [-46.53, -22.59] } }
              ]
            }
            """);
        var store = new InMemoryIntelligenceStore();
        var service = new SignalIngestionService(new ISignalProvider[] { new WorldMonitorFixtureProvider(dir) }, store, Options());

        var result = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);

        Assert.Equal(IngestOutcome.Done, result.Outcome);
        Assert.Equal(2, result.Stored);   // OK-1 e INMET-1
        Assert.Equal(5, result.Rejected); // sem id, bbox com texto, sem área, termina antes, não é objeto
        Assert.Equal(7, result.Fetched);  // o de longe (área válida fora da busca) nem entra
        var signals = await store.ListSignalsAsync(10, CancellationToken.None);
        // Cada sinal leva a atribuição da própria fonte, não a da resposta.
        Assert.Equal("dados via World Monitor · fonte: INMET", Assert.Single(signals, s => s.ExternalId == "INMET-1").Attribution);
        Assert.Equal("dados via World Monitor · fonte: GDACS", Assert.Single(signals, s => s.ExternalId == "OK-1").Attribution);
    }

    // AC-TI-101-2: id maior que a coluna é recusado (nunca cortado, para não juntar ids diferentes).
    [Fact]
    public void AcTi1012_TooLongExternalId_IsRejected()
    {
        Assert.Null(SignalNormalizer.Normalize("p", Draft(new string('i', SignalNormalizer.MaxExternalId + 1)), "x", Now, out var why));
        Assert.Equal("id externo longo demais", why);
        Assert.NotNull(SignalNormalizer.Normalize("p", Draft(new string('i', SignalNormalizer.MaxExternalId)), "x", Now, out _));
    }

    // AC-TI-101-3: separador dentro de um campo não junta dois eventos diferentes no hash.
    [Fact]
    public void AcTi1013_Hash_DoesNotMergeFieldsThatContainTheSeparator()
    {
        var area = new GeoBoundingBox(-46.6, -22.65, -46.5, -22.55);
        Assert.NotEqual(
            SignalNormalizer.ContentHash("p", "a|b", "c", null, "t", null, area),
            SignalNormalizer.ContentHash("p", "a", "b|c", null, "t", null, area));
    }

    // AC-TI-102-3: duas instâncias reservando ao mesmo tempo nunca passam do teto.
    [Fact]
    public async Task AcTi1023_ConcurrentReservations_NeverExceedTheCap()
    {
        var store = new InMemoryIntelligenceStore();
        var day = DateOnly.FromDateTime(Now);
        var results = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ =>
            Task.Run(() => store.TryReserveQuotaAsync("p", day, 2, 15, CancellationToken.None))));
        Assert.Equal(7, results.Count(r => r.Reserved));
        Assert.Equal(14, await store.GetQuotaUsageAsync("p", day, CancellationToken.None));
    }
}
