using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Deliveries;
using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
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

    [Fact] // AC-F21-10
    public async Task CourierLocation_GoesFromTheCourierToWhoRequested_AndTheDeliveryDoesNotShowIt()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        var requester = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "delivery-requester");
        var courier = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "delivery-courier");
        var now = DateTime.UtcNow;
        var run = new DeliveryRequest(Guid.NewGuid(), territoryId, requester.User.Id, "Padaria", "Casa 4", "Pão", DeliverySize.Small, null,
            DeliveryStatus.Accepted, courier.User.Id, now, now, now);
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IDeliveryRepository>().AddRequestAsync(run, CancellationToken.None);
        }

        var url = $"api/v1/deliveries/{run.Id}/courier-location";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, requester.Token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(url, new ShareCourierLocationRequest(1, 1))).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, courier.Token);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(url, new ShareCourierLocationRequest(-23.7, null))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(url, new ShareCourierLocationRequest(-23.7, -45.6))).StatusCode);

        AuthTestHelper.SetupAuthenticatedClient(client, requester.Token);
        var seen = await client.GetFromJsonAsync<CourierLocationResponse>(url);
        Assert.Equal((-23.7, -45.6), (seen!.Latitude, seen.Longitude));
        Assert.DoesNotContain("-23.7", await client.GetStringAsync($"api/v1/deliveries/{run.Id}"));

        AuthTestHelper.SetupAuthenticatedClient(client, courier.Token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url)).StatusCode);
        AuthTestHelper.SetupAuthenticatedClient(client, requester.Token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync(url)).StatusCode);
    }
}
