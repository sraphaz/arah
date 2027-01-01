using System.Net;
using Arah.Bff.Middleware;
using Arah.Bff.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Bff.Middleware;

/// <summary>
/// Depois de uma escrita aceita, a leitura seguinte não pode vir do cache (o app dizia "cadastrado"
/// e a lista voltava sem o registro novo).
/// </summary>
public sealed class JourneyProxyCacheInvalidationTests
{
    private sealed class CountingProxy : IJourneyApiProxy
    {
        public int GetCalls { get; private set; }
        public HttpStatusCode WriteStatus { get; set; } = HttpStatusCode.Created;

        public Task<HttpResponseMessage> ForwardAsync(HttpRequest request, string pathAndQuery, CancellationToken cancellationToken = default)
        {
            if (HttpMethods.IsGet(request.Method))
            {
                GetCalls++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"[{GetCalls}]") });
            }

            return Task.FromResult(new HttpResponseMessage(WriteStatus) { Content = new StringContent("{}") });
        }
    }

    private static readonly IOptions<BffOptions> Options = Microsoft.Extensions.Options.Options.Create(
        new BffOptions { ApiBaseUrl = "http://api", EnableCache = true, CacheTtlSeconds = 300 });

    private static async Task<HttpResponse> SendAsync(JourneyProxyMiddleware middleware, IJourneyApiProxy proxy, IJourneyResponseCache cache, string method, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = "/api/v2/journeys/" + path;
        context.Request.Headers.Authorization = "Bearer token-do-usuario";
        context.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(context, proxy, cache);
        return context.Response;
    }

    [Fact]
    public async Task SuccessfulWrite_MakesTheNextReadGoToTheApi()
    {
        var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new JourneyResponseCache(memory, Options);
        var proxy = new CountingProxy();
        var middleware = new JourneyProxyMiddleware(_ => Task.CompletedTask, Options, NullLogger<JourneyProxyMiddleware>.Instance);

        await SendAsync(middleware, proxy, cache, "GET", "map/pins");
        await SendAsync(middleware, proxy, cache, "GET", "map/pins");
        Assert.Equal(1, proxy.GetCalls);

        await SendAsync(middleware, proxy, cache, "POST", "map/entities");
        await SendAsync(middleware, proxy, cache, "GET", "map/pins");

        Assert.Equal(2, proxy.GetCalls);
    }

    [Fact] // AC-F21-12
    public async Task TheCourierLocation_IsNeverCached_AndSendingItKeepsTheRest()
    {
        var cache = new JourneyResponseCache(new MemoryCache(new MemoryCacheOptions()), Options);
        var proxy = new CountingProxy();
        var middleware = new JourneyProxyMiddleware(_ => Task.CompletedTask, Options, NullLogger<JourneyProxyMiddleware>.Instance);

        await SendAsync(middleware, proxy, cache, "GET", "map/pins");
        await SendAsync(middleware, proxy, cache, "PUT", "deliveries/d1/courier-location");
        await SendAsync(middleware, proxy, cache, "GET", "map/pins");
        Assert.Equal(1, proxy.GetCalls);

        await SendAsync(middleware, proxy, cache, "GET", "deliveries/d1/courier-location");
        await SendAsync(middleware, proxy, cache, "GET", "deliveries/d1/courier-location");
        Assert.Equal(3, proxy.GetCalls);
    }

    private sealed class MediaProxy : IJourneyApiProxy
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public Task<HttpResponseMessage> ForwardAsync(HttpRequest request, string pathAndQuery, CancellationToken cancellationToken = default)
        {
            var response = new HttpResponseMessage(Status) { Content = new ByteArrayContent(new byte[] { 1, 2, 3 }) };
            response.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoStore = true };
            return Task.FromResult(response);
        }
    }

    [Fact] // #720
    public async Task Media_IsAskedToTheApiEveryTime_AndTheBrowserIsToldNotToKeepIt()
    {
        var cache = new JourneyResponseCache(new MemoryCache(new MemoryCacheOptions()), Options);
        var proxy = new MediaProxy();
        var middleware = new JourneyProxyMiddleware(_ => Task.CompletedTask, Options, NullLogger<JourneyProxyMiddleware>.Instance);

        var opened = await SendAsync(middleware, proxy, cache, "GET", "media/7d1f");
        // Saiu da conversa: a API passa a responder 404, e a resposta anterior não pode voltar.
        proxy.Status = HttpStatusCode.NotFound;
        var afterLeaving = await SendAsync(middleware, proxy, cache, "GET", "media/7d1f");

        Assert.Equal(StatusCodes.Status200OK, opened.StatusCode);
        Assert.Contains("no-store", opened.Headers.CacheControl.ToString());
        Assert.Equal(StatusCodes.Status404NotFound, afterLeaving.StatusCode);
    }

    [Fact]
    public async Task RejectedWrite_KeepsTheCache()
    {
        var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new JourneyResponseCache(memory, Options);
        var proxy = new CountingProxy { WriteStatus = HttpStatusCode.BadRequest };
        var middleware = new JourneyProxyMiddleware(_ => Task.CompletedTask, Options, NullLogger<JourneyProxyMiddleware>.Instance);

        await SendAsync(middleware, proxy, cache, "GET", "map/pins");
        await SendAsync(middleware, proxy, cache, "POST", "map/entities");
        await SendAsync(middleware, proxy, cache, "GET", "map/pins");

        Assert.Equal(1, proxy.GetCalls);
    }
}
