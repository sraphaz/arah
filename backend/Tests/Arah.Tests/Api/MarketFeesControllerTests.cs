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
}
