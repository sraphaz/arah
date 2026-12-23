using System.Linq;
using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Transactions;
using Arah.Api.Contracts.Users;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Integração HTTP FASE55 — AC-55-2 (quote) e AC-55-3 (receipt). Toda rota exige login: os casos de
/// regra de negócio usam o administrador do sistema; quem pode ver e estornar está no teste de acesso.
/// Territory1 é Active => FeeSplitRule 40/30/30 já semeada pelo InMemoryDataStore.
/// </summary>
public sealed class TransactionsControllerTests
{
    private static void SeedCheckout(InMemoryDataStore store, Guid checkoutId, CheckoutStatus status)
    {
        store.Checkouts.Add(new Checkout(
            checkoutId,
            territoryId: TestIds.Territory1,
            buyerUserId: Guid.NewGuid(),
            storeId: Guid.NewGuid(),
            status: status,
            currency: "BRL",
            itemsSubtotalAmount: 100m,
            platformFeeAmount: 10m,
            totalAmount: 110m,
            // Pedido de antes do modelo de duas camadas (que, no modo em memória, vale desde a subida da API).
            createdAtUtc: DateTime.UtcNow.AddDays(-1),
            updatedAtUtc: DateTime.UtcNow));
    }

    private static (Guid StoreId, Guid CheckoutId) SeedCheckoutWithStore(InMemoryDataStore store, CheckoutStatus status)
    {
        var storeId = Guid.NewGuid();
        var checkoutId = Guid.NewGuid();
        store.TerritoryStores.Add(new Store(
            storeId,
            TestIds.Territory1,
            TestIds.ResidentUser,
            "HTTP Payment Store",
            null,
            StoreStatus.Active,
            true,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow));
        SeedCheckout(store, checkoutId, status, storeId);
        return (storeId, checkoutId);
    }

    private static void SeedCheckout(
        InMemoryDataStore store,
        Guid checkoutId,
        CheckoutStatus status,
        Guid storeId)
    {
        store.Checkouts.Add(new Checkout(
            checkoutId,
            territoryId: TestIds.Territory1,
            buyerUserId: Guid.NewGuid(),
            storeId: storeId,
            status: status,
            currency: "BRL",
            itemsSubtotalAmount: 100m,
            platformFeeAmount: 10m,
            totalAmount: 110m,
            // Pedido de antes do modelo de duas camadas (que, no modo em memória, vale desde a subida da API).
            createdAtUtc: DateTime.UtcNow.AddDays(-1),
            updatedAtUtc: DateTime.UtcNow));
    }

    private static async Task<HttpClient> AdminClientAsync(ApiFactory factory) =>
        await ClientAsAsync(factory, "admin-external");

    private static async Task<HttpClient> ClientAsAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", externalId);
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        return client;
    }

    [Fact] // AC-55-6, AC-55-9
    public async Task Transactions_NeedLogin_OnlyBuyerSellerOrAdminSeeThem_AndOnlyTheSellerRefunds()
    {
        using var factory = new ApiFactory();
        using var anonymous = factory.CreateClient();
        using var buyer = await ClientAsAsync(factory, "transactions-buyer");
        using var stranger = await ClientAsAsync(factory, "transactions-stranger");
        using var seller = await ClientAsAsync(factory, "resident-external"); // dono da loja semeada
        var buyerId = (await buyer.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile"))!.Id;
        var (storeId, _) = SeedCheckoutWithStore(factory.GetDataStore(), CheckoutStatus.Paid);
        var checkoutId = Guid.NewGuid();
        factory.GetDataStore().Checkouts.Add(new Checkout(checkoutId, TestIds.Territory1, buyerId, storeId, CheckoutStatus.Paid, "BRL",
            100m, 10m, 110m, DateTime.UtcNow, DateTime.UtcNow));
        var receipt = $"api/v1/transactions/{checkoutId}/receipt";
        var refund = $"api/v1/transactions/{checkoutId}/refund";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(receipt)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(refund, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"api/v1/transactions/{checkoutId}/quote", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(receipt)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync(refund, null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await buyer.GetAsync(receipt)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await seller.GetAsync(receipt)).StatusCode);
        // Quem comprou não estorna o próprio pedido; quem vendeu, sim.
        Assert.Equal(HttpStatusCode.NotFound, (await buyer.PostAsync(refund, null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await seller.PostAsync(refund, null)).StatusCode);
        // Pagar é de quem comprou.
        Assert.Equal(HttpStatusCode.NotFound,
            (await seller.PostAsJsonAsync($"api/v1/transactions/{checkoutId}/pay", new TransactionPayRequest("pix"))).StatusCode);
    }

    [Fact] // AC-55-2
    public async Task Quote_WhenCheckoutFinalized_Returns200WithSplitByActiveRule()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var response = await client.PostAsync($"api/v1/transactions/{checkoutId}/quote", content: null);

        response.EnsureSuccessStatusCode();
        var quote = await response.Content.ReadFromJsonAsync<TransactionQuoteResponse>();

        Assert.NotNull(quote);
        Assert.Equal(TestIds.Territory1, quote!.TerritoryId);
        Assert.Equal(100m, quote.GrossAmount);
        Assert.Equal(10m, quote.FeeAmount);
        Assert.Equal(90m, quote.NetToSeller);
        Assert.Equal(3, quote.Split.Count);
        Assert.Equal(4m, quote.Split.First(s => s.Recipient == "implementer").Amount);
        Assert.Equal(3m, quote.Split.First(s => s.Recipient == "territory_fund").Amount);
        Assert.Equal(3m, quote.Split.First(s => s.Recipient == "platform").Amount);
        // Reconciliação: soma dos splits == taxa.
        Assert.Equal(quote.FeeAmount, quote.Split.Sum(s => s.Amount));
        Assert.NotEqual(Guid.Empty, quote.FeeSplitRuleId);
    }

    [Fact] // AC-55-2
    public async Task Quote_WhenTransactionMissing_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = await AdminClientAsync(factory);

        var response = await client.PostAsync($"api/v1/transactions/{Guid.NewGuid()}/quote", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // AC-55-3
    public async Task Receipt_WhenCheckoutPaid_Returns200WithPaidAt()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Paid);

        using var client = await AdminClientAsync(factory);
        var response = await client.GetAsync($"api/v1/transactions/{checkoutId}/receipt");

        response.EnsureSuccessStatusCode();
        var receipt = await response.Content.ReadFromJsonAsync<TransactionReceiptResponse>();

        Assert.NotNull(receipt);
        Assert.Equal("Paid", receipt!.Status);
        Assert.NotNull(receipt.PaidAtUtc);
        Assert.Equal(3, receipt.Split.Count);
        Assert.Equal(receipt.FeeAmount, receipt.Split.Sum(s => s.Amount));
    }

    [Fact] // AC-55-3
    public async Task Receipt_WhenCheckoutNotPaid_Returns400()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var response = await client.GetAsync($"api/v1/transactions/{checkoutId}/receipt");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // AC-55-3
    public async Task Receipt_WhenTransactionMissing_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = await AdminClientAsync(factory);

        var response = await client.GetAsync($"api/v1/transactions/{Guid.NewGuid()}/receipt");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // AC-55-6
    public async Task Refund_WhenPaid_Returns200AndReversesFeeAndSplitProportionally()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Paid);

        using var client = await AdminClientAsync(factory);
        var response = await client.PostAsync($"api/v1/transactions/{checkoutId}/refund", content: null);

        response.EnsureSuccessStatusCode();
        var refund = await response.Content.ReadFromJsonAsync<TransactionRefundResponse>();

        Assert.NotNull(refund);
        Assert.Equal("Refunded", refund!.Status);
        Assert.Equal(-10m, refund.ReversedFeeAmount);
        Assert.Equal(-90m, refund.ReversedNetToSeller);
        Assert.Equal(3, refund.ReversedSplit.Count);
        Assert.Equal(-4m, refund.ReversedSplit.First(s => s.Recipient == "implementer").Amount);
        Assert.Equal(-3m, refund.ReversedSplit.First(s => s.Recipient == "territory_fund").Amount);
        Assert.Equal(-3m, refund.ReversedSplit.First(s => s.Recipient == "platform").Amount);
        // Reconciliação: soma das reversões == taxa revertida.
        Assert.Equal(refund.ReversedFeeAmount, refund.ReversedSplit.Sum(s => s.Amount));
    }

    [Fact] // AC-55-6
    public async Task Refund_WhenAlreadyRefunded_Returns409()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Paid);

        using var client = await AdminClientAsync(factory);
        var first = await client.PostAsync($"api/v1/transactions/{checkoutId}/refund", content: null);
        first.EnsureSuccessStatusCode();

        var second = await client.PostAsync($"api/v1/transactions/{checkoutId}/refund", content: null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact] // AC-55-6
    public async Task Refund_WhenNotPaid_Returns400()
    {
        using var factory = new ApiFactory();
        var checkoutId = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), checkoutId, CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var response = await client.PostAsync($"api/v1/transactions/{checkoutId}/refund", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // AC-55-6
    public async Task Refund_WhenTransactionMissing_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = await AdminClientAsync(factory);

        var response = await client.PostAsync($"api/v1/transactions/{Guid.NewGuid()}/refund", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // DOD-05
    public async Task Pay_WhenCheckoutCreated_Returns200WithGatewayPaymentId()
    {
        using var factory = new ApiFactory();
        var (_, checkoutId) = SeedCheckoutWithStore(factory.GetDataStore(), CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var response = await client.PostAsJsonAsync(
            $"api/v1/transactions/{checkoutId}/pay",
            new TransactionPayRequest("pix"));

        response.EnsureSuccessStatusCode();
        var payment = await response.Content.ReadFromJsonAsync<TransactionPayResponse>();

        Assert.NotNull(payment);
        Assert.Equal("AwaitingPayment", payment!.Status);
        Assert.False(string.IsNullOrWhiteSpace(payment.GatewayPaymentId));
        Assert.NotNull(payment.PixCopyPasteCode);
    }

    [Fact] // DOD-05
    public async Task PayThenMockWebhook_ThenReceipt_ReturnsPaid()
    {
        using var factory = new ApiFactory();
        var (_, checkoutId) = SeedCheckoutWithStore(factory.GetDataStore(), CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var payResponse = await client.PostAsJsonAsync(
            $"api/v1/transactions/{checkoutId}/pay",
            new TransactionPayRequest("pix"));
        payResponse.EnsureSuccessStatusCode();
        var payment = await payResponse.Content.ReadFromJsonAsync<TransactionPayResponse>();

        var webhookResponse = await client.PostAsJsonAsync(
            "api/v1/webhooks/checkout/mock-approved",
            new { checkoutId, gatewayPaymentId = payment!.GatewayPaymentId });
        webhookResponse.EnsureSuccessStatusCode();

        var receiptResponse = await client.GetAsync($"api/v1/transactions/{checkoutId}/receipt");
        receiptResponse.EnsureSuccessStatusCode();
        var receipt = await receiptResponse.Content.ReadFromJsonAsync<TransactionReceiptResponse>();

        Assert.NotNull(receipt);
        Assert.Equal("Paid", receipt!.Status);
        Assert.NotNull(receipt.PaidAtUtc);
    }

    [Fact] // DOD-05
    public async Task ConfirmPayment_WhenAlreadyPaid_Returns200WithAlreadyPaidFlag()
    {
        using var factory = new ApiFactory();
        var (_, checkoutId) = SeedCheckoutWithStore(factory.GetDataStore(), CheckoutStatus.Created);

        using var client = await AdminClientAsync(factory);
        var payResponse = await client.PostAsJsonAsync(
            $"api/v1/transactions/{checkoutId}/pay",
            new TransactionPayRequest("pix"));
        var payment = await payResponse.Content.ReadFromJsonAsync<TransactionPayResponse>();

        await client.PostAsJsonAsync(
            "api/v1/webhooks/checkout/mock-approved",
            new { checkoutId, gatewayPaymentId = payment!.GatewayPaymentId });

        var confirmResponse = await client.PostAsJsonAsync(
            $"api/v1/transactions/{checkoutId}/confirm-payment",
            new TransactionConfirmPaymentRequest(payment.GatewayPaymentId));
        confirmResponse.EnsureSuccessStatusCode();
        var confirm = await confirmResponse.Content.ReadFromJsonAsync<TransactionConfirmPaymentResponse>();

        Assert.NotNull(confirm);
        Assert.True(confirm!.AlreadyPaid);
        Assert.Equal("Paid", confirm.Status);
    }

    [Fact] // DOD-05
    public async Task Pay_WhenTransactionMissing_Returns404()
    {
        using var factory = new ApiFactory();
        using var client = await AdminClientAsync(factory);

        var response = await client.PostAsJsonAsync(
            $"api/v1/transactions/{Guid.NewGuid()}/pay",
            new TransactionPayRequest("pix"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // AC-F66-4, AC-F66-5
    public async Task Quote_NewOrder_SplitsPlatformAndTerritoryFund_WithoutImplementer_OldOrderKeepsTheOldRule()
    {
        using var factory = new ApiFactory();
        using var client = await AdminClientAsync(factory);
        var newOrder = Guid.NewGuid();
        factory.GetDataStore().Checkouts.Add(new Checkout(newOrder, TestIds.Territory1, Guid.NewGuid(), Guid.NewGuid(),
            CheckoutStatus.Created, "BRL", 100m, 7m, 100m, DateTime.UtcNow.AddMinutes(1), DateTime.UtcNow.AddMinutes(1)));
        var oldOrder = Guid.NewGuid();
        SeedCheckout(factory.GetDataStore(), oldOrder, CheckoutStatus.Created);

        var fresh = await (await client.PostAsync($"api/v1/transactions/{newOrder}/quote", null)).Content.ReadFromJsonAsync<TransactionQuoteResponse>();
        var legacy = await (await client.PostAsync($"api/v1/transactions/{oldOrder}/quote", null)).Content.ReadFromJsonAsync<TransactionQuoteResponse>();

        Assert.Equal(2, fresh!.Split.Count);
        Assert.Equal(4m, fresh.Split.First(s => s.Recipient == "platform").Amount);
        Assert.Equal(3m, fresh.Split.First(s => s.Recipient == "territory_fund").Amount);
        Assert.DoesNotContain(fresh.Split, s => s.Recipient == "implementer");
        Assert.Equal(Guid.Empty, fresh.FeeSplitRuleId);
        Assert.Equal(3, legacy!.Split.Count);
        Assert.Equal(4m, legacy.Split.First(s => s.Recipient == "implementer").Amount);
    }
}

