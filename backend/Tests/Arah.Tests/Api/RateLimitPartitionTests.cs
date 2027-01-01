using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Auth;
using Arah.Api.Controllers;
using System.Security.Claims;
using Arah.Api.Extensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Os limites (auth, read, write, feed) são por pessoa ou por IP do cliente, não um balde único
/// para o app inteiro; atrás do BFF o IP vem do fim do X-Forwarded-For quando a API confia nele.
/// </summary>
public sealed class RateLimitPartitionTests
{
    private static IConfiguration Config(bool trustForwardedFor, string? trustedProxies = "10.0.0.5") =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:TrustForwardedFor"] = trustForwardedFor ? "true" : "false",
                ["RateLimiting:TrustedProxies"] = trustedProxies
            })
            .Build();

    private static HttpContext Context(string? sub = null, string? forwardedFor = null, string remoteIp = "10.0.0.5")
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        if (sub is not null)
            context.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", sub) }, "Bearer"));
        if (forwardedFor is not null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        return context;
    }

    [Fact]
    public void LoggedInPeople_EachHaveTheirOwnBucket()
    {
        var config = Config(false);
        var ana = RateLimitingExtensions.PartitionKey(Context(sub: "ana"), config);
        var bruno = RateLimitingExtensions.PartitionKey(Context(sub: "bruno"), config);
        Assert.Equal("user:ana", ana);
        Assert.NotEqual(ana, bruno);
    }

    [Fact] // #720
    public void OpeningPhotos_HasItsOwnBucket_AndDoesNotSpendTheOneOfTheOtherScreens()
    {
        static HttpContext Asking(string method, string path)
        {
            var context = Context(sub: "ana");
            context.Request.Method = method;
            context.Request.Path = path;
            return context;
        }

        var config = Config(false);
        var media = $"/api/v1/media/{Guid.NewGuid()}";

        Assert.Equal(("media:user:ana", 300), RateLimitingExtensions.GlobalBucket(Asking("GET", media), config));
        Assert.Equal(("user:ana", 60), RateLimitingExtensions.GlobalBucket(Asking("GET", "/api/v1/feed"), config));
        Assert.Equal(("user:ana", 60), RateLimitingExtensions.GlobalBucket(Asking("GET", $"{media}/info"), config));
        Assert.Equal(("user:ana", 60), RateLimitingExtensions.GlobalBucket(Asking("DELETE", media), config));
        Assert.Equal(("user:ana", 60), RateLimitingExtensions.GlobalBucket(Asking("POST", "/api/v1/media/upload"), config));
    }

    [Fact]
    public void Anonymous_BehindTheBff_UsesTheLastForwardedIp_OnlyFromATrustedProxy()
    {
        var viaBff = Context(forwardedFor: "1.2.3.4, 203.0.113.7", remoteIp: "10.0.0.5");
        Assert.Equal("ip:203.0.113.7", RateLimitingExtensions.PartitionKey(viaBff, Config(true)));
        Assert.Equal("ip:10.0.0.5", RateLimitingExtensions.PartitionKey(viaBff, Config(false)));
        Assert.Equal("ip:10.0.0.5", RateLimitingExtensions.PartitionKey(viaBff, Config(true, trustedProxies: null)));

        // Chamando a API direto, o cabeçalho forjado não muda o balde.
        var direct = Context(forwardedFor: "198.51.100.9", remoteIp: "192.0.2.44");
        Assert.Equal("ip:192.0.2.44", RateLimitingExtensions.PartitionKey(direct, Config(true)));
    }

    private static IConfiguration BffConfig(string? key, bool trustAny = false) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:BffClientIpKey"] = key,
                ["RateLimiting:TrustForwardedFor"] = trustAny ? "true" : "false",
                ["RateLimiting:TrustAnyProxy"] = trustAny ? "true" : "false"
            })
            .Build();

    [Fact]
    public void Anonymous_ViaTheBff_UsesTheClientIpTheBffVouchesFor()
    {
        var context = Context(remoteIp: "169.254.1.1");
        context.Request.Headers[RateLimitingExtensions.BffClientIpHeader] = "203.0.113.20";
        context.Request.Headers[RateLimitingExtensions.BffClientIpKeyHeader] = "segredo-do-bff";

        Assert.Equal("ip:203.0.113.20", RateLimitingExtensions.PartitionKey(context, BffConfig("segredo-do-bff")));

        // Chave errada ou API sem chave configurada: o cabeçalho é ignorado.
        Assert.Equal("ip:169.254.1.1", RateLimitingExtensions.PartitionKey(context, BffConfig("outra-chave")));
        Assert.Equal("ip:169.254.1.1", RateLimitingExtensions.PartitionKey(context, BffConfig(null)));
    }

    [Fact]
    public void BehindCloudRun_TrustAnyProxy_UsesTheIpTheFrontEndAppended()
    {
        var context = Context(forwardedFor: "198.51.100.9, 203.0.113.30", remoteIp: "169.254.1.1");
        Assert.Equal("ip:203.0.113.30", RateLimitingExtensions.PartitionKey(context, BffConfig(null, trustAny: true)));
        Assert.Equal("ip:169.254.1.1", RateLimitingExtensions.PartitionKey(context, BffConfig(null)));
    }

    [Fact]
    public async Task WrongPasswords_LockThatEmail_ForAWhile()
    {
        // Limite por IP de autenticação alto aqui: o que se testa é o limite por conta.
        using var baseFactory = new ApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:Policies:auth:PermitLimit", "100"));
        using var client = factory.CreateClient();
        var signup = await client.PostAsJsonAsync("api/v1/auth/signup", new SignUpRequest("trava-login@example.com", "Trava", "senha-certa-1"));
        Assert.Equal(HttpStatusCode.OK, signup.StatusCode);

        for (var i = 0; i < AuthController.MaxLoginFailures; i++)
        {
            var wrong = await client.PostAsJsonAsync("api/v1/auth/login", new LoginRequest("trava-login@example.com", "senha-errada"));
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        }

        // Travado: nem a senha certa entra até a janela passar (sem dizer se a senha estava certa).
        var locked = await client.PostAsJsonAsync("api/v1/auth/login", new LoginRequest("trava-login@example.com", "senha-certa-1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);

        // Outro e-mail não é afetado.
        var other = await client.PostAsJsonAsync("api/v1/auth/signup", new SignUpRequest("livre-login@example.com", "Livre", "senha-certa-2"));
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
        var ok = await client.PostAsJsonAsync("api/v1/auth/login", new LoginRequest("livre-login@example.com", "senha-certa-2"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    [Fact]
    public async Task LoginAttempts_AreCountedAtomically_AndTheWindowRestarts()
    {
        var store = new Arah.Application.Services.LoginAttemptMemory();
        var now = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        // Pedidos simultâneos recebem números diferentes: no máximo 5 passam do limite de 5.
        var counts = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            Task.Run(() => store.RegisterAttemptAsync("k", now, AuthController.LoginFailuresWindow, CancellationToken.None))));
        Assert.Equal(Enumerable.Range(1, 20), counts.OrderBy(c => c));
        Assert.Equal(AuthController.MaxLoginFailures, counts.Count(c => c <= AuthController.MaxLoginFailures));

        // Depois da janela, recomeça; acerto zera.
        Assert.Equal(1, await store.RegisterAttemptAsync("k", now + AuthController.LoginFailuresWindow, AuthController.LoginFailuresWindow, CancellationToken.None));
        await store.ResetAsync("k", CancellationToken.None);
        Assert.Equal(1, await store.RegisterAttemptAsync("k", now, AuthController.LoginFailuresWindow, CancellationToken.None));
    }
}
