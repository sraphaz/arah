using Arah.Application.Common;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services;
using Arah.Application.Services.DataSources;
using Arah.Domain.DataSources;
using Arah.Domain.Feed;
using Arah.Domain.Territories;
using Arah.Infrastructure.DataSources;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Map.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Fontes de dados abertos por território: ligadas por padrão, frequência dentro dos limites,
/// lugares importados como sugestão pública, sem duplicar e sem trazer de volta o que foi rejeitado.
/// </summary>
public sealed class TerritoryDataSourceServiceTests
{
    // Sertão do Camburi (InMemorySharedStore): ativo, sem contorno, raio padrão.
    private static readonly Guid TerritoryA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Curator = Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Admin = Guid.Parse("ffffffff-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private const double Lat = -23.3501;
    private const double Lng = -44.8912;

    private sealed class FakeConnector : IPlacesSourceConnector
    {
        public List<ExternalPlace> Places { get; } = new();
        public bool Fail { get; set; }
        public bool TimeOut { get; set; }
        public Func<Task>? DuringFetch { get; set; }
        public int Calls { get; private set; }

        public string SourceCode => ExternalDataSourceCatalog.OpenStreetMap;

        public async Task<IReadOnlyList<ExternalPlace>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken)
        {
            Calls++;
            if (Fail) throw new HttpRequestException("Overpass API returned HTTP 504.");
            // Como o HttpClient faz no timeout: TaskCanceledException sem o token de quem chamou cancelado.
            if (TimeOut) throw new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout.");
            if (territory.Id == TerritoryA && DuringFetch is not null) await DuringFetch();
            return Places.ToList();
        }
    }

    private sealed class FakeAlerts : IAlertsSourceConnector
    {
        public FakeAlerts(string code, bool group) { SourceCode = code; GroupNewItems = group; }
        public List<ExternalAlert> Alerts { get; } = new();
        public bool Partial { get; set; }
        public string SourceCode { get; }
        public bool GroupNewItems { get; }

        public Task<IReadOnlyList<ExternalAlert>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken) => Partial
            ? throw new PartialAlertsFetchException(Alerts.ToList(), "1 notice(s) could not be read.")
            : Task.FromResult<IReadOnlyList<ExternalAlert>>(territory.Id == TerritoryA ? Alerts.ToList() : new List<ExternalAlert>());
    }

    private sealed class Fixture
    {
        public InMemoryDataStore Data { get; } = new();
        public InMemorySharedStore Shared { get; } = new();
        public InMemoryTerritoryDataSourceStore Store { get; } = new();
        public FakeConnector Connector { get; } = new();
        public InMemoryMapRepository Map { get; }
        public AccessEvaluator Access { get; }
        public TerritoryDataSourceService Service { get; }

        public FakeAlerts Fires { get; } = new(ExternalDataSourceCatalog.InpeQueimadas, group: true);
        public FakeAlerts Weather { get; } = new(ExternalDataSourceCatalog.InmetAvisos, group: false);
        public InMemoryFeedRepository Feed { get; }
        public InMemoryPostGeoAnchorRepository Anchors { get; }

        public Fixture(bool withAlerts = false)
        {
            Feed = new InMemoryFeedRepository(Data);
            Anchors = new InMemoryPostGeoAnchorRepository(Data);
            Map = new InMemoryMapRepository(Data);
            var membershipRepo = new InMemoryTerritoryMembershipRepository(Shared);
            var featureFlags = new InMemoryFeatureFlagService();
            var accessRules = new MembershipAccessRules(
                membershipRepo,
                new InMemoryMembershipSettingsRepository(Shared),
                new InMemoryUserRepository(Shared),
                featureFlags);
            Access = new AccessEvaluator(
                membershipRepo,
                new InMemoryMembershipCapabilityRepository(Shared),
                new InMemorySystemPermissionRepository(Shared),
                accessRules,
                CacheTestHelper.CreateDistributedCacheService());
            Service = new TerritoryDataSourceService(
                Store,
                new InMemoryTerritoryRepository(Shared),
                Map,
                new IPlacesSourceConnector[] { Connector },
                Access,
                new InMemoryAuditLogger(Data),
                new InMemoryUnitOfWork(),
                new DataSourcesOptions { MaxRunsPerTick = 10 },
                alertConnectors: withAlerts ? new IAlertsSourceConnector[] { Fires, Weather } : null,
                feed: Feed,
                anchors: Anchors,
                memberships: membershipRepo,
                outbox: new InMemoryOutbox(Data));
        }

        public MapService CreateMapService() => new(
            Map,
            Access,
            new InMemoryAuditLogger(Data),
            new InMemoryUserBlockRepository(Data),
            new InMemoryMapEntityRelationRepository(Data),
            new InMemoryUnitOfWork(),
            dataSources: Service);

        public async Task<List<MapEntity>> SeededAsync() =>
            (await Map.ListByTerritoryAsync(TerritoryA, CancellationToken.None))
            .Where(e => e.CreatedByUserId == TerritoryDataSourceService.SeedingUserId)
            .ToList();

        public async Task<List<CommunityPost>> AlertPostsAsync() =>
            (await Feed.ListByTerritoryAsync(TerritoryA, CancellationToken.None))
            .Where(p => p.Type == PostType.Alert && p.AuthorUserId == TerritoryDataSourceService.SeedingUserId)
            .ToList();

        /// <summary>Faz a fonte vencer de novo (como se a frequência tivesse passado).</summary>
        public async Task MakeDueAsync(string code = ExternalDataSourceCatalog.OpenStreetMap)
        {
            var setting = await Store.GetSettingAsync(TerritoryA, code, CancellationToken.None);
            await Store.UpsertSettingAsync(setting! with { NextRunAtUtc = DateTime.UtcNow.AddMinutes(-1) }, CancellationToken.None);
        }
    }

    private static ExternalPlace Place(string id, string name, string category = "espaço natural", double dLat = 0, double dLng = 0, string? kind = null) =>
        new($"node/{id}", name, category, Lat + dLat, Lng + dLng, kind);

    [Fact]
    public void Catalog_EverySourceIsOnByDefault_WithCoherentLimits()
    {
        Assert.Equal(ExternalDataSourceCatalog.All.Count, ExternalDataSourceCatalog.All.Select(s => s.Code).Distinct().Count());
        Assert.All(ExternalDataSourceCatalog.All, source =>
        {
            Assert.True(source.DefaultEnabled, source.Code);
            Assert.True(source.MinRefresh <= source.DefaultRefresh, source.Code);
            Assert.True(source.DefaultRefresh <= source.MaxRefresh, source.Code);
        });
        Assert.True(ExternalDataSourceCatalog.Find("OSM")!.Available);
        Assert.True(ExternalDataSourceCatalog.Find(ExternalDataSourceCatalog.InmetAvisos)!.AdminOnlyToggle);
        Assert.Null(ExternalDataSourceCatalog.Find("google"));
    }

    [Fact]
    public async Task RunDue_NewTerritory_SeedsPlacesAsPublicSuggestions_AndNextRunDoesNotDuplicate()
    {
        var f = new Fixture();
        f.Connector.Places.Add(Place("1", "Cachoeira do Teste Um", kind: MapPlaceKind.Waterfall));
        f.Connector.Places.Add(Place("2", "Padaria do Teste", "estabelecimento", 0.002, 0.002));
        f.Connector.Places.Add(Place("far", "Lugar Longe Demais", dLat: 0.5)); // ~55 km: fora do território

        var ran = await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.True(ran >= 1);
        var seeded = await f.SeededAsync();
        Assert.Equal(2, seeded.Count);
        Assert.All(seeded, e =>
        {
            Assert.Equal(MapEntityStatus.Suggested, e.Status);
            Assert.Equal(MapEntityVisibility.Public, e.Visibility);
        });
        Assert.Equal(MapPlaceKind.Waterfall, seeded.Single(e => e.Name == "Cachoeira do Teste Um").Kind);
        var setting = await f.Store.GetSettingAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.Equal(TerritoryDataSourceSetting.StatusOk, setting!.LastStatus);
        Assert.Equal(2, setting.LastItemCount);
        Assert.True(setting.NextRunAtUtc >= DateTime.UtcNow.AddDays(7).AddMinutes(-1));

        // Não venceu (nem aqui nem no outro território ativo): nada roda. Venceu: os mesmos lugares não entram de novo.
        Assert.Equal(0, await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None));
        await f.MakeDueAsync();
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        Assert.Equal(2, (await f.SeededAsync()).Count);
    }

    [Fact]
    public async Task RunDue_PlaceAlreadyOnTheMap_IsLinkedInsteadOfDuplicated()
    {
        var f = new Fixture();
        var mapService = f.CreateMapService();
        var existing = await mapService.SuggestAsync(TerritoryA, Guid.NewGuid(), "Cachoeira Véu da Noiva", "espaço natural", Lat, Lng, CancellationToken.None);
        Assert.True(existing.IsSuccess, existing.Error);
        f.Connector.Places.Add(Place("10", "Cachoeira Veu da Noiva", dLat: 0.0002)); // ~22 m, sem acento

        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Empty(await f.SeededAsync());
        var ids = await f.Store.ListExternalIdsAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.Contains("node/10", ids);
    }

    [Fact]
    public async Task RunDue_PlaceRejectedByCuration_NeverComesBack()
    {
        var f = new Fixture();
        f.Connector.Places.Add(Place("20", "Bar Que Fechou", "estabelecimento"));
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        var seeded = Assert.Single(await f.SeededAsync());
        Assert.True(await f.CreateMapService().ValidateAsync(TerritoryA, seeded.Id, Curator, MapEntityStatus.Rejected, CancellationToken.None));

        await f.MakeDueAsync();
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        var after = Assert.Single(await f.SeededAsync());
        Assert.Equal(MapEntityStatus.Rejected, after.Status);
    }

    [Fact]
    public async Task Update_DisablingTheSource_HidesItsSuggestions_ButKeepsValidatedPlaces_AndStopsRunning()
    {
        var f = new Fixture();
        f.Connector.Places.Add(Place("30", "Mirante do Teste"));
        f.Connector.Places.Add(Place("31", "Praia do Teste", dLat: 0.003));
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        var seeded = await f.SeededAsync();
        var validated = seeded.Single(e => e.Name == "Mirante do Teste");
        Assert.True(await f.CreateMapService().ValidateAsync(TerritoryA, validated.Id, Curator, MapEntityStatus.Validated, CancellationToken.None));

        var off = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", false, null, CancellationToken.None);

        Assert.True(off.IsSuccess, off.Message);
        Assert.False(off.Value!.Enabled);
        var visible = await f.CreateMapService().ListEntitiesAsync(TerritoryA, null, CancellationToken.None);
        Assert.Contains(visible, e => e.Id == validated.Id);
        Assert.DoesNotContain(visible, e => e.Name == "Praia do Teste");

        await f.MakeDueAsync();
        var callsBefore = f.Connector.Calls;
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        // Desligada aqui; o outro território ativo só vence de novo daqui a 7 dias.
        Assert.Equal(callsBefore, f.Connector.Calls);

        // Religada: as sugestões voltam.
        var on = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", true, null, CancellationToken.None);
        Assert.True(on.IsSuccess, on.Message);
        Assert.Contains(await f.CreateMapService().ListEntitiesAsync(TerritoryA, null, CancellationToken.None), e => e.Name == "Praia do Teste");
    }

    [Fact]
    public async Task Update_Refresh_MustStayWithinTheSourceLimits_AndZeroGoesBackToDefault()
    {
        var f = new Fixture();

        var tooOften = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", null, 60, CancellationToken.None);
        Assert.False(tooOften.IsSuccess);
        Assert.Equal(CommunityError.Invalid, tooOften.Error);

        var daily = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", null, 24 * 60, CancellationToken.None);
        Assert.True(daily.IsSuccess, daily.Message);
        Assert.Equal(24 * 60, daily.Value!.RefreshMinutes);
        Assert.False(daily.Value.RefreshIsDefault);

        var reset = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", null, 0, CancellationToken.None);
        Assert.True(reset.IsSuccess, reset.Message);
        Assert.Equal(7 * 24 * 60, reset.Value!.RefreshMinutes);
        Assert.True(reset.Value.RefreshIsDefault);
    }

    [Fact]
    public async Task List_ShowsEverySource_OnByDefault_AndOnlyCurationCanSeeIt()
    {
        var f = new Fixture();

        var asCurator = await f.Service.ListAsync(Curator, TerritoryA, CancellationToken.None);
        var asVisitor = await f.Service.ListAsync(Guid.NewGuid(), TerritoryA, CancellationToken.None);

        Assert.True(asCurator.IsSuccess, asCurator.Message);
        Assert.Equal(ExternalDataSourceCatalog.All.Count, asCurator.Value!.Count);
        Assert.All(asCurator.Value, v => Assert.True(v.Enabled && v.EnabledIsDefault));
        Assert.Equal(CommunityError.Forbidden, asVisitor.Error);
    }

    [Fact]
    public async Task Update_OfficialRiskAlerts_OnlyAdministrationCanTurnOff()
    {
        var f = new Fixture();

        var byCurator = await f.Service.UpdateAsync(Curator, TerritoryA, ExternalDataSourceCatalog.InmetAvisos, false, null, CancellationToken.None);
        var byAdmin = await f.Service.UpdateAsync(Admin, TerritoryA, ExternalDataSourceCatalog.InmetAvisos, false, null, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, byCurator.Error);
        Assert.True(byAdmin.IsSuccess, byAdmin.Message);
        Assert.False(byAdmin.Value!.Enabled);
    }

    [Fact]
    public async Task RunDue_WhenTheSourceFails_RecordsTheError_AndRetriesSoonerWithBackoff()
    {
        var f = new Fixture();
        f.Connector.Fail = true;
        var now = DateTime.UtcNow;

        await f.Service.RunDueAsync(now, CancellationToken.None);

        var setting = await f.Store.GetSettingAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.Equal(TerritoryDataSourceSetting.StatusError, setting!.LastStatus);
        Assert.Contains("504", setting.LastError);
        Assert.Equal(1, setting.ConsecutiveFailures);
        Assert.Equal(now.AddMinutes(30), setting.NextRunAtUtc);

        await f.Service.RunDueAsync(now.AddMinutes(31), CancellationToken.None);
        setting = await f.Store.GetSettingAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.Equal(2, setting!.ConsecutiveFailures);
        Assert.Equal(now.AddMinutes(31 + 60), setting.NextRunAtUtc);
    }

    [Fact]
    public async Task RunDue_WhenTheSourceTimesOut_CountsAsAFailure_NotAsCancellation()
    {
        var f = new Fixture();
        f.Connector.TimeOut = true;

        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        var setting = await f.Store.GetSettingAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.Equal(TerritoryDataSourceSetting.StatusError, setting!.LastStatus);
        Assert.Equal(1, setting.ConsecutiveFailures);
    }

    [Fact]
    public async Task RunDue_CurationChangeWhileTheSourceRuns_IsNotUndoneByTheRunResult()
    {
        var f = new Fixture();
        f.Connector.Places.Add(Place("40", "Lugar Durante"));
        f.Connector.DuringFetch = async () =>
        {
            var off = await f.Service.UpdateAsync(Curator, TerritoryA, "osm", false, 24 * 60, CancellationToken.None);
            Assert.True(off.IsSuccess, off.Message);
        };

        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        var setting = await f.Store.GetSettingAsync(TerritoryA, "osm", CancellationToken.None);
        Assert.False(setting!.Enabled);
        Assert.Equal(24 * 60, setting.RefreshMinutes);
        Assert.Equal(TerritoryDataSourceSetting.StatusOk, setting.LastStatus);
    }

    [Fact]
    public async Task ListPaged_WithADisabledSource_HidesItsSuggestionsBeforePagingAndCounting()
    {
        var f = new Fixture();
        for (var i = 0; i < 5; i++)
            f.Connector.Places.Add(Place($"p{i}", $"Lugar Paginado {i}", dLat: i * 0.001));
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        var publicBefore = (await f.CreateMapService().ListEntitiesAsync(TerritoryA, null, CancellationToken.None)).Count;
        Assert.True((await f.Service.UpdateAsync(Curator, TerritoryA, "osm", false, null, CancellationToken.None)).IsSuccess);

        var page = await f.CreateMapService().ListEntitiesPagedAsync(TerritoryA, null, new PaginationParameters(1, 50), CancellationToken.None);

        Assert.Equal(publicBefore - 5, page.TotalCount);
        Assert.Equal(page.TotalCount, page.Items.Count);
        Assert.DoesNotContain(page.Items, e => e.Name.StartsWith("Lugar Paginado", StringComparison.Ordinal));
    }


    private static ExternalAlert Alert(string id, string title, DateTime expires, double? lat = null, string? severity = null) =>
        new(id, title, $"Descrição {id}", expires,
            lat is null ? Array.Empty<AlertPoint>() : new[] { new AlertPoint(lat.Value, Lng) }, severity);

    [Fact]
    public async Task OfficialAlerts_AreTheSameAsTheFeed_MostSevereFirst_AndLeaveWhenTheyExpire()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Weather.Alerts.Add(Alert("inmet:a", "Aviso de tempestade — perigo potencial", now.AddHours(2), severity: OfficialAlertSeverity.Watch));
        f.Weather.Alerts.Add(Alert("inmet:b", "Aviso de onda de calor — grande perigo", now.AddHours(48), severity: OfficialAlertSeverity.Emergency));
        await f.Service.RunDueAsync(now, CancellationToken.None);

        var view = await f.Service.ListOfficialAlertsAsync(TerritoryA, now, CancellationToken.None);

        Assert.Equal(new[] { OfficialAlertSeverity.Emergency, OfficialAlertSeverity.Watch }, view.Alerts.Select(a => a.Severity).ToArray());
        var posts = await f.AlertPostsAsync();
        Assert.Equal(posts.Select(p => p.Id).OrderBy(id => id), view.Alerts.Select(a => a.PostId).OrderBy(id => id));
        Assert.All(view.Alerts, a => Assert.Equal("Fonte: INMET", a.Attribution));
        Assert.Empty(view.UncheckedSources);

        // A tempestade venceu e ninguém sincronizou de novo: some daqui também.
        var later = await f.Service.ListOfficialAlertsAsync(TerritoryA, now.AddHours(3), CancellationToken.None);
        Assert.Equal("Aviso de onda de calor — grande perigo", Assert.Single(later.Alerts).Title);
    }

    [Fact]
    public async Task OfficialAlerts_SourceNeverChecked_OrTooOld_IsReported_InsteadOfSayingThereIsNothing()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        var inmet = ExternalDataSourceCatalog.Find(ExternalDataSourceCatalog.InmetAvisos)!.Name;

        Assert.Contains(inmet, (await f.Service.ListOfficialAlertsAsync(TerritoryA, now, CancellationToken.None)).UncheckedSources);

        await f.Service.RunDueAsync(now, CancellationToken.None);
        Assert.Empty((await f.Service.ListOfficialAlertsAsync(TerritoryA, now.AddHours(1), CancellationToken.None)).UncheckedSources);
        Assert.Contains(inmet, (await f.Service.ListOfficialAlertsAsync(TerritoryA, now.AddDays(2), CancellationToken.None)).UncheckedSources);
    }

    [Fact]
    public async Task OfficialAlerts_PartialFetch_PublishesWhatCame_ButTheSourceIsNotChecked()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Weather.Alerts.Add(Alert("inmet:p", "Aviso de tempestade — perigo", now.AddHours(5), severity: OfficialAlertSeverity.Warning));
        f.Weather.Partial = true;

        await f.Service.RunDueAsync(now, CancellationToken.None);

        var view = await f.Service.ListOfficialAlertsAsync(TerritoryA, now, CancellationToken.None);
        Assert.Single(view.Alerts);
        Assert.Contains(ExternalDataSourceCatalog.Find(ExternalDataSourceCatalog.InmetAvisos)!.Name, view.UncheckedSources);
    }

    [Fact]
    public async Task Alerts_OnlyHighRisk_NotifiesTheMembers_OncePerAlert()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        const string heat = "Aviso de onda de calor — grande perigo";
        f.Weather.Alerts.Add(Alert("inmet:c", "Aviso de tempestade — perigo potencial", now.AddHours(6), severity: OfficialAlertSeverity.Watch));
        f.Weather.Alerts.Add(Alert("inmet:d", heat, now.AddHours(6), severity: OfficialAlertSeverity.Emergency));
        await f.Service.RunDueAsync(now, CancellationToken.None);

        // O mesmo aviso renovado só estende o prazo: não avisa de novo.
        f.Weather.Alerts.Add(Alert("inmet:e", heat, now.AddHours(30), severity: OfficialAlertSeverity.Emergency));
        await f.MakeDueAsync(ExternalDataSourceCatalog.InmetAvisos);
        await f.Service.RunDueAsync(now.AddHours(1), CancellationToken.None);

        var message = Assert.Single(f.Data.OutboxMessages, m => m.Type == "notification.dispatch");
        var payload = System.Text.Json.JsonSerializer.Deserialize<Arah.Application.Models.NotificationDispatchPayload>(
            message.PayloadJson, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal("alert.created", payload!.Kind);
        Assert.Equal(heat, payload.Title);
        Assert.NotEmpty(payload.Recipients);
    }

    [Fact]
    public async Task Alerts_OfficialAlertsArePublishedForEveryone_InTheFeedAndOnTheMap()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Weather.Alerts.Add(Alert("inmet:1", "Aviso de tempestade — perigo", now.AddHours(12)));

        await f.Service.RunDueAsync(now, CancellationToken.None);

        var post = Assert.Single(await f.AlertPostsAsync());
        Assert.Equal(PostVisibility.Public, post.Visibility);
        Assert.Equal(PostStatus.Published, post.Status);
        Assert.Equal("Aviso de tempestade — perigo", post.Title);
        Assert.Contains("Fonte: INMET", post.Content);
        var anchor = Assert.Single(await f.Anchors.ListByPostIdsAsync(new[] { post.Id }, CancellationToken.None));
        Assert.Equal(Lat, anchor.Latitude, 4); // aviso para a área toda: pin no centro do território
    }

    [Fact]
    public async Task Alerts_NewFireFocusesInOneRun_BecomeOneGroupedPost_AndAreNotRepeated()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Fires.Alerts.Add(Alert("inpe:a", "Foco de calor detectado perto do território", now.AddHours(40), Lat));
        f.Fires.Alerts.Add(Alert("inpe:b", "Foco de calor detectado perto do território", now.AddHours(44), Lat + 0.01));
        f.Fires.Alerts.Add(Alert("inpe:c", "Foco de calor detectado perto do território", now.AddHours(46), Lat + 0.02));

        await f.Service.RunDueAsync(now, CancellationToken.None);
        await f.MakeDueAsync(ExternalDataSourceCatalog.InpeQueimadas);
        await f.Service.RunDueAsync(now.AddMinutes(1), CancellationToken.None);

        var post = Assert.Single(await f.AlertPostsAsync());
        Assert.StartsWith("3 ×", post.Title);
        Assert.Equal(3, (await f.Anchors.ListByPostIdsAsync(new[] { post.Id }, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Alerts_TheSameWarningRepeated_IsOnePost_ThatStaysUntilTheLastOneEnds()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        const string storm = "Aviso de tempestade — perigo potencial";
        f.Weather.Alerts.Add(Alert("inmet:10", storm, now.AddHours(6)));
        f.Weather.Alerts.Add(Alert("inmet:11", storm, now.AddHours(12)));
        await f.Service.RunDueAsync(now, CancellationToken.None);

        f.Weather.Alerts.Add(Alert("inmet:12", storm, now.AddHours(30)));
        await f.MakeDueAsync(ExternalDataSourceCatalog.InmetAvisos);
        await f.Service.RunDueAsync(now.AddHours(1), CancellationToken.None);

        var post = Assert.Single(await f.AlertPostsAsync());
        Assert.Equal(storm, post.Title);

        // Os dois primeiros venceram, o terceiro não: o post continua.
        await f.MakeDueAsync(ExternalDataSourceCatalog.InmetAvisos);
        await f.Service.RunDueAsync(now.AddHours(13), CancellationToken.None);
        Assert.Equal(PostStatus.Published, Assert.Single(await f.AlertPostsAsync()).Status);
    }

    [Fact]
    public async Task Alerts_Expired_LeaveTheFeed_OnTheNextRun()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Weather.Alerts.Add(Alert("inmet:2", "Aviso de chuvas intensas — perigo potencial", now.AddHours(2)));
        await f.Service.RunDueAsync(now, CancellationToken.None);
        f.Weather.Alerts.Clear();

        await f.MakeDueAsync(ExternalDataSourceCatalog.InmetAvisos);
        await f.Service.RunDueAsync(now.AddHours(3), CancellationToken.None);

        var post = Assert.Single(await f.AlertPostsAsync());
        Assert.Equal(PostStatus.Hidden, post.Status);
    }

    [Fact]
    public async Task Alerts_Expired_LeaveTheFeed_WhenTheFeedOpens_EvenWithoutAScheduledRun()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Weather.Alerts.Add(Alert("inmet:9", "Aviso de tempestade — perigo potencial", now.AddHours(2)));
        await f.Service.RunDueAsync(now, CancellationToken.None);
        Assert.Equal(PostStatus.Published, Assert.Single(await f.AlertPostsAsync()).Status);

        // Ninguém sincronizou de novo; o feed é aberto depois do vencimento.
        var swept = await f.Service.HideExpiredAlertsAsync(TerritoryA, now.AddHours(3), CancellationToken.None);

        Assert.True(swept);
        Assert.Equal(PostStatus.Hidden, Assert.Single(await f.AlertPostsAsync()).Status);
        // Logo em seguida não confere de novo (não pesa a cada abertura do feed).
        Assert.False(await f.Service.HideExpiredAlertsAsync(TerritoryA, now.AddHours(3).AddMinutes(1), CancellationToken.None));
    }

    [Fact]
    public async Task Alerts_TurningTheSourceOff_HidesItsAlertsInForce()
    {
        var f = new Fixture(withAlerts: true);
        var now = DateTime.UtcNow;
        f.Fires.Alerts.Add(Alert("inpe:z", "Foco de calor detectado perto do território", now.AddHours(40), Lat));
        await f.Service.RunDueAsync(now, CancellationToken.None);

        var off = await f.Service.UpdateAsync(Curator, TerritoryA, ExternalDataSourceCatalog.InpeQueimadas, false, null, CancellationToken.None);

        Assert.True(off.IsSuccess, off.Message);
        Assert.Equal(PostStatus.Hidden, Assert.Single(await f.AlertPostsAsync()).Status);
    }

    [Fact]
    public async Task RunNow_SourceWithoutConnectorYet_IsConflict()
    {
        var f = new Fixture();

        var result = await f.Service.RunNowAsync(Curator, TerritoryA, ExternalDataSourceCatalog.Overture, CancellationToken.None);

        Assert.Equal(CommunityError.Conflict, result.Error);
    }

    [Theory]
    [InlineData("Cachoeira do Sonho!", "cachoeiradosonho")]
    [InlineData("  Padaria São João ", "padariasaojoao")]
    [InlineData("", "")]
    public void NameKey_IgnoresAccentsCaseAndPunctuation(string name, string expected) =>
        Assert.Equal(expected, TerritoryDataSourceService.NameKey(name));

    [Fact]
    public void Jitter_StaysWithinTenPercentAndOneHour()
    {
        for (var i = 0; i < 50; i++)
        {
            var id = Guid.NewGuid();
            Assert.InRange(TerritoryDataSourceService.Jitter(id, TimeSpan.FromDays(7)), TimeSpan.Zero, TimeSpan.FromHours(1));
            Assert.InRange(TerritoryDataSourceService.Jitter(id, TimeSpan.FromHours(1)), TimeSpan.Zero, TimeSpan.FromMinutes(6));
        }
    }

    [Fact]
    public async Task RunDue_PlaceDetails_AreStored_AndRefreshedForPlacesAlreadyImported()
    {
        var f = new Fixture();
        f.Connector.Places.Add(Place("30", "Pousada do Teste", "estabelecimento", kind: MapPlaceKind.Lodging) with
        {
            Details = new ExternalPlaceDetails(Address: "Rua das Flores, 10 – Centro", Phone: "+55 19 99999-0000")
        });
        f.Connector.Places.Add(Place("31", "Praça Sem Detalhe", "espaço público", 0.001));

        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        var seeded = await f.SeededAsync();
        var pousada = seeded.Single(e => e.Name == "Pousada do Teste");
        var praca = seeded.Single(e => e.Name == "Praça Sem Detalhe");
        var details = await f.Service.GetPlaceDetailsAsync(TerritoryA, pousada.Id, null, CancellationToken.None);
        Assert.Equal("Rua das Flores, 10 – Centro", details!.Address);
        Assert.Null(details.ImageUrl);
        Assert.Null(await f.Service.GetPlaceDetailsAsync(TerritoryA, praca.Id, null, CancellationToken.None));

        // Lugar já importado ganha foto e descrição na execução seguinte, sem virar outro ponto.
        f.Connector.Places[0] = f.Connector.Places[0] with
        {
            Details = new ExternalPlaceDetails(
                Description: "Pousada no centro histórico.",
                ImageUrl: "https://upload.wikimedia.org/x/800px-Pousada.jpg",
                ImageCredit: "Foto: Fulano · CC BY-SA 4.0 · Wikimedia Commons",
                Address: "Rua das Flores, 10 – Centro")
        };
        await f.MakeDueAsync();
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(2, (await f.SeededAsync()).Count);
        details = await f.Service.GetPlaceDetailsAsync(TerritoryA, pousada.Id, null, CancellationToken.None);
        Assert.Equal("Pousada no centro histórico.", details!.Description);
        Assert.Equal("Foto: Fulano · CC BY-SA 4.0 · Wikimedia Commons", details.ImageCredit);

        // A fonte tirou tudo o que dizia do lugar: os detalhes antigos saem.
        f.Connector.Places[0] = f.Connector.Places[0] with { Details = null };
        await f.MakeDueAsync();
        await f.Service.RunDueAsync(DateTime.UtcNow, CancellationToken.None);
        Assert.Null(await f.Service.GetPlaceDetailsAsync(TerritoryA, pousada.Id, null, CancellationToken.None));

        // Outro território, ou um lugar que não existe: nada.
        Assert.Null(await f.Service.GetPlaceDetailsAsync(Guid.NewGuid(), pousada.Id, null, CancellationToken.None));
        Assert.Null(await f.Service.GetPlaceDetailsAsync(TerritoryA, Guid.NewGuid(), null, CancellationToken.None));
    }
}
