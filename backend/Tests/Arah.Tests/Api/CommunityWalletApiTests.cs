using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Wallets;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Carteira territorial pela API: autenticação, membros, saldo, envio sem saldo e crédito só da curadoria.</summary>
public sealed class CommunityWalletApiTests
{
    [Fact]
    public async Task Wallet_Auth_Membership_NoBalance_AndCreditsOnlyForCurators()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"api/v1/community-wallet?territoryId={territoryId}")).StatusCode);

        var me = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"wallet-me-{Guid.NewGuid()}");
        var neighbor = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"wallet-nb-{Guid.NewGuid()}");
        AuthTestHelper.SetupAuthenticatedClient(client, me.Token);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("api/v1/community-wallet")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"api/v1/community-wallet?territoryId={territoryId}")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var memberships = scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>();
            foreach (var userId in new[] { me.User.Id, neighbor.User.Id })
            {
                await memberships.AddAsync(
                    new TerritoryMembership(Guid.NewGuid(), userId, territoryId, MembershipRole.Resident,
                        ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow),
                    CancellationToken.None);
            }
        }

        var wallet = await client.GetFromJsonAsync<CommunityWalletResponse>($"api/v1/community-wallet?territoryId={territoryId}");
        Assert.Equal(0, wallet!.Balance);
        Assert.Equal("Aratá", wallet.Currency.Name);
        Assert.False(wallet.CanCredit);
        Assert.False(wallet.TopUpAvailable);
        Assert.Equal(10_000, wallet.Limits.MaxTransfer);
        Assert.NotEmpty(wallet.Limits.TransferPresets);

        var settings = await client.GetFromJsonAsync<WalletSettingsResponse>($"api/v1/community-wallet/settings?territoryId={territoryId}");
        Assert.False(settings!.Customized);
        Assert.Equal(wallet.Currency.Symbol, settings.Currency.Symbol);
        var notCuratorSettings = await client.PutAsJsonAsync($"api/v1/community-wallet/settings?territoryId={territoryId}",
            new UpdateWalletSettingsRequest("Concha", "Ç", 100, 50, 20, new long[] { 10 }, new long[] { 5 }));
        Assert.Equal(HttpStatusCode.Forbidden, notCuratorSettings.StatusCode);

        var history = await client.GetFromJsonAsync<ListCurrencyRulesHistoryResponse>($"api/v1/community-wallet/settings/history?territoryId={territoryId}");
        Assert.Empty(history!.Items);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.GetAsync($"api/v1/community-wallet/settings/history?territoryId={Guid.NewGuid()}")).StatusCode);

        var noBalance = await client.PostAsJsonAsync("api/v1/community-wallet/transfers",
            new TransferRequest(territoryId, neighbor.User.Id, 10, "teste", Guid.NewGuid().ToString("N")));
        Assert.Equal(HttpStatusCode.Conflict, noBalance.StatusCode);

        var notCurator = await client.PostAsJsonAsync("api/v1/community-wallet/credits",
            new CreditRequest(territoryId, neighbor.User.Id, 10, "Mutirão", null));
        Assert.Equal(HttpStatusCode.Forbidden, notCurator.StatusCode);

        var entries = await client.GetFromJsonAsync<ListWalletEntriesResponse>($"api/v1/community-wallet/entries?territoryId={territoryId}");
        Assert.Empty(entries!.Items);
        var recipients = await client.GetFromJsonAsync<List<WalletRecipientResponse>>($"api/v1/community-wallet/recipients?territoryId={territoryId}");
        Assert.Contains(recipients!, r => r.UserId == neighbor.User.Id);
        Assert.DoesNotContain(recipients!, r => r.UserId == me.User.Id);
    }

    [Fact]
    public async Task Fund_Auth_Membership_NoBalance_AndUsedOnlyByCurators()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        const string fund = "api/v1/community-wallet/fund";

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{fund}?territoryId={territoryId}")).StatusCode);

        var me = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"fund-me-{Guid.NewGuid()}");
        AuthTestHelper.SetupAuthenticatedClient(client, me.Token);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(fund)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"{fund}?territoryId={territoryId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"{fund}/entries?territoryId={territoryId}")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
                new TerritoryMembership(Guid.NewGuid(), me.User.Id, territoryId, MembershipRole.Resident,
                    ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow),
                CancellationToken.None);
        }

        var summary = await client.GetFromJsonAsync<CommunityFundResponse>($"{fund}?territoryId={territoryId}");
        Assert.Equal((0L, false, 10_000L), (summary!.Balance, summary.CanAllocate, summary.MaxContribution));
        Assert.Empty((await client.GetFromJsonAsync<ListFundEntriesResponse>($"{fund}/entries?territoryId={territoryId}"))!.Items);

        var noBalance = await client.PostAsJsonAsync($"{fund}/contributions", new FundContributionRequest(territoryId, 10, null));
        Assert.Equal(HttpStatusCode.Conflict, noBalance.StatusCode);
        var notCurator = await client.PostAsJsonAsync($"{fund}/allocations",
            new FundAllocationRequest(territoryId, Guid.NewGuid(), 10, "Conserto do telhado", null));
        Assert.Equal(HttpStatusCode.Forbidden, notCurator.StatusCode);
    }
}
