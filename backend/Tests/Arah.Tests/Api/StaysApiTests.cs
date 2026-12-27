using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Stays;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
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
        var combined = await client.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome, PrivateRoom", 4, 18_000, 2, null, null));
        var missing = await client.GetAsync($"api/v1/stays/{Guid.NewGuid()}");
        var requests = await client.GetFromJsonAsync<ListStayRequestsResponse>($"api/v1/stays/requests?territoryId={territoryId}&role=host");

        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badKind.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, combined.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Empty(requests!.Items);
    }

    // AC-F18-11
    [Fact]
    public async Task Host_BlocksAndFreesDates_AndGuestsOnlySeeThemTaken()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-guest", MembershipRole.Visitor);
        var created = await hostClient.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null));
        var url = $"api/v1/stays/{(await created.Content.ReadFromJsonAsync<StayListingResponse>())!.Id}";
        var from = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var period = new BlockStayDatesRequest(from, from.AddDays(4));

        var refused = await guestClient.PostAsJsonAsync($"{url}/blocks", period);
        var blocked = await hostClient.PostAsJsonAsync($"{url}/blocks", period);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, blocked.StatusCode);
        var block = Assert.Single((await blocked.Content.ReadFromJsonAsync<StayListingResponse>())!.Blocks!);
        var seen = (await guestClient.GetFromJsonAsync<StayListingResponse>(url))!;
        Assert.Equal(new StayBookedRangeResponse(period.From, period.To), Assert.Single(seen.Booked));
        Assert.Null(seen.Blocks);

        Assert.Equal(HttpStatusCode.Forbidden, (await guestClient.DeleteAsync($"{url}/blocks/{block.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await hostClient.DeleteAsync($"{url}/blocks/{block.Id}")).StatusCode);
        Assert.Empty((await guestClient.GetFromJsonAsync<StayListingResponse>(url))!.Booked);
    }

    // AC-F18-14 e AC-F18-15
    [Fact]
    public async Task Guests_NeverReceiveTheExactPoint_AndSearchByMapArea()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-map-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-map-guest", MembershipRole.Visitor);
        var created = await hostClient.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null));
        var url = $"api/v1/stays/{(await created.Content.ReadFromJsonAsync<StayListingResponse>())!.Id}";
        var list = $"api/v1/stays?territoryId={territoryId}";

        var marked = await hostClient.PutAsJsonAsync($"{url}/location", new StayLocationRequest(-23.762813, -45.636917));
        var refused = await guestClient.PutAsJsonAsync($"{url}/location", new StayLocationRequest(-23.7, -45.6));

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(new StayLocationResponse(-23.762813, -45.636917, 500, true),
            (await marked.Content.ReadFromJsonAsync<StayListingResponse>())!.Location);
        // Sem um dos dois números não vale zero: o pedido é recusado e o ponto fica como estava.
        Assert.Equal(HttpStatusCode.BadRequest, (await hostClient.PutAsJsonAsync($"{url}/location", new { latitude = -23.7 })).StatusCode);

        StayLocation stored;
        using (var scope = factory.Services.CreateScope())
        {
            var listingId = Guid.Parse(url.Split('/')[^1]);
            stored = (await scope.ServiceProvider.GetRequiredService<IStayRepository>().GetListingAsync(listingId, CancellationToken.None))!.Location!;
        }

        Assert.Equal((-23.762813, -45.636917), (stored.Latitude, stored.Longitude));
        var region = new StayLocationResponse(stored.RegionLatitude, stored.RegionLongitude, 500, false);
        Assert.Equal(region, (await guestClient.GetFromJsonAsync<StayListingResponse>(url))!.Location);
        foreach (var path in new[] { list, $"{list}&south=-23.9&west=-45.8&north=-23.6&east=-45.5" })
        {
            Assert.Equal(region, Assert.Single((await guestClient.GetFromJsonAsync<ListStayListingsResponse>(path))!.Items).Location);
        }

        Assert.Empty((await guestClient.GetFromJsonAsync<ListStayListingsResponse>($"{list}&south=-22.9&west=-46.8&north=-22.6&east=-46.5"))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await guestClient.GetAsync($"{list}&south=-22.9")).StatusCode);
        Assert.Single((await guestClient.GetFromJsonAsync<ListStayListingsResponse>($"{list}&checkIn=2027-06-01&checkOut=2027-06-04&guests=4"))!.Items);
        Assert.Empty((await guestClient.GetFromJsonAsync<ListStayListingsResponse>($"{list}&guests=5"))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await guestClient.GetAsync($"{list}&checkIn=2027-06-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await guestClient.GetAsync($"{list}&checkIn=2020-06-01&checkOut=2020-06-04")).StatusCode);
        Assert.Null((await (await hostClient.DeleteAsync($"{url}/location")).Content.ReadFromJsonAsync<StayListingResponse>())!.Location);
    }

    // AC-F18-19
    [Fact]
    public async Task Amenities_GoInAndOutByName_AndFilterTheList()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, client, territoryId, "stay-amenities-host", MembershipRole.Resident);
        var listing = new StayListingRequest(territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null);
        var list = $"api/v1/stays?territoryId={territoryId}";

        var created = (await (await client.PostAsJsonAsync("api/v1/stays", listing with { Amenities = new[] { "petsAllowed", "Wifi", "Wifi" } }))
            .Content.ReadFromJsonAsync<StayListingResponse>())!;
        var expected = new[] { "Wifi", "PetsAllowed" };
        Assert.Equal(expected, created.Amenities);
        // Um app antigo não manda o campo: a edição não apaga o que já estava marcado.
        var edited = await client.PutAsJsonAsync($"api/v1/stays/{created.Id}", listing with { Title = "Casa azul" });
        Assert.Equal(expected, (await edited.Content.ReadFromJsonAsync<StayListingResponse>())!.Amenities);

        Assert.Equal(expected, Assert.Single((await client.GetFromJsonAsync<ListStayListingsResponse>($"{list}&amenities=Wifi,PetsAllowed"))!.Items).Amenities);
        Assert.Empty((await client.GetFromJsonAsync<ListStayListingsResponse>($"{list}&amenities=Wifi,Kitchen"))!.Items);
        foreach (var unknown in new[] { "Piscina", "1", "None" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{list}&amenities={unknown}")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("api/v1/stays", listing with { Amenities = new[] { unknown } })).StatusCode);
        }
    }

    // AC-F18-21
    [Fact]
    public async Task Favorite_IsMarkedOnTheStay_ListedApart_AndRemoved()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-favorite-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-favorite-guest", MembershipRole.Visitor);
        var created = await hostClient.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null));
        var url = $"api/v1/stays/{(await created.Content.ReadFromJsonAsync<StayListingResponse>())!.Id}";
        var favorites = $"api/v1/stays?territoryId={territoryId}&scope=favorites";
        async Task<bool> MarkedForAsync(HttpClient client) => (await client.GetFromJsonAsync<StayListingResponse>(url))!.IsFavorite;

        Assert.False(await MarkedForAsync(guestClient));
        Assert.Equal(HttpStatusCode.NoContent, (await guestClient.PutAsync($"{url}/favorite", null)).StatusCode);
        Assert.True(await MarkedForAsync(guestClient));
        Assert.False(await MarkedForAsync(hostClient));
        Assert.True(Assert.Single((await guestClient.GetFromJsonAsync<ListStayListingsResponse>(favorites))!.Items).IsFavorite);
        Assert.Empty((await hostClient.GetFromJsonAsync<ListStayListingsResponse>(favorites))!.Items);

        Assert.Equal(HttpStatusCode.BadRequest, (await hostClient.PutAsync($"{url}/favorite", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guestClient.PutAsync($"api/v1/stays/{Guid.NewGuid()}/favorite", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await guestClient.DeleteAsync($"{url}/favorite")).StatusCode);
        Assert.Empty((await guestClient.GetFromJsonAsync<ListStayListingsResponse>(favorites))!.Items);
    }

    // AC-F18-27
    [Fact]
    public async Task InstantRules_AreShown_AndARequestOutsideThemWaits()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-rules-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-rules-guest", MembershipRole.Visitor);
        var listing = new StayListingRequest(territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null,
            InstantBook: true, InstantMaxNights: 3, InstantMinNoticeDays: 2, InstantVerifiedGuestsOnly: false);
        var created = (await (await hostClient.PostAsJsonAsync("api/v1/stays", listing)).Content.ReadFromJsonAsync<StayListingResponse>())!;
        var url = $"api/v1/stays/{created.Id}";
        async Task<string> AskAsync(int inDays, int nights)
        {
            var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(inDays);
            var asked = await guestClient.PostAsJsonAsync($"{url}/requests", new CreateStayRequestRequest(checkIn, checkIn.AddDays(nights), 1, null));
            return (await asked.Content.ReadFromJsonAsync<StayRequestResponse>())!.Status;
        }

        var seen = (await guestClient.GetFromJsonAsync<StayListingResponse>(url))!;
        Assert.Equal((3, 2, false), (seen.InstantMaxNights, seen.InstantMinNoticeDays, seen.InstantVerifiedGuestsOnly));
        Assert.Equal("Accepted", await AskAsync(inDays: 10, nights: 3));
        Assert.Equal("Pending", await AskAsync(inDays: 20, nights: 4));

        var changed = await hostClient.PutAsJsonAsync(url, listing with { InstantMaxNights = 0, InstantMinNoticeDays = null, InstantVerifiedGuestsOnly = true });
        var edited = (await changed.Content.ReadFromJsonAsync<StayListingResponse>())!;
        Assert.Null(edited.InstantMaxNights);
        Assert.Equal((2, true), (edited.InstantMinNoticeDays, edited.InstantVerifiedGuestsOnly));
        Assert.Equal(HttpStatusCode.BadRequest, (await hostClient.PutAsJsonAsync(url, listing with { InstantMaxNights = 61 })).StatusCode);
    }

    // AC-F18-25
    [Fact]
    public async Task LongStayPrices_AreShown_AndSetThePriceOfTheRequest()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-long-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-long-guest", MembershipRole.Visitor);
        var listing = new StayListingRequest(territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null,
            WeekNightlyPriceCents: 15_000, MonthNightlyPriceCents: 11_000);
        var created = (await (await hostClient.PostAsJsonAsync("api/v1/stays", listing)).Content.ReadFromJsonAsync<StayListingResponse>())!;
        var url = $"api/v1/stays/{created.Id}";

        var seen = (await guestClient.GetFromJsonAsync<StayListingResponse>(url))!;
        Assert.Equal((15_000L, 11_000L), (seen.WeekNightlyPriceCents, seen.MonthNightlyPriceCents));
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var asked = await guestClient.PostAsJsonAsync($"{url}/requests", new CreateStayRequestRequest(checkIn, checkIn.AddDays(7), 1, null));
        Assert.Equal(7 * 15_000, (await asked.Content.ReadFromJsonAsync<StayRequestResponse>())!.TotalCents);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await hostClient.PutAsJsonAsync(url, listing with { WeekNightlyPriceCents = 18_000 })).StatusCode);
        var edited = await hostClient.PutAsJsonAsync(url, listing with { WeekNightlyPriceCents = 0, MonthNightlyPriceCents = null });
        var kept = (await edited.Content.ReadFromJsonAsync<StayListingResponse>())!;
        Assert.Null(kept.WeekNightlyPriceCents);
        Assert.Equal(11_000, kept.MonthNightlyPriceCents);
    }

    // AC-F18-23
    [Fact]
    public async Task Review_AfterTheStay_ShowsTheRatingAndTheComment()
    {
        using var factory = new ApiFactory();
        using var hostClient = factory.CreateClient();
        using var guestClient = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await JoinAsync(factory, hostClient, territoryId, "stay-review-host", MembershipRole.Resident);
        await JoinAsync(factory, guestClient, territoryId, "stay-review-guest", MembershipRole.Visitor);
        var created = await hostClient.PostAsJsonAsync("api/v1/stays", new StayListingRequest(
            territoryId, "Casa caiçara", null, "WholeHome", 4, 18_000, 1, null, null, InstantBook: true));
        var url = $"api/v1/stays/{(await created.Content.ReadFromJsonAsync<StayListingResponse>())!.Id}";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var requested = await guestClient.PostAsJsonAsync($"{url}/requests", new CreateStayRequestRequest(today, today.AddDays(2), 1, null));
        var stay = $"api/v1/stays/requests/{(await requested.Content.ReadFromJsonAsync<StayRequestResponse>())!.Id}";
        var review = new StayReviewRequest(4, "Casa limpa e silenciosa");
        async Task<bool> CanReviewAsync(HttpClient client) => (await client.GetFromJsonAsync<StayRequestResponse>(stay))!.CanReview;

        Assert.False(await CanReviewAsync(guestClient));
        Assert.Equal(HttpStatusCode.Conflict, (await guestClient.PostAsJsonAsync($"{stay}/review", review)).StatusCode);
        Assert.Null((await guestClient.GetFromJsonAsync<StayListingResponse>(url))!.Rating);

        (await guestClient.PostAsync($"{stay}/check-in", null)).EnsureSuccessStatusCode();
        (await guestClient.PostAsync($"{stay}/check-out", null)).EnsureSuccessStatusCode();
        Assert.True(await CanReviewAsync(guestClient));
        Assert.False(await CanReviewAsync(hostClient));

        Assert.Equal(HttpStatusCode.BadRequest, (await guestClient.PostAsJsonAsync($"{stay}/review", new { comment = "Sem nota" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hostClient.PostAsJsonAsync($"{stay}/review", review)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guestClient.PostAsJsonAsync($"{stay}/review", review)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await guestClient.PostAsJsonAsync($"{stay}/review", review)).StatusCode);
        Assert.False(await CanReviewAsync(guestClient));

        var listed = Assert.Single((await hostClient.GetFromJsonAsync<ListStayReviewsResponse>($"{url}/reviews"))!.Items);
        Assert.Equal((4, "Casa limpa e silenciosa"), (listed.Rating, listed.Comment));
        Assert.Equal(new StayRatingResponse(4, 1), (await guestClient.GetFromJsonAsync<StayListingResponse>(url))!.Rating);
        Assert.Equal(new StayRatingResponse(4, 1),
            Assert.Single((await hostClient.GetFromJsonAsync<ListStayListingsResponse>($"api/v1/stays?territoryId={territoryId}"))!.Items).Rating);
    }

    private static async Task JoinAsync(ApiFactory factory, HttpClient client, Guid territoryId, string externalId, MembershipRole role)
    {
        var login = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", externalId);
        AuthTestHelper.SetupAuthenticatedClient(client, login.Token);
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
            new TerritoryMembership(Guid.NewGuid(), login.User.Id, territoryId, role,
                role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None, null, null, DateTime.UtcNow),
            CancellationToken.None);
    }
}
