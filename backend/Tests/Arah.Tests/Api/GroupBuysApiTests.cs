using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.GroupBuys;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Compra coletiva pela API: autenticação, lista e quem pode organizar.</summary>
public sealed class GroupBuysApiTests
{
    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/group-buys?territoryId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NonMember_GetsEmptyList_CannotOrganize_AndMissingIs404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "group-buy-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var territoryId = Guid.NewGuid();

        var list = await client.GetFromJsonAsync<ListGroupBuysResponse>($"api/v1/group-buys?territoryId={territoryId}");
        var create = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            territoryId, "Placas solares", null, "famílias", 30, new[] { new GroupBuyTierDto(10, 350_000) }, DateTime.UtcNow.AddDays(10)));
        var missing = await client.GetAsync($"api/v1/group-buys/{Guid.NewGuid()}");

        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Create_WithNullTier_Returns400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "group-buy-null-tier");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var create = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            Guid.NewGuid(), "Placas solares", null, "famílias", 30, new GroupBuyTierDto[] { null! }, DateTime.UtcNow.AddDays(10)));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
    }
}
