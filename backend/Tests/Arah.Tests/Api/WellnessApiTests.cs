using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Wellness;
using Arah.Api.Controllers;
using Arah.Api.Contracts.Users;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Bem-estar (FASE51) pela API: sessão, regras configuráveis, quem não é membro e validação dos tipos.</summary>
public sealed class WellnessApiTests
{
    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"api/v1/wellness/offerings?territoryId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NonMember_SeesNothing_CannotPublish_AndBadEnumsAre400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "wellness-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var territoryId = Guid.NewGuid();

        var settings = await client.GetFromJsonAsync<WellnessSettingsResponse>("api/v1/wellness/settings");
        var spaces = await client.GetFromJsonAsync<ListWellnessSpacesResponse>($"api/v1/wellness/spaces?territoryId={territoryId}");
        var offerings = await client.GetFromJsonAsync<ListWellnessOfferingsResponse>($"api/v1/wellness/offerings?territoryId={territoryId}");
        var create = await client.PostAsJsonAsync("api/v1/wellness/offerings", Offering(territoryId, "Group", "Free", "ResidentsOnly"));
        var badFormat = await client.PostAsJsonAsync("api/v1/wellness/offerings", Offering(territoryId, "1", "Free", "ResidentsOnly"));
        var badPayment = await client.PostAsJsonAsync("api/v1/wellness/offerings", Offering(territoryId, "Group", "Free, InApp", "ResidentsOnly"));
        var badAudience = await client.PostAsJsonAsync("api/v1/wellness/offerings", Offering(territoryId, "Group", "Free", "Everyone"));
        var space = await client.PostAsJsonAsync("api/v1/wellness/spaces",
            new WellnessSpaceRequest(territoryId, "Espaço Maré", null, null, null, false, null));
        var missing = await client.GetAsync($"api/v1/wellness/offerings/{Guid.NewGuid()}");
        var book = await client.PostAsync($"api/v1/wellness/sessions/{Guid.NewGuid()}/book", null);
        var bookings = await client.GetFromJsonAsync<ListWellnessBookingsResponse>($"api/v1/wellness/bookings?territoryId={territoryId}");
        var receivables = await client.GetFromJsonAsync<WellnessReceivablesResponse>($"api/v1/wellness/receivables?territoryId={territoryId}");

        Assert.NotEmpty(settings!.Categories);
        Assert.InRange(settings.PlatformFeePercent, 0, 50);
        Assert.Empty(spaces!.Items);
        Assert.Empty(offerings!.Items);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badFormat.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badPayment.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badAudience.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, space.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, book.StatusCode);
        Assert.Empty(bookings!.Items);
        Assert.Equal(0, receivables!.ScheduledCents);
    }

    [Fact] // AC-F51-12, AC-F51-13, AC-F51-14
    public async Task SpaceRequests_WeeklyTimes_AndReviews_OverHttp()
    {
        using var factory = new ApiFactory();
        using var owner = factory.CreateClient();
        using var provider = factory.CreateClient();
        using var anonymous = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        await ResidentAsync(factory, owner, territoryId, "wellness-space-owner");
        await ResidentAsync(factory, provider, territoryId, "wellness-provider");

        var spaceResponse = await owner.PostAsJsonAsync("api/v1/wellness/spaces",
            new WellnessSpaceRequest(territoryId, "Espaço Maré Yoga", null, null, null, true, null));
        Assert.Equal(HttpStatusCode.Created, spaceResponse.StatusCode);
        var space = (await spaceResponse.Content.ReadFromJsonAsync<WellnessSpaceResponse>())!;
        var offeringResponse = await provider.PostAsJsonAsync("api/v1/wellness/offerings",
            new WellnessOfferingRequest(territoryId, space.Id, "Yoga ao nascer do sol", "Yoga", null, "Group", 60, 8, 0, "Free", "ResidentsAndVisitors", 24, null));
        Assert.Equal(HttpStatusCode.Created, offeringResponse.StatusCode);
        var offering = (await offeringResponse.Content.ReadFromJsonAsync<WellnessOfferingResponse>())!;
        Assert.Equal("Pending", offering.SpaceApproval);

        // Pedidos ao espaço: só quem cuida dele vê e responde, uma vez.
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"api/v1/wellness/spaces/{space.Id}/requests")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await provider.GetAsync($"api/v1/wellness/spaces/{space.Id}/requests")).StatusCode);
        var requests = await owner.GetFromJsonAsync<ListWellnessOfferingsResponse>($"api/v1/wellness/spaces/{space.Id}/requests?pageNumber=1&pageSize=20");
        Assert.Equal(offering.Id, Assert.Single(requests!.Items).Id);
        var weekly = new WellnessSessionRequest(DateTime.UtcNow.AddDays(3), 3);
        Assert.Equal(HttpStatusCode.Conflict, (await provider.PostAsJsonAsync($"api/v1/wellness/offerings/{offering.Id}/sessions/batch", weekly)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await provider.PostAsJsonAsync($"api/v1/wellness/offerings/{offering.Id}/space-decision", new WellnessSpaceDecisionRequest(true))).StatusCode);
        var decided = await owner.PostAsJsonAsync($"api/v1/wellness/offerings/{offering.Id}/space-decision", new WellnessSpaceDecisionRequest(true));
        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        Assert.Equal("Approved", (await decided.Content.ReadFromJsonAsync<WellnessOfferingResponse>())!.SpaceApproval);
        Assert.Equal(HttpStatusCode.Conflict,
            (await owner.PostAsJsonAsync($"api/v1/wellness/offerings/{offering.Id}/space-decision", new WellnessSpaceDecisionRequest(false))).StatusCode);

        // Horário que se repete toda semana.
        var batchResponse = await provider.PostAsJsonAsync($"api/v1/wellness/offerings/{offering.Id}/sessions/batch", weekly);
        Assert.Equal(HttpStatusCode.OK, batchResponse.StatusCode);
        var batch = (await batchResponse.Content.ReadFromJsonAsync<WellnessSessionBatchResponse>())!;
        Assert.Equal(3, batch.Created.Count);
        Assert.Equal(0, batch.Skipped);

        // Avaliações: lista aberta a membros; avaliar só depois do atendimento, com nota de 1 a 5.
        var reviews = await owner.GetFromJsonAsync<ListWellnessReviewsResponse>($"api/v1/wellness/offerings/{offering.Id}/reviews");
        Assert.Empty(reviews!.Items);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"api/v1/wellness/offerings/{offering.Id}/reviews")).StatusCode);
        var booked = await owner.PostAsync($"api/v1/wellness/sessions/{batch.Created[0].Id}/book", null);
        Assert.True(booked.IsSuccessStatusCode, await booked.Content.ReadAsStringAsync());
        var booking = (await booked.Content.ReadFromJsonAsync<WellnessBookingResponse>())!;
        Assert.Equal(HttpStatusCode.Conflict,
            (await owner.PostAsJsonAsync($"api/v1/wellness/bookings/{booking.Id}/review", new WellnessReviewRequest(5, "Linda aula"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await provider.PostAsJsonAsync($"api/v1/wellness/bookings/{booking.Id}/review", new WellnessReviewRequest(5, null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.PostAsJsonAsync($"api/v1/wellness/bookings/{Guid.NewGuid()}/review", new WellnessReviewRequest(5, null))).StatusCode);
    }

    [Theory]
    [InlineData("Payment not approved yet.", false)]
    [InlineData("This booking is not waiting for payment.", false)]
    [InlineData("The spots ran out before the payment arrived; the amount will be refunded.", false)]
    [InlineData("Payment provider unavailable. Try again.", true)]
    public void ProviderWebhook_RetriesWellnessOnlyWhenItCanStillApply(string error, bool retry) =>
        Assert.Equal(retry, PaymentProviderWebhookController.ShouldRetryWellness(error));

    private static WellnessOfferingRequest Offering(Guid territoryId, string format, string payment, string audience) =>
        new(territoryId, null, "Yoga ao nascer do sol", "Yoga", null, format, 60, 8, 0, payment, audience, 24, null);

    private static async Task ResidentAsync(ApiFactory factory, HttpClient client, Guid territoryId, string login)
    {
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", login);
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));
    }
}
