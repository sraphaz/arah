using Arah.Application.Common;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services;
using Arah.Application.Services.DataSources;
using Arah.Domain.DataSources;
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

    private sealed class Fixture
    {
        public InMemoryDataStore Data { get; } = new();
        public InMemorySharedStore Shared { get; } = new();
        public InMemoryTerritoryDataSourceStore Store { get; } = new();
        public FakeConnector Connector { get; } = new();
        public InMemoryMapRepository Map { get; }
        public AccessEvaluator Access { get; }
        public TerritoryDataSourceService Service { get; }

        public Fixture()
        {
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
                new DataSourcesOptions { MaxRunsPerTick = 10 });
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

        /// <summary>Faz a fonte vencer de novo (como se a frequência tivesse passado).</summary>
        public async Task MakeDueAsync()
        {
            var setting = await Store.GetSettingAsync(TerritoryA, ExternalDataSourceCatalog.OpenStreetMap, CancellationToken.None);
            await Store.UpsertSettingAsync(setting! with { NextRunAtUtc = DateTime.UtcNow.AddMinutes(-1) }, CancellationToken.None);
        }
    }

    private static ExternalPlace Place(string id, string name, string category = "espaço natural", double dLat = 0, double dLng = 0) =>
        new($"node/{id}", name, category, Lat + dLat, Lng + dLng);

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
        f.Connector.Places.Add(Place("1", "Cachoeira do Teste Um"));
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
}
