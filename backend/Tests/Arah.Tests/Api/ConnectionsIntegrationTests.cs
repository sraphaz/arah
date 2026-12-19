using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Application.Models;
using Arah.Api;
using Arah.Api.Contracts.Auth;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Testes de integração da API de conexões (círculo de amigos) e do fluxo de notificações (Outbox).
/// </summary>
public sealed class ConnectionsIntegrationTests
{
    [Fact]
    public async Task RequestConnection_ThenAccept_EnqueuesConnectionRequestAndAcceptedNotifications()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        AuthTestHelper.SetSessionId(client);

        var respA = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-integration-user-a");
        AuthTestHelper.SetupAuthenticatedClient(client, respA.Token);

        var respB = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-integration-user-b");
        var userAId = respA.User.Id;
        var userBId = respB.User.Id;

        AuthTestHelper.SetAuthHeader(client, respA.Token);
        var requestResponse = await client.PostAsJsonAsync(
            "api/v1/connections/request",
            new { TargetUserId = userBId });
        requestResponse.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, requestResponse.StatusCode);

        var dataStore = factory.GetDataStore();
        var requestNotifications = dataStore.OutboxMessages
            .Where(m => m.Type == "notification.dispatch")
            .ToList();
        Assert.NotEmpty(requestNotifications);

        var requestPayload = JsonSerializer.Deserialize<NotificationDispatchPayload>(
            requestNotifications[^1].PayloadJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(requestPayload);
        Assert.Equal("connection.request", requestPayload.Kind);
        Assert.Single(requestPayload.Recipients);
        Assert.Equal(userBId, requestPayload.Recipients.First());

        var createdResponse = await requestResponse.Content.ReadFromJsonAsync<ConnectionCreatedResponse>();
        var connectionId = createdResponse!.Id;

        AuthTestHelper.SetAuthHeader(client, respB.Token);
        var acceptResponse = await client.PostAsync(
            $"api/v1/connections/{connectionId}/accept",
            null);
        acceptResponse.EnsureSuccessStatusCode();

        var acceptedNotifications = dataStore.OutboxMessages
            .Where(m => m.Type == "notification.dispatch")
            .ToList();
        Assert.True(acceptedNotifications.Count >= 2, "Expected at least connection.request and connection.accepted");

        var acceptedPayload = JsonSerializer.Deserialize<NotificationDispatchPayload>(
            acceptedNotifications[^1].PayloadJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(acceptedPayload);
        Assert.Equal("connection.accepted", acceptedPayload.Kind);
        Assert.Single(acceptedPayload.Recipients);
        Assert.Equal(userAId, acceptedPayload.Recipients.First());
    }

    [Fact]
    public async Task Block_EndsConnectionAndPendingRequests_BothWays_AndListsBlockedWithName()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetSessionId(client);

        var a = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-block-a");
        var b = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-block-b");

        // A e B conectados.
        AuthTestHelper.SetAuthHeader(client, a.Token);
        var req = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        var id = (await req.Content.ReadFromJsonAsync<ConnectionCreatedResponse>())!.Id;
        AuthTestHelper.SetAuthHeader(client, b.Token);
        (await client.PostAsync($"api/v1/connections/{id}/accept", null)).EnsureSuccessStatusCode();

        // B bloqueia A: a conexão some para os dois.
        (await client.PostAsync($"api/v1/blocks/users/{a.User.Id}", null)).EnsureSuccessStatusCode();
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections"))!);
        AuthTestHelper.SetAuthHeader(client, a.Token);
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections"))!);

        // Nenhum dos dois consegue pedir de novo enquanto houver bloqueio.
        var again = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        AuthTestHelper.SetAuthHeader(client, b.Token);
        var reverse = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = a.User.Id });
        Assert.Equal(HttpStatusCode.BadRequest, reverse.StatusCode);

        // A lista de bloqueados vem do servidor, com o nome.
        var blocked = await client.GetFromJsonAsync<List<BlockedItem>>("api/v1/blocks/users");
        var only = Assert.Single(blocked!);
        Assert.Equal(a.User.Id, only.UserId);
        Assert.False(string.IsNullOrWhiteSpace(only.DisplayName));

        // Desbloqueou: pode pedir de novo (reabre o registro antigo).
        (await client.DeleteAsync($"api/v1/blocks/users/{a.User.Id}")).EnsureSuccessStatusCode();
        var afterUnblock = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = a.User.Id });
        Assert.Equal(HttpStatusCode.Created, afterUnblock.StatusCode);
    }

    [Fact]
    public async Task Block_AfterRequest_PreventsAccept()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetSessionId(client);

        var a = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-block-pending-a");
        var b = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-block-pending-b");

        AuthTestHelper.SetAuthHeader(client, a.Token);
        var req = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        var id = (await req.Content.ReadFromJsonAsync<ConnectionCreatedResponse>())!.Id;
        // Quem pediu bloqueia depois: o pedido cai e não pode mais ser aceito.
        (await client.PostAsync($"api/v1/blocks/users/{b.User.Id}", null)).EnsureSuccessStatusCode();

        AuthTestHelper.SetAuthHeader(client, b.Token);
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections/pending"))!);
        var accept = await client.PostAsync($"api/v1/connections/{id}/accept", null);
        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
    }

    [Fact]
    public async Task Rejected_IsHiddenFromList_AndCanBeRequestedAgain_AndListCarriesNames()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetSessionId(client);

        var a = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-reject-a");
        var b = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-reject-b");

        AuthTestHelper.SetAuthHeader(client, a.Token);
        var req = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        var id = (await req.Content.ReadFromJsonAsync<ConnectionCreatedResponse>())!.Id;

        var sent = await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections");
        var item = Assert.Single(sent!);
        Assert.Equal("Outgoing", item.Direction);
        Assert.Equal(b.User.Id, item.OtherUserId);
        Assert.False(string.IsNullOrWhiteSpace(item.OtherDisplayName));

        AuthTestHelper.SetAuthHeader(client, b.Token);
        (await client.PostAsync($"api/v1/connections/{id}/reject", null)).EnsureSuccessStatusCode();

        // Quem pediu não vê "recusado" na lista; e pode tentar de novo depois.
        AuthTestHelper.SetAuthHeader(client, a.Token);
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections"))!);
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections?status=Rejected"))!);
        var again = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    [Fact]
    public async Task OutgoingRequest_CanBeCancelledByRequester_ButNotByTarget()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetSessionId(client);

        var a = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-cancel-a");
        var b = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-cancel-b");

        AuthTestHelper.SetAuthHeader(client, a.Token);
        var req = await client.PostAsJsonAsync("api/v1/connections/request", new { TargetUserId = b.User.Id });
        var id = (await req.Content.ReadFromJsonAsync<ConnectionCreatedResponse>())!.Id;

        AuthTestHelper.SetAuthHeader(client, b.Token);
        var byTarget = await client.DeleteAsync($"api/v1/connections/{id}");
        Assert.Equal(HttpStatusCode.BadRequest, byTarget.StatusCode);

        AuthTestHelper.SetAuthHeader(client, a.Token);
        (await client.DeleteAsync($"api/v1/connections/{id}")).EnsureSuccessStatusCode();
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections"))!);
        AuthTestHelper.SetAuthHeader(client, b.Token);
        Assert.Empty((await client.GetFromJsonAsync<List<ConnectionItem>>("api/v1/connections/pending"))!);
    }

    [Fact]
    public async Task Search_WithoutSharedTerritory_DoesNotEnumerateThePlatform()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        AuthTestHelper.SetSessionId(client);

        var a = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-search-a");
        await AuthTestHelper.LoginAndGetResponseAsync(client, "google", "conn-search-b");

        AuthTestHelper.SetAuthHeader(client, a.Token);
        var all = await client.GetFromJsonAsync<List<SearchItem>>("api/v1/connections/users/search?limit=20");
        Assert.Empty(all!);
        var suggestions = await client.GetFromJsonAsync<List<SearchItem>>("api/v1/connections/suggestions");
        Assert.Empty(suggestions!);
        // Território de que a pessoa não faz parte: nada.
        var other = await client.GetFromJsonAsync<List<SearchItem>>(
            $"api/v1/connections/users/search?territoryId={Guid.NewGuid()}&excludeConnections=false");
        Assert.Empty(other!);
    }

    private sealed record ConnectionItem(
        Guid Id,
        Guid RequesterUserId,
        Guid TargetUserId,
        string Status,
        string Direction,
        Guid OtherUserId,
        string? OtherDisplayName);

    private sealed record BlockedItem(Guid UserId, string DisplayName, DateTime BlockedAtUtc);

    private sealed record SearchItem(Guid Id, string DisplayName);

    private sealed record ConnectionCreatedResponse(
        Guid Id,
        Guid RequesterUserId,
        Guid TargetUserId,
        string Status,
        Guid? TerritoryId,
        DateTime RequestedAtUtc);
}
