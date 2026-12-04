using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Chat;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Rotas HTTP da conversa direta: POST e GET api/v1/chat/direct pelo controller.
/// </summary>
public sealed class ChatDirectApiTests
{
    private static readonly Guid TerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ResidentUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid CuratorUserId = Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static ApiFactory CreateFactoryWithDm()
    {
        var factory = new ApiFactory();
        var flags = factory.Services.GetRequiredService<IFeatureFlagService>();
        flags.SetEnabledFlags(TerritoryId, new[]
        {
            FeatureFlag.ChatEnabled,
            FeatureFlag.ChatDmEnabled,
            FeatureFlag.ChatTerritoryPublicChannel,
        });
        return factory;
    }

    [Fact]
    public async Task OpenDirect_WithoutToken_Returns401()
    {
        using var factory = CreateFactoryWithDm();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "api/v1/chat/direct",
            new OpenDirectConversationRequest(TerritoryId, CuratorUserId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OpenDirect_WithSelf_Returns400()
    {
        using var factory = CreateFactoryWithDm();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "resident-external");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var response = await client.PostAsJsonAsync(
            "api/v1/chat/direct",
            new OpenDirectConversationRequest(TerritoryId, ResidentUserId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OpenDirect_ThenInbox_ShowsTheConversationForBoth()
    {
        using var factory = CreateFactoryWithDm();
        using var client = factory.CreateClient();
        var residentToken = await AuthTestHelper.LoginForTokenAsync(client, "google", "resident-external");
        AuthTestHelper.SetupAuthenticatedClient(client, residentToken);

        var open = await client.PostAsJsonAsync(
            "api/v1/chat/direct",
            new OpenDirectConversationRequest(TerritoryId, CuratorUserId));
        Assert.Equal(HttpStatusCode.OK, open.StatusCode);
        var conversation = await open.Content.ReadFromJsonAsync<ConversationResponse>();
        Assert.NotNull(conversation);
        Assert.Equal("DIRECT", conversation!.Kind);
        Assert.Equal(TerritoryId, conversation.TerritoryId);

        var reopen = await client.PostAsJsonAsync(
            "api/v1/chat/direct",
            new OpenDirectConversationRequest(TerritoryId, CuratorUserId));
        var reopened = await reopen.Content.ReadFromJsonAsync<ConversationResponse>();
        Assert.Equal(conversation.Id, reopened!.Id);

        var curatorToken = await AuthTestHelper.LoginForTokenAsync(client, "google", "curator-external");
        AuthTestHelper.SetAuthHeader(client, curatorToken);

        var inbox = await client.GetFromJsonAsync<ListDirectConversationsResponse>(
            $"api/v1/chat/direct?territoryId={TerritoryId}");
        Assert.NotNull(inbox);
        var item = Assert.Single(inbox!.Items);
        Assert.Equal(conversation.Id, item.ConversationId);
        Assert.Equal(ResidentUserId, item.OtherUserId);
        Assert.False(item.HasUnread);
    }

    [Fact]
    public async Task Inbox_WithoutToken_Returns401()
    {
        using var factory = CreateFactoryWithDm();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/chat/direct?territoryId={TerritoryId}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
