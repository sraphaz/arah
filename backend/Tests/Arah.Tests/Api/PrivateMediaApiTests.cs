using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arah.Api.Contracts.Chat;
using Arah.Api.Contracts.Feed;
using Arah.Api.Contracts.Journeys.Feed;
using Arah.Api.Contracts.Media;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// #720: fotos do chat e de posts só para moradores vêm com o endereço da API, que confere quem pede e entrega
/// o arquivo ela mesma. As públicas continuam com o link direto.
/// </summary>
public sealed class PrivateMediaApiTests
{
    private static readonly Guid TerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CuratorUserId = Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    /// <summary>PNG de 1×1 pixel.</summary>
    private static readonly byte[] Photo = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private static async Task<HttpClient> LoginAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        return client;
    }

    private static async Task<Guid> UploadAsync(HttpClient client)
    {
        var file = new ByteArrayContent(Photo);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var response = await client.PostAsync("api/v1/media/upload", new MultipartFormDataContent { { file, "file", "foto.png" } });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MediaAssetResponse>())!.Id;
    }

    private static async Task<FeedItemResponse> PostWithPhotoAsync(HttpClient client, string visibility, Guid mediaId)
    {
        var response = await client.PostAsJsonAsync(
            $"api/v1/feed?territoryId={TerritoryId}",
            new CreatePostRequest("Reunião", "Sábado, na praça", "GENERAL", visibility, null, null, null, new[] { mediaId }));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FeedItemResponse>())!;
    }

    [Fact]
    public async Task ResidentsOnlyPost_PhotoComesFromTheApi_AndOnlyOpensForResidents()
    {
        using var factory = new ApiFactory();
        using var resident = await LoginAsync(factory, "resident-external");
        using var visitor = await LoginAsync(factory, "private-media-visitor");
        var mediaId = await UploadAsync(resident);
        var link = PrivateMedia.LinkFor(mediaId);

        var post = await PostWithPhotoAsync(resident, "RESIDENTSONLY", mediaId);
        var feed = await resident.GetFromJsonAsync<List<FeedItemResponse>>($"api/v1/feed?territoryId={TerritoryId}");
        var journey = await resident.GetFromJsonAsync<TerritoryFeedJourneyResponse>(
            $"api/v2/journeys/feed/territory-feed?territoryId={TerritoryId}");

        Assert.Equal(new[] { link }, post.MediaUrls!);
        Assert.Equal(new[] { link }, feed!.Single(p => p.Id == post.Id).MediaUrls!);
        Assert.Equal(new[] { link }, journey!.Items.Single(i => i.Post.Id == post.Id).Media.Select(m => m.Url));

        using var opened = await resident.GetAsync(link);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        Assert.Equal("image/png", opened.Content.Headers.ContentType?.MediaType);
        Assert.True(opened.Headers.CacheControl?.NoStore);
        Assert.NotEmpty(await opened.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(link)).StatusCode);

        // Com o caminho no armazenamento, o arquivo local abriria sem login.
        var info = await resident.GetFromJsonAsync<MediaAssetResponse>($"{link}/info");
        Assert.Equal(string.Empty, info!.StorageKey);
    }

    [Fact]
    public async Task PublicPost_KeepsTheDirectLink()
    {
        using var factory = new ApiFactory();
        using var resident = await LoginAsync(factory, "resident-external");
        var mediaId = await UploadAsync(resident);

        var post = await PostWithPhotoAsync(resident, "PUBLIC", mediaId);

        Assert.NotEqual(PrivateMedia.LinkFor(mediaId), Assert.Single(post.MediaUrls!));
    }

    [Fact]
    public async Task ChatPhoto_ComesFromTheApi_AndOnlyOpensForWhoIsInTheConversation()
    {
        using var factory = new ApiFactory();
        factory.Services.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(TerritoryId, new[]
        {
            FeatureFlag.ChatEnabled, FeatureFlag.ChatDmEnabled, FeatureFlag.ChatTerritoryPublicChannel,
            FeatureFlag.ChatMediaEnabled, FeatureFlag.ChatMediaImagesEnabled,
        });
        using var resident = await LoginAsync(factory, "resident-external");
        using var curator = await LoginAsync(factory, "curator-external");
        using var stranger = await LoginAsync(factory, "private-media-stranger");
        var open = await resident.PostAsJsonAsync("api/v1/chat/direct", new OpenDirectConversationRequest(TerritoryId, CuratorUserId));
        var conversation = await open.Content.ReadFromJsonAsync<ConversationResponse>();
        var messagesUrl = $"api/v1/chat/conversations/{conversation!.Id}/messages";
        var mediaId = await UploadAsync(resident);
        var link = PrivateMedia.LinkFor(mediaId);

        var sent = await resident.PostAsJsonAsync(messagesUrl, new SendMessageRequest("Olha a praça", mediaId));
        Assert.True(sent.IsSuccessStatusCode, await sent.Content.ReadAsStringAsync());
        var received = await curator.GetFromJsonAsync<ListMessagesResponse>(messagesUrl);

        Assert.Equal(link, (await sent.Content.ReadFromJsonAsync<MessageResponse>())!.MediaUrl);
        Assert.Equal(link, Assert.Single(received!.Messages).MediaUrl);
        Assert.Equal(HttpStatusCode.OK, (await curator.GetAsync(link)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(link)).StatusCode);
    }
}
