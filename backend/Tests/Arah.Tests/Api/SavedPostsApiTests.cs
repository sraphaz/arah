using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Users;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Salvos no servidor: guardar, listar com título e autor, não duplicar e tirar.
/// </summary>
public sealed class SavedPostsApiTests
{
    private static readonly Guid WelcomePostId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("api/v1/users/me/saved-posts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Save_List_SaveAgain_AndRemove()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "saved-posts-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsync($"api/v1/users/me/saved-posts/{WelcomePostId}", null)).StatusCode);
        // Guardar de novo não duplica.
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsync($"api/v1/users/me/saved-posts/{WelcomePostId}", null)).StatusCode);

        var list = await client.GetFromJsonAsync<ListSavedPostsResponse>("api/v1/users/me/saved-posts");
        var item = Assert.Single(list!.Items);
        Assert.Equal(WelcomePostId, item.PostId);
        Assert.Equal("Bem-vindos ao Vale!", item.Title);
        Assert.False(string.IsNullOrWhiteSpace(item.AuthorName));

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync($"api/v1/users/me/saved-posts/{WelcomePostId}")).StatusCode);
        var after = await client.GetFromJsonAsync<ListSavedPostsResponse>("api/v1/users/me/saved-posts");
        Assert.Empty(after!.Items);
    }

    [Fact]
    public async Task Save_UnknownPost_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "saved-posts-user-2");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var response = await client.PutAsync($"api/v1/users/me/saved-posts/{Guid.NewGuid()}", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
