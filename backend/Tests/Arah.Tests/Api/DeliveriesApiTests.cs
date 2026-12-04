using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Deliveries;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Entregas pela API: autenticação, lista vazia, filtros inválidos e quem pode entregar.</summary>
public sealed class DeliveriesApiTests
{
    [Fact]
    public async Task Deliveries_Auth_EmptyList_AndOnlyResidentsDeliver()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        var anonymous = await client.GetAsync($"api/v1/deliveries?territoryId={territoryId}");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "deliveries-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var list = await client.GetFromJsonAsync<ListDeliveriesResponse>($"api/v1/deliveries?territoryId={territoryId}&scope=open");
        var badScope = await client.GetAsync($"api/v1/deliveries?territoryId={territoryId}&scope=2");
        var noCourier = await client.GetAsync($"api/v1/deliveries/courier?territoryId={territoryId}");
        var notResident = await client.PutAsJsonAsync("api/v1/deliveries/courier", new CourierRequest(territoryId, "Bicycle", true));
        var badVehicle = await client.PutAsJsonAsync("api/v1/deliveries/courier", new CourierRequest(territoryId, "Foguete", true));
        var notMember = await client.PostAsJsonAsync("api/v1/deliveries",
            new CreateDeliveryRequest(territoryId, "Padaria", "Casa 4", "Pão", "Small", null));
        var missing = await client.GetAsync($"api/v1/deliveries/{Guid.NewGuid()}");

        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, badScope.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, noCourier.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, notResident.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badVehicle.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, notMember.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
