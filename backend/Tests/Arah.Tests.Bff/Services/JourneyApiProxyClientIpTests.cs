using System.Net;
using Arah.Bff.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Bff.Services;

/// <summary>
/// Auditoria 08/12, M1: o BFF informa à API o IP de quem chamou (com a chave compartilhada), para a API
/// limitar por pessoa quem não está logado; o que o cliente mandar nesses cabeçalhos é descartado.
/// </summary>
public sealed class JourneyApiProxyClientIpTests
{
    private sealed class Capture : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static async Task<HttpRequestMessage> Forward(BffOptions options, Action<HttpRequest> setup)
    {
        var capture = new Capture();
        var proxy = new JourneyApiProxy(new HttpClient(capture), Options.Create(options));
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Connection.RemoteIpAddress = IPAddress.Parse("169.254.1.1");
        setup(context.Request);
        await proxy.ForwardAsync(context.Request, "feed/territory-feed");
        return capture.Last!;
    }

    private static string? Header(HttpRequestMessage message, string name) =>
        message.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;

    [Fact]
    public void ClientIp_BehindCloudRun_IsTheLastForwardedAddress()
    {
        Assert.Equal("203.0.113.9", JourneyApiProxy.ClientIp("198.51.100.1, 203.0.113.9", IPAddress.Parse("169.254.1.1"), trustForwardedFor: true));
        Assert.Equal("169.254.1.1", JourneyApiProxy.ClientIp("198.51.100.1, 203.0.113.9", IPAddress.Parse("169.254.1.1"), trustForwardedFor: false));
        Assert.Equal("169.254.1.1", JourneyApiProxy.ClientIp("não-é-ip", IPAddress.Parse("169.254.1.1"), trustForwardedFor: true));
        Assert.Null(JourneyApiProxy.ClientIp(null, null, trustForwardedFor: true));
    }

    [Fact]
    public async Task WithTheKey_SendsTheClientIp_AndDropsWhatTheClientSent()
    {
        var sent = await Forward(
            new BffOptions { ApiBaseUrl = "https://api.example.com", ClientIpKey = "chave-bff", TrustForwardedFor = true },
            r =>
            {
                r.Headers["X-Forwarded-For"] = "203.0.113.9";
                r.Headers[JourneyApiProxy.ClientIpHeader] = "1.1.1.1";
                r.Headers[JourneyApiProxy.ClientIpKeyHeader] = "chave-forjada";
            });

        Assert.Equal("203.0.113.9", Header(sent, JourneyApiProxy.ClientIpHeader));
        Assert.Equal("chave-bff", Header(sent, JourneyApiProxy.ClientIpKeyHeader));
    }

    [Fact]
    public async Task WithoutTheKey_SendsNoClientIpHeaders_EvenIfTheClientSentThem()
    {
        var sent = await Forward(
            new BffOptions { ApiBaseUrl = "https://api.example.com" },
            r =>
            {
                r.Headers[JourneyApiProxy.ClientIpHeader] = "1.1.1.1";
                r.Headers[JourneyApiProxy.ClientIpKeyHeader] = "chave-forjada";
            });

        Assert.Null(Header(sent, JourneyApiProxy.ClientIpHeader));
        Assert.Null(Header(sent, JourneyApiProxy.ClientIpKeyHeader));
    }
}
