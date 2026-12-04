using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Territories;
using Arah.Application.Interfaces;
using Arah.Domain.Territories;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Fundação pela API: sem token 401, fase aberta, fundar com a localização e a segunda pessoa recebe 409.</summary>
public sealed class TerritoryFoundingApiTests
{
    [Fact]
    public async Task Founding_ThroughTheApi()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territory = new Territory(Guid.NewGuid(), null, "Cunha", "Município", TerritoryStatus.Active, "Cunha", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, new[]
            {
                new TerritoryBoundaryPoint(-23.0, -45.0),
                new TerritoryBoundaryPoint(-23.0, -44.8),
                new TerritoryBoundaryPoint(-23.2, -44.8),
                new TerritoryBoundaryPoint(-23.2, -45.0)
            });
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ITerritoryRepository>().AddAsync(territory, CancellationToken.None);
        }

        var url = $"api/v1/territories/{territory.Id}/founding";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);

        var ana = await AuthTestHelper.LoginForTokenAsync(client, "google", $"founder-{Guid.NewGuid()}");
        var bruno = await AuthTestHelper.LoginForTokenAsync(client, "google", $"second-{Guid.NewGuid()}");

        AuthTestHelper.SetupAuthenticatedClient(client, ana);
        var open = await client.GetFromJsonAsync<TerritoryFoundingResponse>(url);
        Assert.Equal("Open", open!.Phase);
        Assert.True(open.CanFound);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(url, new FoundTerritoryRequest(-23.5, -44.9))).StatusCode);
        // Campo ausente não vira 0: 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(url, new { longitude = -44.81 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(url, new FoundTerritoryRequest(91, -44.81))).StatusCode);

        var founded = await client.PostAsJsonAsync(url, new FoundTerritoryRequest(-23.01, -44.81));
        Assert.Equal(HttpStatusCode.Created, founded.StatusCode);
        var status = await founded.Content.ReadFromJsonAsync<TerritoryFoundingResponse>();
        Assert.Equal("Founding", status!.Phase);
        Assert.True(status.IsFounder);

        AuthTestHelper.SetupAuthenticatedClient(client, bruno);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(url, new FoundTerritoryRequest(-23.01, -44.81))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/v1/territories/{Guid.NewGuid()}/founding")).StatusCode);
    }
}
