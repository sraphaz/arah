using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Feed;
using Arah.Domain.Feed;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Abrir um post ou os comentários dele pelo id segue as regras do feed: ter o link não basta.</summary>
public sealed class PostByLinkApiTests
{
    private static readonly Guid TerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly string[] Routes = { "post-detail", "post-comments" };

    private static async Task<HttpClient> LoginAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        return client;
    }

    private static async Task<Guid> PostAsync(HttpClient author, string visibility)
    {
        var response = await author.PostAsJsonAsync(
            $"api/v1/feed?territoryId={TerritoryId}",
            new CreatePostRequest("Reunião", "Sábado, na praça", "GENERAL", visibility, null, null, null, null));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FeedItemResponse>())!.Id;
    }

    private static async Task AssertOpensAsync(HttpClient client, Guid postId, HttpStatusCode expected)
    {
        foreach (var route in Routes)
        {
            var response = await client.GetAsync($"api/v2/journeys/feed/{route}?territoryId={TerritoryId}&postId={postId}");
            Assert.True(expected == response.StatusCode, $"{route}: {response.StatusCode}, esperado {expected}");
        }
    }

    [Fact]
    public async Task ResidentsOnlyPost_OpensForResidents_AndIsNotFoundForVisitors()
    {
        using var factory = new ApiFactory();
        using var author = await LoginAsync(factory, "resident-external");
        using var visitor = await LoginAsync(factory, "post-link-visitor");

        var residentsOnly = await PostAsync(author, "RESIDENTSONLY");
        var open = await PostAsync(author, "PUBLIC");

        await AssertOpensAsync(author, residentsOnly, HttpStatusCode.OK);
        await AssertOpensAsync(visitor, residentsOnly, HttpStatusCode.NotFound);
        await AssertOpensAsync(visitor, open, HttpStatusCode.OK);
    }

    [Fact]
    public async Task HiddenPost_OpensOnlyForWhoWroteIt()
    {
        using var factory = new ApiFactory();
        using var author = await LoginAsync(factory, "resident-external");
        using var visitor = await LoginAsync(factory, "post-link-hidden");
        var postId = await PostAsync(author, "PUBLIC");

        var posts = factory.GetDataStore().Posts;
        var post = posts.Single(p => p.Id == postId);
        posts[posts.IndexOf(post)] = new CommunityPost(
            post.Id, post.TerritoryId, post.AuthorUserId, post.Title, post.Content, post.Type, post.Visibility,
            PostStatus.Hidden, post.MapEntityId, post.CreatedAtUtc);

        await AssertOpensAsync(author, postId, HttpStatusCode.OK);
        await AssertOpensAsync(visitor, postId, HttpStatusCode.NotFound);
    }
}
