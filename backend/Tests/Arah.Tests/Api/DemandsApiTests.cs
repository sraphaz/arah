using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Demands;
using Arah.Api.Contracts.Users;
using Arah.Domain.Membership;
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

    [Fact]
    public async Task List_FiltersByDirection_OffersApartFromNeeds()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "demands-direction");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));

        var need = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Service", "Conserto de bicicleta", null, null, null, null, "Public", "Need"));
        var offer = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Service", "Ofereço aulas de violão", null, null, null, null, "Public", "Offer"));
        Assert.Equal(HttpStatusCode.Created, need.StatusCode);
        Assert.Equal(HttpStatusCode.Created, offer.StatusCode);

        var offers = await client.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}&scope=open&direction=Offer");
        var needs = await client.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}&scope=open&direction=need");
        var all = await client.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}&scope=open");
        var invalid = await client.GetAsync($"api/v1/demands?territoryId={territoryId}&direction=2");

        Assert.Equal(new[] { "Ofereço aulas de violão" }, offers!.Items.Select(d => d.Title));
        Assert.All(offers.Items, d => Assert.Equal("Offer", d.Direction));
        Assert.Equal(new[] { "Conserto de bicicleta" }, needs!.Items.Select(d => d.Title));
        Assert.Equal(2, all!.Items.Count);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task List_FiltersByCategoryDeadlineAndBudget_AndRejectsInvalidFilters()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "demands-search");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));

        var soon = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Service", "Conserto de bicicleta", null, "Consertos", 5_000, DateTime.UtcNow.AddDays(3), "Public"));
        var open = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Item", "Mudas nativas", null, "Horta", null, null, "Public"));
        Assert.Equal(HttpStatusCode.Created, soon.StatusCode);
        Assert.Equal(HttpStatusCode.Created, open.StatusCode);

        var baseUrl = $"api/v1/demands?territoryId={territoryId}";
        var byCategory = await client.GetFromJsonAsync<ListDemandsResponse>($"{baseUrl}&category=horta");
        var combined = await client.GetFromJsonAsync<ListDemandsResponse>($"{baseUrl}&category=consertos&neededWithinDays=7&minBudgetCents=1000&maxBudgetCents=5000");
        var tooCheap = await client.GetFromJsonAsync<ListDemandsResponse>($"{baseUrl}&maxBudgetCents=4999");

        Assert.Equal("Mudas nativas", Assert.Single(byCategory!.Items).Title);
        Assert.Equal("Conserto de bicicleta", Assert.Single(combined!.Items).Title);
        Assert.Empty(tooCheap!.Items);
        foreach (var invalid in new[] { "neededWithinDays=0", "minBudgetCents=-1", "minBudgetCents=200&maxBudgetCents=100" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{baseUrl}&{invalid}")).StatusCode);
        }
    }

    [Fact]
    public async Task Offers_CarryTheirMode_AndOnlySalesHaveAPrice()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "demands-offer-mode");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));

        var commonsWithPrice = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Item", "Trilha da cachoeira", null, null, 1000, null, "Public", "Offer", null, "Commons"));
        var modeOnNeed = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Item", "Escada", null, null, null, null, "Public", "Need", null, "Lend"));
        var badMode = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Item", "Escada", null, null, null, null, "Public", "Offer", null, "Rent"));
        var lend = await client.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Item", "Empresto escada de 6 degraus", null, null, null, null, "Public", "Offer", null,
                "Lend", "Devolver em até 3 dias"));

        Assert.Equal(HttpStatusCode.BadRequest, commonsWithPrice.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, modeOnNeed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badMode.StatusCode);
        Assert.Equal(HttpStatusCode.Created, lend.StatusCode);
        var detail = await lend.Content.ReadFromJsonAsync<DemandDetailResponse>();
        Assert.Equal("Lend", detail!.Demand.OfferMode);
        Assert.Equal("Devolver em até 3 dias", detail.Demand.Conditions);

        var list = await client.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}&scope=open&direction=Offer");
        Assert.Equal("Lend", Assert.Single(list!.Items).OfferMode);
    }

    [Fact] // AC-F65-6
    public async Task WeeklySlots_OutsideTheRules_AreRefused_AndOnlyServiceOffersHaveThem()
    {
        using var factory = new ApiFactory();
        var territoryId = Guid.NewGuid();
        using var owner = await ResidentAsync(factory, "demands-slots-rules", territoryId);
        Task<HttpResponseMessage> PublishAsync(string kind, string direction, params WeeklySlotDto[] slots) => owner.PostAsJsonAsync(
            "api/v1/demands", new CreateDemandRequest(territoryId, kind, "Aula de violão", null, null, null, null, "Public", direction,
                WeeklySlots: slots));
        static WeeklySlotDto Monday(string from, string to) => new("Monday", from, to);
        var fifteen = Enumerable.Range(0, 15).Select(h => Monday($"{h:00}:00", $"{h:00}:30")).ToArray();

        var refused = new[]
        {
            await PublishAsync("Item", "Offer", Monday("09:00", "12:00")),
            await PublishAsync("Service", "Need", Monday("09:00", "12:00")),
            await PublishAsync("Service", "Offer", Monday("9h", "12:00")),
            await PublishAsync("Service", "Offer", Monday("12:00", "09:00")),
            await PublishAsync("Service", "Offer", Monday("09:00", "12:00"), Monday("11:00", "13:00")),
            await PublishAsync("Service", "Offer", fifteen)
        };
        var need = (await (await PublishAsync("Service", "Need")).Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand;
        var clearingANeed = await owner.PutAsJsonAsync($"api/v1/demands/{need.Id}/weekly-slots", new SetWeeklySlotsRequest([]));

        Assert.All(refused, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Equal(HttpStatusCode.BadRequest, clearingANeed.StatusCode);
        Assert.Null((await owner.GetFromJsonAsync<DemandDetailResponse>($"api/v1/demands/{need.Id}"))!.Demand.OfferMode);
    }

    [Fact] // AC-F65-6
    public async Task ServiceOffer_CarriesItsWeeklySlots_AndOnlyWhoPublishedChangesThem()
    {
        using var factory = new ApiFactory();
        var territoryId = Guid.NewGuid();
        using var owner = await ResidentAsync(factory, "demands-slots-owner", territoryId);
        using var neighbor = await ResidentAsync(factory, "demands-slots-neighbor", territoryId);
        var (tuesday, monday) = (new WeeklySlotDto("Tuesday", "14:00", "18:00"), new WeeklySlotDto("Monday", "09:00", "12:00"));

        var created = await owner.PostAsJsonAsync("api/v1/demands", new CreateDemandRequest(
            territoryId, "Service", "Aula de violão", null, null, null, null, "Public", "Offer", WeeklySlots: [tuesday, monday]));
        var offer = (await created.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand;
        Assert.Equal(new[] { monday, tuesday }, offer.WeeklySlots);
        var list = await neighbor.GetFromJsonAsync<ListDemandsResponse>($"api/v1/demands?territoryId={territoryId}&direction=Offer");
        Assert.Equal(new[] { monday, tuesday }, Assert.Single(list!.Items).WeeklySlots);

        var url = $"api/v1/demands/{offer.Id}/weekly-slots";
        var byNeighbor = await neighbor.PutAsJsonAsync(url, new SetWeeklySlotsRequest([monday]));
        var missing = await owner.PutAsJsonAsync(url, new SetWeeklySlotsRequest(null));
        var changed = await owner.PutAsJsonAsync(url, new SetWeeklySlotsRequest([tuesday]));
        var cleared = await owner.PutAsJsonAsync(url, new SetWeeklySlotsRequest([]));
        await owner.PostAsync($"api/v1/demands/{offer.Id}/cancel", null);
        var afterCancel = await owner.PutAsJsonAsync(url, new SetWeeklySlotsRequest([monday]));

        Assert.Equal(HttpStatusCode.Forbidden, byNeighbor.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(tuesday, Assert.Single((await changed.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand.WeeklySlots!));
        Assert.Empty((await cleared.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand.WeeklySlots!);
        Assert.Equal(HttpStatusCode.Conflict, afterCancel.StatusCode);
    }

    [Fact] // AC-F20-5
    public async Task Matches_ShowTheNeighborTrade_OnlyToWhoPublished()
    {
        using var factory = new ApiFactory();
        var territoryId = Guid.NewGuid();
        using var me = await ResidentAsync(factory, "trades-me", territoryId);
        using var neighbor = await ResidentAsync(factory, "trades-neighbor", territoryId);
        async Task<Guid> PublishAsync(HttpClient client, string gives, string wants)
        {
            var created = await client.PostAsJsonAsync("api/v1/demands", new CreateDemandRequest(
                territoryId, "Item", gives, null, null, null, null, "Public", "Trade", wants));
            return (await created.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand.Id;
        }

        var url = $"api/v1/demands/{await PublishAsync(me, "Hortaliças da horta", "Mel")}/matches";
        var theirs = await PublishAsync(neighbor, "Mel de jataí", "Hortaliças");

        var match = Assert.Single((await me.GetFromJsonAsync<ListTradeMatchesResponse>(url))!.Items);

        Assert.Equal((theirs, "Both", "Hortaliças"), (match.Trade.Id, match.Fit, match.Trade.Wants));
        Assert.Equal(HttpStatusCode.Forbidden, (await neighbor.GetAsync(url)).StatusCode);
    }

    [Fact] // AC-F19-12
    public async Task Counter_ProposedByWhoAsked_AndAcceptedByWhoOffered()
    {
        using var factory = new ApiFactory();
        var territoryId = Guid.NewGuid();
        using var creator = await ResidentAsync(factory, "demands-counter-creator", territoryId);
        using var offerer = await ResidentAsync(factory, "demands-counter-offerer", territoryId);
        var created = await creator.PostAsJsonAsync("api/v1/demands",
            new CreateDemandRequest(territoryId, "Service", "Conserto de bicicleta", null, null, null, null, "Public"));
        var demandUrl = $"api/v1/demands/{(await created.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Demand.Id}";
        var offered = await offerer.PostAsJsonAsync($"{demandUrl}/offers", new CreateDemandOfferRequest("Conserto hoje", 4_000, "hoje"));
        var offerId = Assert.Single((await offered.Content.ReadFromJsonAsync<DemandDetailResponse>())!.Offers).Id;
        var counterUrl = $"{demandUrl}/offers/{offerId}/counter";

        var empty = await creator.PostAsJsonAsync(counterUrl, new CreateCounterProposalRequest(null, null));
        var fromOfferer = await offerer.PostAsJsonAsync(counterUrl, new CreateCounterProposalRequest(3_000, null));
        var proposed = await creator.PostAsJsonAsync(counterUrl, new CreateCounterProposalRequest(3_000, "sábado"));
        var again = await creator.PostAsJsonAsync(counterUrl, new CreateCounterProposalRequest(2_000, null));

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, fromOfferer.StatusCode);
        Assert.Equal(HttpStatusCode.OK, proposed.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var waiting = Assert.Single((await offerer.GetFromJsonAsync<DemandDetailResponse>(demandUrl))!.Offers);
        Assert.Equal((3_000L, "sábado"), (waiting.Counter!.PriceCents!.Value, waiting.Counter.Availability));

        var accepted = await offerer.PostAsync($"{counterUrl}/{waiting.Counter.Id}/accept", null);
        var declineLate = await offerer.PostAsync($"{counterUrl}/{waiting.Counter.Id}/decline", null);

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, declineLate.StatusCode);
        var detail = await accepted.Content.ReadFromJsonAsync<DemandDetailResponse>();
        Assert.Equal("Accepted", detail!.Demand.Status);
        var final = Assert.Single(detail.Offers);
        Assert.Equal((3_000L, "sábado", "Accepted"), (final.PriceCents!.Value, final.Availability, final.Status));
        Assert.Null(final.Counter);
    }

    private static async Task<HttpClient> ResidentAsync(ApiFactory factory, string externalId, Guid territoryId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));
        return client;
    }
}
