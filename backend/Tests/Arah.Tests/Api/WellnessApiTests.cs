using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Wellness;
using Arah.Api.Controllers;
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

    [Theory]
    [InlineData("Payment not approved yet.", false)]
    [InlineData("This booking is not waiting for payment.", false)]
    [InlineData("The spots ran out before the payment arrived; the amount will be refunded.", false)]
    [InlineData("Payment provider unavailable. Try again.", true)]
    public void ProviderWebhook_RetriesWellnessOnlyWhenItCanStillApply(string error, bool retry) =>
        Assert.Equal(retry, PaymentProviderWebhookController.ShouldRetryWellness(error));

    private static WellnessOfferingRequest Offering(Guid territoryId, string format, string payment, string audience) =>
        new(territoryId, null, "Yoga ao nascer do sol", "Yoga", null, format, 60, 8, 0, payment, audience, 24, null);
}
