using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Marketplace;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Taxas públicas do Mercado: sem login, e vender não exige assinatura.</summary>
public sealed class MarketFeesControllerTests
{
    private static readonly Guid ActiveTerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task MarketFees_AreReadableWithoutLogin_AndNeverRequireASubscription()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MarketFeesResponse>();
        Assert.NotNull(body);
        Assert.False(body!.SubscriptionRequired);
        Assert.False(body.CanEdit);
    }

    [Fact]
    public async Task MarketFees_UnknownTerritory_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/territories/{Guid.NewGuid()}/market-fees");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangingTheSplitOrRates_RequiresLogin()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var split = await client.PutAsJsonAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees/split",
            new UpdateMarketFeeSplitRequest(40m, 30m, 30m));
        var rates = await client.PutAsJsonAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees/rates",
            new UpdateMarketFeeRatesRequest(8m, null));

        Assert.Equal(HttpStatusCode.Unauthorized, split.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, rates.StatusCode);
    }

    [Fact] // AC-F66-1, AC-F66-6
    public async Task MarketFees_ShowTheTwoLayers_WithDefaultsWhenTheTerritoryConfiguredNothing()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var body = await client.GetFromJsonAsync<MarketFeesResponse>($"api/v1/territories/{ActiveTerritoryId}/market-fees");

        Assert.NotNull(body);
        Assert.Equal(4m, body!.PlatformPercent);
        Assert.Equal(3m, body.TerritoryPercent);
        Assert.Equal(10m, body.TerritoryMaxPercent);
        Assert.Equal(50m, body.PartnerShareOfTerritoryPercent);
        Assert.Null(body.Split);
        var product = Assert.Single(body.Fees, f => f.ItemType == "PRODUCT");
        Assert.Equal(7m, product.Percent);
        Assert.Equal(3m, product.TerritoryPercent);
        Assert.Equal(4m, product.PlatformPercent);
    }

    [Fact] // AC-F66-2
    public async Task Admin_CannotSetTheTerritoryLayerAboveTen_NorEditTheOldSplit()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external"));

        var tooHigh = await client.PutAsJsonAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees/rates",
            new UpdateMarketFeeRatesRequest(11m, null));
        var split = await client.PutAsJsonAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees/split",
            new UpdateMarketFeeSplitRequest(0m, 50m, 50m));
        var ok = await client.PutAsJsonAsync($"api/v1/territories/{ActiveTerritoryId}/market-fees/rates",
            new UpdateMarketFeeRatesRequest(5m, null));

        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, split.StatusCode);
        ok.EnsureSuccessStatusCode();
        var body = await ok.Content.ReadFromJsonAsync<MarketFeesResponse>();
        Assert.Equal(5m, body!.TerritoryPercent);
        Assert.Equal(9m, Assert.Single(body.Fees, f => f.ItemType == "PRODUCT").Percent);
    }

    [Fact] // AC-F66-3
    public async Task PlatformLayer_IsPublic_AndOnlyTheAdminSchedulesIt_WithSixtyDaysNotice()
    {
        using var factory = new ApiFactory();
        using var anonymous = factory.CreateClient();
        using var resident = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(resident, await AuthTestHelper.LoginForTokenAsync(resident, "google", "resident-external"));
        using var admin = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(admin, await AuthTestHelper.LoginForTokenAsync(admin, "google", "admin-external"));

        var current = await anonymous.GetFromJsonAsync<PlatformFeeLayerResponse>("api/v1/market-fees/platform");
        Assert.Equal(4m, current!.PlatformPercent);
        Assert.Null(current.ScheduledPercent);

        var far = DateTimeOffset.UtcNow.AddDays(61);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("api/v1/market-fees/platform", new SchedulePlatformFeeRequest(5m, far))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await resident.PostAsJsonAsync("api/v1/market-fees/platform", new SchedulePlatformFeeRequest(5m, far))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("api/v1/market-fees/platform", new SchedulePlatformFeeRequest(5m, DateTimeOffset.UtcNow.AddDays(10)))).StatusCode);

        var scheduled = await admin.PostAsJsonAsync("api/v1/market-fees/platform", new SchedulePlatformFeeRequest(5m, far));
        scheduled.EnsureSuccessStatusCode();
        var body = await scheduled.Content.ReadFromJsonAsync<PlatformFeeLayerResponse>();
        Assert.Equal(4m, body!.PlatformPercent);
        Assert.Equal(5m, body.ScheduledPercent);

        var fees = await anonymous.GetFromJsonAsync<MarketFeesResponse>($"api/v1/territories/{ActiveTerritoryId}/market-fees");
        Assert.Equal(4m, fees!.PlatformPercent);
        Assert.Equal(5m, fees.ScheduledPlatformPercent);
    }
}
