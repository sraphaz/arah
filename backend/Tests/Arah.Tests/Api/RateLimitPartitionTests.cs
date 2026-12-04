using System.Net;
using System.Security.Claims;
using Arah.Api.Extensions;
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
    private static IConfiguration Config(bool trustForwardedFor) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:TrustForwardedFor"] = trustForwardedFor ? "true" : "false"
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

    [Fact]
    public void Anonymous_BehindTheBff_UsesTheLastForwardedIp_OnlyWhenTrusted()
    {
        var spoofed = Context(forwardedFor: "1.2.3.4, 203.0.113.7");
        Assert.Equal("ip:203.0.113.7", RateLimitingExtensions.PartitionKey(spoofed, Config(true)));
        Assert.Equal("ip:10.0.0.5", RateLimitingExtensions.PartitionKey(spoofed, Config(false)));
    }
}
