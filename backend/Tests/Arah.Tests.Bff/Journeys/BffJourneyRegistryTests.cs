using Arah.Bff.Journeys;
using Xunit;

namespace Arah.Tests.Bff.Journeys;

public sealed class BffJourneyRegistryTests
{
    [Fact]
    public void BasePath_IsJourneysPrefix()
    {
        Assert.NotEmpty(BffJourneyRegistry.BasePath);
        Assert.EndsWith("/", BffJourneyRegistry.BasePath);
    }

    [Fact]
    public void AllPathPrefixes_ContainsAllTwentyJourneys()
    {
        var prefixes = BffJourneyRegistry.AllPathPrefixes;
        Assert.Equal(BffJourneyRegistry.AllEndpoints.Count, prefixes.Count);
        foreach (var journey in BffJourneyRegistry.AllPathPrefixes)
            Assert.Contains(journey, prefixes);
    }

    [Fact]
    public void CacheableGetEndpoints_HasEntryForJourneysWithCacheableGets()
    {
        var cacheable = BffJourneyRegistry.CacheableGetEndpoints;
        Assert.Equal(BffJourneyRegistry.AllEndpoints.Count - BffJourneyRegistry.NonCacheableJourneys.Count, cacheable.Count);
        foreach (var journey in BffJourneyRegistry.AllPathPrefixes)
        {
            if (BffJourneyRegistry.NonCacheableJourneys.Contains(journey))
                Assert.False(cacheable.ContainsKey(journey));
            else
                Assert.True(cacheable.ContainsKey(journey));
        }
    }

    [Theory]
    [InlineData("onboarding", "suggested-territories", "onboarding/suggested-territories")]
    [InlineData("feed", "territory-feed", "feed/territory-feed")]
    [InlineData("events", "territory-events", "events/territory-events")]
    [InlineData("marketplace", "search", "marketplace/search")]
    [InlineData("auth", "login", "auth/login")]
    [InlineData("me", "profile", "me/profile")]
    public void PathAndQuery_ReturnsExpectedPath(string journey, string subPath, string expected)
    {
        Assert.Equal(expected, BffJourneyRegistry.PathAndQuery(journey, subPath));
    }

    [Theory]
    [InlineData("onboarding", "api/v2/journeys/onboarding")]
    [InlineData("feed", "api/v2/journeys/feed")]
    [InlineData("auth", "api/v1/auth")]
    [InlineData("me", "api/v1/users/me")]
    [InlineData("connections", "api/v1/connections")]
    [InlineData("territories", "api/v1/territories")]
    [InlineData("membership", "api/v1/memberships")]
    [InlineData("map", "api/v1/map")]
    [InlineData("assets", "api/v1/assets")]
    [InlineData("media", "api/v1/media")]
    [InlineData("subscription-plans", "api/v1/subscription-plans")]
    [InlineData("subscriptions", "api/v1/subscriptions")]
    [InlineData("notifications", "api/v1/notifications")]
    [InlineData("marketplace-v1", "api/v1")]
    [InlineData("moderation", "api/v1/territories")]
    [InlineData("governance", "api/v1/territories")]
    [InlineData("chat", "api/v1/chat")]
    [InlineData("alerts", "api/v1/alerts")]
    [InlineData("admin", "api/v1/admin")]
    [InlineData("terms", "api/v1/terms")]
    [InlineData("privacy", "api/v1/privacy")]
    [InlineData("reports", "api/v1/reports")]
    [InlineData("blocks", "api/v1/blocks")]
    [InlineData("events-v1", "api/v1/events")]
    [InlineData("people", "api/v1/users")]
    [InlineData("join-requests", "api/v1/join-requests")]
    [InlineData("coupons", "api/v1/coupons")]
    [InlineData("analytics", "api/v1/analytics")]
    [InlineData("demands", "api/v1/demands")]
    [InlineData("projects", "api/v1/projects")]
    [InlineData("group-buys", "api/v1/group-buys")]
    [InlineData("stays", "api/v1/stays")]
    [InlineData("deliveries", "api/v1/deliveries")]
    [InlineData("community-wallet", "api/v1/community-wallet")]
    [InlineData("wellness", "api/v1/wellness")]
    [InlineData("unknown", "api/v2/journeys/unknown")]
    public void GetApiPathBase_ReturnsExpectedApiPath(string journeyName, string expectedBase)
    {
        Assert.Equal(expectedBase, BffJourneyRegistry.GetApiPathBase(journeyName));
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public void Projects_ExposeThePublicPageSwitch(string method)
    {
        Assert.Contains(BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Projects],
            e => e.Path == "{projectId}/public-page" && e.Method == method);
    }

    [Fact]
    public void AllEndpoints_HasEntryForEachJourney()
    {
        var all = BffJourneyRegistry.AllEndpoints;
        Assert.Equal(BffJourneyRegistry.AllEndpoints.Count, all.Count);
        foreach (var kv in BffJourneyRegistry.AllEndpoints)
            Assert.Equal(kv.Value.Count, all[kv.Key].Count);
    }

    [Fact]
    public void AllEndpoints_Onboarding_ContainsGetAndPost()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Onboarding];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("suggested-territories", paths);
        Assert.Contains("complete", paths);
        Assert.Contains(list, e => e.Method == "GET");
        Assert.Contains(list, e => e.Method == "POST");
    }

    [Fact]
    public void AllEndpoints_Feed_ContainsTerritoryFeedCreatePostInteract()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Feed];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("territory-feed", paths);
        Assert.Contains("create-post", paths);
        Assert.Contains("interact", paths);
    }

    [Fact]
    public void AllEndpoints_Events_ContainsTerritoryEventsCreateParticipate()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Events];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("territory-events", paths);
        Assert.Contains("create-event", paths);
        Assert.Contains("participate", paths);
    }

    [Fact]
    public void AllEndpoints_Marketplace_ContainsSearchAddToCartCheckout()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Marketplace];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("search", paths);
        Assert.Contains("add-to-cart", paths);
        Assert.Contains("checkout", paths);
    }

    [Fact]
    public void CacheableGetEndpoints_Onboarding_HasSuggestedTerritories()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Onboarding];
        Assert.Single(list);
        Assert.Equal("suggested-territories", list[0].Path);
        Assert.Equal("GET", list[0].Method);
    }

    [Fact]
    public void CacheableGetEndpoints_Feed_HasTerritoryFeed()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Feed];
        Assert.Single(list);
        Assert.Equal("territory-feed", list[0].Path);
    }

    [Fact]
    public void CacheableGetEndpoints_Events_HasTerritoryEvents()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Events];
        Assert.Single(list);
        Assert.Equal("territory-events", list[0].Path);
    }

    [Fact]
    public void CacheableGetEndpoints_Marketplace_HasSearch()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Marketplace];
        Assert.Single(list);
        Assert.Equal("search", list[0].Path);
    }

    [Fact]
    public void CacheableGetEndpoints_Me_LeavesEditableDataOut()
    {
        // Perfil, preferências e interesses mudam por edição do próprio usuário.
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Me];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.DoesNotContain("profile", paths);
        Assert.DoesNotContain("preferences", paths);
        Assert.DoesNotContain("interests", paths);
        Assert.Contains("devices", paths);
    }

    [Fact]
    public void CacheableGetEndpoints_Connections_OnlySearchAndSuggestions()
    {
        // Lista, pendentes e privacidade mudam por ação do próprio usuário.
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Connections];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.DoesNotContain("", paths);
        Assert.DoesNotContain("pending", paths);
        Assert.DoesNotContain("privacy", paths);
        Assert.Contains("suggestions", paths);
        Assert.Contains("users/search", paths);
    }

    [Fact]
    public void CacheableGetEndpoints_Territories_HasListAndPaged()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Territories];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("", paths);
        Assert.Contains("paged", paths);
    }

    [Fact]
    public void CacheableGetEndpoints_Membership_HasMe()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Membership];
        Assert.Contains(list, e => e.Path == "me");
    }

    [Fact]
    public void CacheableGetEndpoints_Map_HasEntitiesAndPins()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Map];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("entities", paths);
        Assert.Contains("pins", paths);
    }

    [Fact]
    public void CacheableGetEndpoints_Assets_HasListAndPaged()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Assets];
        Assert.Contains(list, e => e.Path == "");
        Assert.Contains(list, e => e.Path == "paged");
    }

    [Fact]
    public void Media_IsNeverCached()
    {
        // Quem perdeu o acesso (saiu da conversa) não pode receber uma cópia guardada.
        Assert.False(BffJourneyRegistry.CacheableGetEndpoints.ContainsKey(BffJourneyRegistry.Media));
        Assert.Contains(BffJourneyRegistry.Media, BffJourneyRegistry.NonCacheableJourneys);
    }

    [Fact]
    public void CacheableGetEndpoints_Subscriptions_HasMe()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Subscriptions];
        Assert.Contains(list, e => e.Path == "me");
    }

    [Fact]
    public void Notifications_AreNeverCached_AndExposeReadAll()
    {
        // Lida/não lida muda por ação do próprio usuário: o BFF não guarda a lista.
        Assert.False(BffJourneyRegistry.CacheableGetEndpoints.ContainsKey(BffJourneyRegistry.Notifications));
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Notifications];
        Assert.Contains(list, e => e.Path == "paged" && e.Method == "GET");
        Assert.Contains(list, e => e.Path == "unread-count" && e.Method == "GET");
        Assert.Contains(list, e => e.Path == "read-all" && e.Method == "POST");
    }

    [Fact]
    public void CacheableGetEndpoints_MarketplaceV1_HasCart()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.MarketplaceV1];
        Assert.Contains(list, e => e.Path == "cart");
    }

    [Fact]
    public void AllEndpoints_Governance_ContainsVotingsLifecycle()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.Governance];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("{territoryId}/votings", paths);
        Assert.Contains("{territoryId}/votings/{votingId}", paths);
        Assert.Contains("{territoryId}/votings/{votingId}/vote", paths);
        Assert.Contains("{territoryId}/votings/{votingId}/close", paths);
        Assert.Contains("{territoryId}/votings/{votingId}/results", paths);
        Assert.Contains(list, e => e.Method == "GET");
        Assert.Contains(list, e => e.Method == "POST");
    }

    [Fact]
    public void CacheableGetEndpoints_Governance_HasVotingsReads()
    {
        var list = BffJourneyRegistry.CacheableGetEndpoints[BffJourneyRegistry.Governance];
        var paths = list.Select(e => e.Path).ToHashSet();
        Assert.Contains("{territoryId}/votings", paths);
        Assert.Contains("{territoryId}/votings/{votingId}/results", paths);
        Assert.All(list, e => Assert.Equal("GET", e.Method));
    }

    [Fact]
    public void AllEndpoints_CommunityWallet_DocumentsTheTerritorySettings()
    {
        var list = BffJourneyRegistry.AllEndpoints[BffJourneyRegistry.CommunityWallet];
        Assert.Contains(list, e => e.Path == "settings" && e.Method == "GET");
        Assert.Contains(list, e => e.Path == "settings" && e.Method == "PUT");
        Assert.Contains(list, e => e.Path == "settings/history" && e.Method == "GET");
        Assert.Contains(list, e => e.Path == "fund/contributions" && e.Method == "POST");
        Assert.Contains(list, e => e.Path == "fund/allocations" && e.Method == "POST");
        Assert.Contains(BffJourneyRegistry.CommunityWallet, BffJourneyRegistry.NonCacheableJourneys);
    }
}
