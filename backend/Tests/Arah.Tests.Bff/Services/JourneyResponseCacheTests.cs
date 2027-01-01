using Arah.Bff.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Bff.Services;

public sealed class JourneyResponseCacheTests
{
    private static IJourneyResponseCache CreateCache(BffOptions options)
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var opts = Options.Create(options);
        return new JourneyResponseCache(memoryCache, opts);
    }

    [Fact]
    public void ShouldCache_WhenCacheDisabled_ReturnsFalse()
    {
        var cache = CreateCache(new BffOptions { EnableCache = false });
        Assert.False(cache.ShouldCache("GET", "feed/territory-feed", 200));
    }

    [Fact]
    public void ShouldCache_OfficialAlerts_NeverServesAnOldAnswer()
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.ShouldCache("GET", "territories/11111111-1111-1111-1111-111111111111/official-alerts", 200));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public void ShouldCache_WhenNotGet_ReturnsFalse(string method)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.ShouldCache(method, "feed/territory-feed", 200));
    }

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    [InlineData(404)]
    [InlineData(500)]
    public void ShouldCache_WhenStatusNot2xx_ReturnsFalse(int statusCode)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.ShouldCache("GET", "feed/territory-feed", statusCode));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(204)]
    [InlineData(299)]
    public void ShouldCache_WhenGetAnd2xx_ReturnsTrue(int statusCode)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.True(cache.ShouldCache("GET", "feed/territory-feed", statusCode));
    }

    [Theory]
    [InlineData("auth")]
    [InlineData("auth/login")]
    [InlineData("auth/refresh")]
    public void ShouldCache_WhenPathIsAuth_ReturnsFalse(string pathAndQuery)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.ShouldCache("GET", pathAndQuery, 200));
    }

    [Theory]
    [InlineData("terms/required")]
    [InlineData("terms/pending")]
    [InlineData("privacy/required")]
    [InlineData("privacy/pending")]
    [InlineData("privacy/acceptances")]
    [InlineData("me/export")]
    [InlineData("me/export?format=json")]
    [InlineData("me/profile")]
    [InlineData("me/preferences")]
    [InlineData("me/interests")]
    [InlineData("me/saved-posts")]
    [InlineData("me/saved-items")]
    [InlineData("me/purchases")]
    [InlineData("me/receiving-account")]
    [InlineData("connections")]
    [InlineData("connections?status=Accepted")]
    [InlineData("connections/pending")]
    [InlineData("connections/privacy")]
    [InlineData("chat/direct?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("chat/conversations/00000000-0000-0000-0000-000000000001/messages")]
    [InlineData("events-v1/00000000-0000-0000-0000-000000000001/participants")]
    [InlineData("people/00000000-0000-0000-0000-000000000001/profile")]
    [InlineData("people/00000000-0000-0000-0000-000000000001/profile/stats")]
    [InlineData("join-requests/incoming/paged?pageNumber=1")]
    [InlineData("coupons/BEMVINDO10")]
    [InlineData("analytics/territories/00000000-0000-0000-0000-000000000001/stats?fromUtc=2026-11-04")]
    [InlineData("demands?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("group-buys?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("stays?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("deliveries?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("community-wallet?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("wellness/offerings?territoryId=00000000-0000-0000-0000-000000000001")]
    [InlineData("marketplace-v1/items/00000000-0000-0000-0000-000000000001/ratings")]
    [InlineData("marketplace-v1/items/00000000-0000-0000-0000-000000000001/ratings/average")]
    [InlineData("marketplace-v1/stores/00000000-0000-0000-0000-000000000001/ratings")]
    [InlineData("marketplace-v1/inquiries/me")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/seller-balance/me")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/seller-balance/me/transactions")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/my-numbers")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/market-fees")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/market-demo")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/founding")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/place-claims")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/insights")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/insights/rules")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/place-claims?status=all")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/place-claims/me")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/place-claims/places/00000000-0000-0000-0000-000000000002")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/finance?days=30")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/finance/managers")]
    [InlineData("territories/00000000-0000-0000-0000-000000000001/finance/managers/candidates?q=ana")]
    [InlineData("marketplace-v1/stores/00000000-0000-0000-0000-000000000001/fiscal-profile")]
    [InlineData("admin/merchant-fiscal-profiles?status=Pending")]
    [InlineData("marketplace-v1/inquiries/received/paged?pageNumber=1")]
    public void ShouldCache_WhenPathIsPerUserConsentOrExport_ReturnsFalse(string pathAndQuery)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.ShouldCache("GET", pathAndQuery, 200));
    }

    [Theory]
    [InlineData("terms/active")]
    [InlineData("privacy/active")]
    public void ShouldCache_WhenPathIsPublicPolicy_ReturnsTrue(string pathAndQuery)
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.True(cache.ShouldCache("GET", pathAndQuery, 200));
    }

    [Fact]
    public void GetTtlSeconds_WhenNoPathConfig_ReturnsDefault()
    {
        var cache = CreateCache(new BffOptions { CacheTtlSeconds = 120 });
        Assert.Equal(120, cache.GetTtlSeconds("feed/territory-feed"));
    }

    [Fact]
    public void GetTtlSeconds_WhenPathConfigMatches_ReturnsPathTtl()
    {
        var cache = CreateCache(new BffOptions
        {
            CacheTtlSeconds = 60,
            CacheTtlByPath = new Dictionary<string, int> { ["feed"] = 30, ["onboarding"] = 300 }
        });
        Assert.Equal(30, cache.GetTtlSeconds("feed/territory-feed"));
        Assert.Equal(300, cache.GetTtlSeconds("onboarding/suggested-territories"));
    }

    [Fact]
    public void GetTtlSeconds_WhenLongerPrefixMatches_ReturnsLongerPrefixTtl()
    {
        var cache = CreateCache(new BffOptions
        {
            CacheTtlSeconds = 60,
            CacheTtlByPath = new Dictionary<string, int> { ["feed"] = 30, ["feed/territory"] = 90 }
        });
        Assert.Equal(90, cache.GetTtlSeconds("feed/territory-feed"));
    }

    [Fact]
    public void TryGet_Set_ThenTryGet_ReturnsCachedResponse()
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        var response = new CachedJourneyResponse(
            200,
            new Dictionary<string, string[]> { ["Content-Type"] = new[] { "application/json" } },
            "application/json",
            "[]"u8.ToArray());

        cache.Set("key1", response, TimeSpan.FromSeconds(60));

        Assert.True(cache.TryGet("key1", out var cached));
        Assert.NotNull(cached);
        Assert.Equal(200, cached.StatusCode);
        Assert.Equal("application/json", cached.Headers["Content-Type"][0]);
        Assert.Equal("[]"u8.ToArray(), cached.Body);
    }

    [Fact]
    public void TryGet_WhenKeyNotSet_ReturnsFalse()
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        Assert.False(cache.TryGet("nonexistent", out var cached));
        Assert.Null(cached);
    }

    [Fact]
    public void InvalidateAll_DropsEveryStoredResponse()
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        var response = new CachedJourneyResponse(200, new Dictionary<string, string[]>(), "application/json", new byte[] { 1 });
        cache.Set(cache.Versioned("map/pins|user1"), response, TimeSpan.FromMinutes(5));
        cache.Set(cache.Versioned("membership/a/me|user2"), response, TimeSpan.FromMinutes(5));
        Assert.True(cache.TryGet(cache.Versioned("map/pins|user1"), out _));

        cache.InvalidateAll();

        Assert.False(cache.TryGet(cache.Versioned("map/pins|user1"), out _));
        Assert.False(cache.TryGet(cache.Versioned("membership/a/me|user2"), out _));
    }

    [Fact]
    public void ReadThatStartedBeforeAWrite_IsNotServedAfterIt()
    {
        var cache = CreateCache(new BffOptions { EnableCache = true });
        var stale = new CachedJourneyResponse(200, new Dictionary<string, string[]>(), "application/json", new byte[] { 1 });
        var keyAtStart = cache.Versioned("map/pins|user1"); // GET começou

        cache.InvalidateAll();                                // escrita terminou no meio
        cache.Set(keyAtStart, stale, TimeSpan.FromMinutes(5)); // GET termina com dado velho

        Assert.False(cache.TryGet(cache.Versioned("map/pins|user1"), out _));
    }
}
