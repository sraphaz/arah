using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Stays;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Hospedagem (FASE18) pela API: sessão, quem não é membro e validação dos tipos.</summary>
public sealed class StaysApiTests
{
    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"api/v1/stays?territoryId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NonMember_GetsEmptyList_CannotHost_AndBadKindIs400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "stay-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var territoryId = Guid.NewGuid();

        var list = await client.GetFromJsonAsync<ListStayListingsResponse>($"api/v1/stays?territoryId={territoryId}");
        var create = await client.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 2, null, null));
        var badKind = await client.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "1", 4, 18_000, 2, null, null));
<<<<<<< HEAD
=======
        var combined = await client.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome, PrivateRoom", 4, 18_000, 2, null, null));
>>>>>>> origin/main
        var missing = await client.GetAsync($"api/v1/stays/{Guid.NewGuid()}");
        var requests = await client.GetFromJsonAsync<ListStayRequestsResponse>($"api/v1/stays/requests?territoryId={territoryId}&role=host");

        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badKind.StatusCode);
<<<<<<< HEAD
=======
        Assert.Equal(HttpStatusCode.BadRequest, combined.StatusCode);
>>>>>>> origin/main
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Empty(requests!.Items);
    }
}
