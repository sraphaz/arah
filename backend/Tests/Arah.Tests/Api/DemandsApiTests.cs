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
}
