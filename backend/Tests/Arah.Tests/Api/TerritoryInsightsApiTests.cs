using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Insights;
using Arah.Api.Contracts.Users;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Visão do território e demonstração do ciclo pela API: login opcional, contrato e permissões.</summary>
public sealed class TerritoryInsightsApiTests
{
    [Fact]
    public async Task Anonymous_GetsTheFourDimensions_WithMembersOnlySourcesUnavailable()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var view = await client.GetFromJsonAsync<TerritoryInsightsResponse>($"api/v1/territories/{Guid.NewGuid()}/insights");

        Assert.Equal(new[] { "economy", "community", "nature", "governance" }, view!.Dimensions.Select(d => d.Key));
        var economy = view.Dimensions.Single(d => d.Key == "economy").Indicators;
        Assert.Null(economy.Single(i => i.Key == "open_needs").Value);
        Assert.Null(view.Dimensions.Single(d => d.Key == "governance").Indicators.Single(i => i.Key == "open_votings").Value);
        Assert.Empty(view.Insights);
        var rules = await client.GetFromJsonAsync<InsightRulesResponse>($"api/v1/territories/{Guid.NewGuid()}/insights/rules");
        Assert.False(rules!.CanEdit);
        Assert.Contains(rules.Rules, r => r.Rule == "project-need-meets-offer" && r.Enabled);
    }

    [Fact]
    public async Task Member_SeesCounts_ButCannotDismissBadKeys_OrSwitchRules_OrRunTheDemo()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "insights-member");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));

        var view = await client.GetFromJsonAsync<TerritoryInsightsResponse>($"api/v1/territories/{territoryId}/insights");
        var dismiss = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/insights/dismiss", new DismissInsightRequest("nada"));
        var rule = await client.PutAsJsonAsync($"api/v1/territories/{territoryId}/insights/rules/similar-needs", new SetInsightRuleRequest(false));
        var unknown = await client.PutAsJsonAsync($"api/v1/territories/{territoryId}/insights/rules/inventada", new SetInsightRuleRequest(false));
        var demo = await client.PostAsync($"api/v1/territories/{territoryId}/cycle-demo", null);

        Assert.Equal(0, view!.Dimensions.Single(d => d.Key == "economy").Indicators.Single(i => i.Key == "open_needs").Value);
        Assert.Equal(HttpStatusCode.BadRequest, dismiss.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rule.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, demo.StatusCode);
    }
}
