using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.GroupBuys;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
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

    [Fact]
    public async Task UnknownRecurrence_Returns400_WithTheOptions()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "group-buy-recurrence");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var create = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            Guid.NewGuid(), "Cesta de hortaliças", null, "cestas", 30, new[] { new GroupBuyTierDto(10, 4_000) }, DateTime.UtcNow.AddDays(5), "Daily"));
        var change = await client.PutAsJsonAsync($"api/v1/group-buys/{Guid.NewGuid()}/recurrence", new SetGroupBuyRecurrenceRequest(null));
        var missing = await client.PutAsJsonAsync($"api/v1/group-buys/{Guid.NewGuid()}/recurrence", new SetGroupBuyRecurrenceRequest("weekly"));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Contains("EveryFourWeeks", await create.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    // AC-F17-9 e AC-F17-10
    [Fact]
    public async Task ConfirmingARecurringBuy_LinksTheNextRound_WhereTheOrganizerCanStopIt()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsResidentAsync(factory, client, territoryId, "group-buy-organizer");
        var created = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            territoryId, "Cesta de hortaliças", null, "cestas", 30, new[] { new GroupBuyTierDto(10, 4_000) }, DateTime.UtcNow.AddDays(5), "Weekly"));
        var first = (await created.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;
        await client.PutAsJsonAsync($"api/v1/group-buys/{first.Id}/participation", new JoinGroupBuyRequest(2));

        var confirm = await client.PostAsync($"api/v1/group-buys/{first.Id}/confirm", null);
        var closed = (await confirm.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;
        var next = (await client.GetFromJsonAsync<GroupBuyDetailResponse>($"api/v1/group-buys/{closed.NextRoundId}"))!.GroupBuy;
        var stop = await client.PutAsJsonAsync($"api/v1/group-buys/{next.Id}/recurrence", new SetGroupBuyRecurrenceRequest("None"));
        var stopped = (await stop.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;

        Assert.Equal(("Weekly", (Guid?)null), (first.Recurrence, first.NextRoundId));
        Assert.Equal("Confirmed", closed.Status);
        Assert.Equal(("Open", "Weekly", 0), (next.Status, next.Recurrence, next.TotalQuantity));
        Assert.Equal((next.Id, "None"), (stopped.Id, stopped.Recurrence));
    }

    // AC-F17-13 e AC-F17-14
    [Fact]
    public async Task VotingOnTheNextItems_ShowsCountsAndMyChoices_AndTheNextRoundBringsThem()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsResidentAsync(factory, client, territoryId, "group-buy-voter");
        var created = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            territoryId, "Cesta de hortaliças", null, "cestas", 30, new[] { new GroupBuyTierDto(10, 4_000) }, DateTime.UtcNow.AddDays(5), "Weekly"));
        var path = $"api/v1/group-buys/{(await created.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy.Id}";
        await client.PutAsJsonAsync($"{path}/participation", new JoinGroupBuyRequest(2));

        var missing = await client.PutAsJsonAsync($"{path}/next-items", new GroupBuyItemsRequest(null));
        var asked = await client.PutAsJsonAsync($"{path}/next-items", new GroupBuyItemsRequest(new[] { "Pão", "Mel" }));
        var unknown = await client.PutAsJsonAsync($"{path}/next-items/vote", new GroupBuyItemsRequest(new[] { "Queijo" }));
        var vote = await client.PutAsJsonAsync($"{path}/next-items/vote", new GroupBuyItemsRequest(new[] { "Mel" }));
        var voted = (await vote.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;
        var confirm = await client.PostAsync($"{path}/confirm", null);
        var closed = (await confirm.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;
        var next = (await client.GetFromJsonAsync<GroupBuyDetailResponse>($"api/v1/group-buys/{closed.NextRoundId}"))!.GroupBuy;

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asked.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(new[] { new GroupBuyNextItemResponse("Pão", 0, false), new GroupBuyNextItemResponse("Mel", 1, true) }, voted.NextItems!.Options);
        Assert.Equal(1, voted.NextItems.VoterCount);
        Assert.Equal(new[] { "Mel" }, next.Items);
    }

    // AC-F17-17
    [Fact]
    public async Task Pickup_IsSetByTheOrganizer_AndComesInTheDetail()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsResidentAsync(factory, client, territoryId, "group-buy-pickup");
        var created = await client.PostAsJsonAsync("api/v1/group-buys", new CreateGroupBuyRequest(
            territoryId, "Cesta de hortaliças", null, "cestas", 30, new[] { new GroupBuyTierDto(10, 4_000) }, DateTime.UtcNow.AddDays(5),
            Pickup: "Praça, sábado às 9h"));
        var first = (await created.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy;

        var change = await client.PutAsJsonAsync($"api/v1/group-buys/{first.Id}/pickup", new SetGroupBuyPickupRequest("Escola"));
        var tooLong = await client.PutAsJsonAsync($"api/v1/group-buys/{first.Id}/pickup", new SetGroupBuyPickupRequest(new string('a', 161)));
        var missing = await client.PutAsJsonAsync($"api/v1/group-buys/{Guid.NewGuid()}/pickup", new SetGroupBuyPickupRequest("Escola"));

        Assert.Equal("Praça, sábado às 9h", first.Pickup);
        Assert.Equal("Escola", (await change.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy.Pickup);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task UnknownProduct_Returns400_AndWithoutOneTheProductIsNull()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsResidentAsync(factory, client, territoryId, "group-buy-product");
        var request = new CreateGroupBuyRequest(
            territoryId, "Cesta de hortaliças", null, "cestas", 30, new[] { new GroupBuyTierDto(10, 4_000) }, DateTime.UtcNow.AddDays(5));

        var unknown = await client.PostAsJsonAsync("api/v1/group-buys", request with { StoreItemId = Guid.NewGuid() });
        var without = await client.PostAsJsonAsync("api/v1/group-buys", request);

        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Null((await without.Content.ReadFromJsonAsync<GroupBuyDetailResponse>())!.GroupBuy.Product);
    }

    private static async Task JoinAsResidentAsync(ApiFactory factory, HttpClient client, Guid territoryId, string externalId)
    {
        var login = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", externalId);
        AuthTestHelper.SetupAuthenticatedClient(client, login.Token);
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
            new TerritoryMembership(Guid.NewGuid(), login.User.Id, territoryId, MembershipRole.Resident,
                ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow),
            CancellationToken.None);
    }
}
