using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Transactions;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Integração HTTP FASE55 — AC-55-5 (payout consolidado por período).
/// Territory1 é Active => FeeSplitRule 40/30/30 vigente há 1 ano.
/// </summary>
public sealed class TerritoryPayoutsControllerTests
{
    private static void SeedCheckout(
        InMemoryDataStore store,
        CheckoutStatus status,
        decimal subtotal,
        decimal fee,
        DateTime updatedAtUtc)
    {
        store.Checkouts.Add(new Checkout(
            Guid.NewGuid(),
            territoryId: TestIds.Territory1,
            buyerUserId: Guid.NewGuid(),
            storeId: Guid.NewGuid(),
            status: status,
            currency: "BRL",
            itemsSubtotalAmount: subtotal,
            platformFeeAmount: fee,
            totalAmount: subtotal + fee,
            createdAtUtc: updatedAtUtc,
            updatedAtUtc: updatedAtUtc));
    }

    private static string Iso(DateTimeOffset value) =>
        value.ToString("o", CultureInfo.InvariantCulture);

    private static async Task<HttpClient> ClientAsAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        AuthTestHelper.SetupAuthenticatedClient(client, await AuthTestHelper.LoginForTokenAsync(client, "google", externalId));
        return client;
    }

    [Fact] // AC-F55S-4
    public async Task Consolidated_NeedsLogin_AndTheSystemAdmin()
    {
        using var factory = new ApiFactory();
        using var anonymous = factory.CreateClient();
        using var resident = await ClientAsAsync(factory, "resident-external");
        var url = $"api/v1/territories/{TestIds.Territory1}/payouts/consolidated?from=2026-01-01T00:00:00Z&to=2026-12-31T00:00:00Z";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(url)).StatusCode);
    }

    [Fact] // AC-55-5
    public async Task Consolidated_SumsPaidSplitByRecipient_ExcludesRefundedAndOutOfPeriod()
    {
        using var factory = new ApiFactory();
        var store = factory.GetDataStore();
        var now = DateTime.UtcNow;

        SeedCheckout(store, CheckoutStatus.Paid, 100m, 10m, now.AddDays(-1));
        SeedCheckout(store, CheckoutStatus.Paid, 100m, 10m, now.AddDays(-2));
        SeedCheckout(store, CheckoutStatus.Refunded, 100m, 10m, now.AddDays(-1)); // excluído
        SeedCheckout(store, CheckoutStatus.Paid, 100m, 10m, now.AddDays(-30)); // fora do período

        var from = new DateTimeOffset(now.AddDays(-7), TimeSpan.Zero);
        var to = new DateTimeOffset(now.AddDays(1), TimeSpan.Zero);

        using var client = await ClientAsAsync(factory, "admin-external");
        var response = await client.GetAsync(
            $"api/v1/territories/{TestIds.Territory1}/payouts/consolidated?from={Uri.EscapeDataString(Iso(from))}&to={Uri.EscapeDataString(Iso(to))}");

        response.EnsureSuccessStatusCode();
        var payout = await response.Content.ReadFromJsonAsync<ConsolidatedPayoutResponse>();

        Assert.NotNull(payout);
        Assert.Equal(2, payout!.TransactionCount);
        Assert.Equal(200m, payout.TotalGrossAmount);
        Assert.Equal(20m, payout.TotalFeeAmount);
        Assert.Equal(8m, payout.Lines.First(l => l.Recipient == "implementer").Amount);
        Assert.Equal(6m, payout.Lines.First(l => l.Recipient == "territory_fund").Amount);
        Assert.Equal(6m, payout.Lines.First(l => l.Recipient == "platform").Amount);
        // Reconciliação: soma consolidada == taxa total.
        Assert.Equal(payout.TotalFeeAmount, payout.Lines.Sum(l => l.Amount));
    }

    [Fact] // AC-55-5
    public async Task Consolidated_WhenNoPaidInPeriod_ReturnsEmpty()
    {
        using var factory = new ApiFactory();
        var now = DateTimeOffset.UtcNow;

        using var client = await ClientAsAsync(factory, "admin-external");
        var response = await client.GetAsync(
            $"api/v1/territories/{TestIds.Territory1}/payouts/consolidated?from={Uri.EscapeDataString(Iso(now.AddDays(-1)))}&to={Uri.EscapeDataString(Iso(now))}");

        response.EnsureSuccessStatusCode();
        var payout = await response.Content.ReadFromJsonAsync<ConsolidatedPayoutResponse>();

        Assert.NotNull(payout);
        Assert.Equal(0, payout!.TransactionCount);
        Assert.Empty(payout.Lines);
    }

    [Fact] // AC-55-5
    public async Task Consolidated_WhenFromAfterTo_Returns400()
    {
        using var factory = new ApiFactory();
        var now = DateTimeOffset.UtcNow;

        using var client = await ClientAsAsync(factory, "admin-external");
        var response = await client.GetAsync(
            $"api/v1/territories/{TestIds.Territory1}/payouts/consolidated?from={Uri.EscapeDataString(Iso(now))}&to={Uri.EscapeDataString(Iso(now.AddDays(-1)))}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
