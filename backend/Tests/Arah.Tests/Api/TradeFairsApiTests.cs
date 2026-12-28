using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Api.Contracts.Events;
using Arah.Api.Contracts.Journeys.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Events;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Feira de trocas (FASE20) pela API: criar, dizer o que vai levar e achar as próximas.</summary>
public sealed class TradeFairsApiTests
{
    private static readonly Guid ActiveTerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static CreateEventJourneyRequest Fair(string? kind) => new(
        ActiveTerritoryId, "Feira de trocas da praça", null, DateTime.UtcNow.AddDays(3), DateTime.UtcNow.AddDays(3).AddHours(4),
        -23.3701, -45.0201, "Praça", null, null, kind);

    private static async Task<HttpClient> LoginAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        return client;
    }

    // AC-F20-8 e AC-F20-9
    [Fact]
    public async Task Fair_ShowsWhatEachPersonBrings_UntilTheAccountIsDeleted()
    {
        using var factory = new ApiFactory();
        using var organizer = await LoginAsync(factory, "fair-organizer");
        using var neighbor = await LoginAsync(factory, "fair-neighbor");

        var created = await organizer.PostAsJsonAsync("api/v2/journeys/events/create-event", Fair("TradeFair"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var fair = (await created.Content.ReadFromJsonAsync<CreateEventJourneyResponse>())!.Event;
        Assert.Equal("TRADEFAIR", fair.Kind);

        var joined = await neighbor.PostAsJsonAsync(
            "api/v2/journeys/events/participate", new EventParticipationRequest(fair.Id, "CONFIRMED", "Mudas de pitanga"));
        Assert.Equal("Mudas de pitanga", (await joined.Content.ReadFromJsonAsync<EventParticipationResponse>())!.UserParticipation.Bringing);

        var list = await neighbor.GetFromJsonAsync<TerritoryEventsJourneyResponse>(
            $"api/v2/journeys/events/territory-events?territoryId={ActiveTerritoryId}&pageSize=100");
        Assert.Equal("Mudas de pitanga", list!.Items.Single(i => i.Event.Id == fair.Id).UserParticipation!.Bringing);

        var upcoming = await neighbor.GetFromJsonAsync<List<EventResponse>>($"api/v1/events/trade-fairs?territoryId={ActiveTerritoryId}");
        Assert.Equal((fair.Id, "TRADEFAIR", 1), upcoming!.Select(e => (e.EventId, e.Kind, e.ConfirmedCount)).Single());

        using (var export = JsonDocument.Parse(await neighbor.GetStringAsync("api/v1/users/me/export")))
        {
            Assert.Equal("Mudas de pitanga", export.RootElement.GetProperty("eventParticipations")[0].GetProperty("bringing").GetString());
        }

        Assert.Equal(HttpStatusCode.OK, (await neighbor.DeleteAsync("api/v1/users/me")).StatusCode);
        var participants = await organizer.GetFromJsonAsync<List<EventParticipantResponse>>($"api/v1/events/{fair.Id}/participants");
        Assert.Null(Assert.Single(participants!).Bringing);
        var after = await organizer.GetFromJsonAsync<List<EventResponse>>($"api/v1/events/trade-fairs?territoryId={ActiveTerritoryId}");
        Assert.Equal(1, Assert.Single(after!).ConfirmedCount);

        // Um pedido que já estava em andamento grava o texto depois da exclusão: ninguém o vê.
        using (var scope = factory.Services.CreateScope())
        {
            var now = DateTime.UtcNow;
            await scope.ServiceProvider.GetRequiredService<IEventParticipationRepository>().UpsertAsync(
                new EventParticipation(fair.Id, participants![0].UserId, EventParticipationStatus.Confirmed, now, now, "Mudas de pitanga"),
                CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(CancellationToken.None);
        }

        var late = await organizer.GetFromJsonAsync<List<EventParticipantResponse>>($"api/v1/events/{fair.Id}/participants");
        Assert.Null(Assert.Single(late!).Bringing);
    }

    [Fact]
    public async Task UnknownKind_AndMissingTerritory_Return400_AndNoKindIsACommonEvent()
    {
        using var factory = new ApiFactory();
        using var client = await LoginAsync(factory, "fair-kinds");

        var number = await client.PostAsJsonAsync("api/v2/journeys/events/create-event", Fair("1"));
        var unknown = await client.PostAsJsonAsync("api/v2/journeys/events/create-event", Fair("Bazaar"));
        var unknownV1 = await client.PostAsJsonAsync("api/v1/events", new CreateEventRequest(
            ActiveTerritoryId, "Feira", null, DateTime.UtcNow.AddDays(3), null, -23.3701, -45.0201, null, Kind: "Bazaar"));
        var common = await client.PostAsJsonAsync("api/v2/journeys/events/create-event", Fair(null));
        var noTerritory = await client.GetAsync("api/v1/events/trade-fairs");
        using var anonymous = factory.CreateClient();
        var noLogin = await anonymous.GetAsync($"api/v1/events/trade-fairs?territoryId={ActiveTerritoryId}");

        Assert.Equal(HttpStatusCode.BadRequest, number.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownV1.StatusCode);
        Assert.Equal("GENERAL", (await common.Content.ReadFromJsonAsync<CreateEventJourneyResponse>())!.Event.Kind);
        Assert.Equal(HttpStatusCode.BadRequest, noTerritory.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, noLogin.StatusCode);
    }
}
