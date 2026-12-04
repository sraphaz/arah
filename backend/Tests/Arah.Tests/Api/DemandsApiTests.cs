using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Demands;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Demandas e ofertas pela API: autenticação, lista e quem pode pedir.</summary>
public sealed class DemandsApiTests
{
    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/demands?territoryId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_EmptyTerritory_ReturnsEmptyPage_AndNonResidentCannotCreate()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "demands-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var territoryId = Guid.NewGuid();

        var list = await client.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}");
        var create = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Service", "Conserto de bicicleta", null, null, null, null, "Public"));
        var badKind = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Nave", "Conserto", null, null, null, null, null));
        var missing = await client.GetAsync($"api/v1/demands/{Guid.NewGuid()}");

        Assert.Empty(list!.Items);
        Assert.False(list.HasMore);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badKind.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
