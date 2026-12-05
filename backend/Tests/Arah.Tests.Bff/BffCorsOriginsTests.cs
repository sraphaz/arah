using Arah.Bff;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Arah.Tests.Bff;

/// <summary>
/// FASE54 (piloto gratuito): a versão web do app publicada (HTTPS, origem configurada) consegue chamar o BFF;
/// origens desconhecidas continuam bloqueadas.
/// </summary>
public sealed class BffCorsOriginsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] Configured = { "https://arah-app.web.app" };
    private readonly WebApplicationFactory<Program> _factory;

    public BffCorsOriginsTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://127.0.0.1:8080", true)]
    [InlineData("https://arah-app.web.app", true)]
    [InlineData("https://ARAH-APP.web.app", true)]
    [InlineData("http://arah-app.web.app", false)]
    [InlineData("https://arah-app.web.app.evil.example", false)]
    [InlineData("https://evil.example", false)]
    [InlineData("null", false)]
    [InlineData("", false)]
    public void IsAllowed_MatchesLocalhostAndConfiguredOrigins(string origin, bool allowed) =>
        Assert.Equal(allowed, BffCorsOrigins.IsAllowed(origin, Configured));

    [Fact]
    public void ConfiguredHttpOrigin_IsIgnored() =>
        Assert.False(BffCorsOrigins.IsAllowed("http://site.example", new[] { "http://site.example" }));

    [Theory]
    [InlineData("https://arah-app.web.app", true)]
    [InlineData("https://evil.example", false)]
    public async Task Preflight_OutsideDevelopment_UsesConfiguredOrigins(string origin, bool allowed)
    {
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("Bff:AllowedOrigins:0", "https://arah-app.web.app");
        }).CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/bff/journeys");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        using var response = await client.SendAsync(request);

        var header = response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values)
            ? values.FirstOrDefault()
            : null;
        Assert.Equal(allowed ? origin : null, header);
    }
}
