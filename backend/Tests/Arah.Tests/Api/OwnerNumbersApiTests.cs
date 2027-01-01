using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Insights;
using Arah.Api.Contracts.Users;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>GET territories/{id}/my-numbers: exige login e cada pessoa só recebe os seus números.</summary>
public sealed class OwnerNumbersApiTests
{
    [Fact]
    public async Task EachPerson_OnlyGetsTheirOwnNumbers()
    {
        using var factory = new ApiFactory();
        var territoryId = Guid.NewGuid();
        var url = $"api/v1/territories/{territoryId}/my-numbers";
        using var owner = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(url)).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(owner, await AuthTestHelper.LoginForTokenAsync(owner, "google", "numbers-owner"));
        using var neighbor = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(neighbor, await AuthTestHelper.LoginForTokenAsync(neighbor, "google", "numbers-neighbor"));
        var profile = await owner.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), territoryId, profile!.Id, "Horta da Lúcia", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        factory.GetDataStore().TerritoryStores.Add(store);
        factory.GetDataStore().Checkouts.Add(new Checkout(
            Guid.NewGuid(), territoryId, Guid.NewGuid(), store.Id, CheckoutStatus.Paid, "BRL", 30m, 1m, 31m, now, now));

        var mine = await owner.GetFromJsonAsync<OwnerNumbersResponse>(url);
        var theirs = await neighbor.GetFromJsonAsync<OwnerNumbersResponse>(url);

        // Os dois meses juntos: o mês pode virar entre a venda e o pedido.
        var months = new[] { mine!.Store!.Current, mine.Store.Previous };
        Assert.Equal(new StoreMonthResponse(1, 30m, "BRL"), Assert.Single(months, m => m.Sales > 0));
        Assert.Null(mine.Stays);
        Assert.Null(theirs!.Store);
        Assert.Null(theirs.Stays);
    }
}
