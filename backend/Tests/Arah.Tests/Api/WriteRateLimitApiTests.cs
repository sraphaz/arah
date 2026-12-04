using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Demands;
using Arah.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// As rotas novas que criam conteúdo usam o limite de escrita, contado por pessoa: passar do limite
/// dá 429 para quem passou, e outra pessoa continua escrevendo.
/// </summary>
public sealed class WriteRateLimitApiTests
{
    [Fact]
    public async Task CreatingDemands_PastTheWriteLimit_Returns429_ForThatPersonOnly()
    {
        using var baseFactory = new ApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Policies:write:PermitLimit", "3");
            builder.UseSetting("RateLimiting:Policies:write:QueueLimit", "0");
        });
        using var client = factory.CreateClient();
        var request = new CreateDemandRequest(Guid.NewGuid(), "Item", "Furadeira", null, null, null, null, null);

        var ana = await AuthTestHelper.LoginForTokenAsync(client, "google", $"limit-ana-{Guid.NewGuid()}");
        var bruno = await AuthTestHelper.LoginForTokenAsync(client, "google", $"limit-bruno-{Guid.NewGuid()}");

        AuthTestHelper.SetupAuthenticatedClient(client, ana);
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            statuses.Add((await client.PostAsJsonAsync("api/v1/demands", request)).StatusCode);
        }

        Assert.All(statuses.Take(3), s => Assert.NotEqual(HttpStatusCode.TooManyRequests, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[3]);

        // O balde é de cada pessoa: outra conta não foi afetada.
        AuthTestHelper.SetupAuthenticatedClient(client, bruno);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("api/v1/demands", request)).StatusCode);
    }
}
