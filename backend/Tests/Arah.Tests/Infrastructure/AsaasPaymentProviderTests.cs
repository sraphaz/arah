using System.Net;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Infrastructure.Payments.Asaas;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Conector do Asaas: chamadas HTTP, tradução de status e conferência do webhook (sem rede).</summary>
public sealed class AsaasPaymentProviderTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string?, (HttpStatusCode, string)> _respond;

        public FakeHandler(Func<HttpRequestMessage, string?, (HttpStatusCode, string)> respond) => _respond = respond;

        public List<(HttpMethod Method, string Path, string? Body, string? Token)> Calls { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            request.Headers.TryGetValues("access_token", out var token);
            Calls.Add((request.Method, request.RequestUri!.PathAndQuery, body, token?.FirstOrDefault()));
            var (status, json) = _respond(request, body);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    private static readonly Guid Reference = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid PayerId = Guid.Parse("99999999-8888-7777-6666-555555555555");

    private static (AsaasPaymentProvider Provider, FakeHandler Handler) Create(Func<HttpRequestMessage, string?, (HttpStatusCode, string)> respond)
    {
        var handler = new FakeHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api-sandbox.asaas.com/v3/") };
        var options = Options.Create(new AsaasOptions { ApiKey = "test-key", WebhookToken = "hook-secret" });
        return (new AsaasPaymentProvider(http, options, NullLogger<AsaasPaymentProvider>.Instance), handler);
    }

    private static ChargeRequest Pix(string? cpf = "123.456.789-09", IReadOnlyList<ChargeSplit>? splits = null) => new(
        Reference, 54_000, ChargeMethod.Pix, new ChargePayer(PayerId, "Ana Ribeiro", "ana@example.com", cpf),
        "Estadia no Arah", new DateOnly(2026, 12, 5), splits ?? Array.Empty<ChargeSplit>());

    [Fact]
    public async Task CreatePix_CreatesTheCustomer_ThePayment_AndReturnsTheQrCode()
    {
        var (provider, handler) = Create((req, _) => req.RequestUri!.AbsolutePath switch
        {
            "/v3/customers" when req.Method == HttpMethod.Get => (HttpStatusCode.OK, """{"data":[]}"""),
            "/v3/customers" => (HttpStatusCode.OK, """{"id":"cus_1"}"""),
            "/v3/payments" when req.Method == HttpMethod.Get => (HttpStatusCode.OK, """{"data":[]}"""),
            "/v3/payments" => (HttpStatusCode.OK, $$"""{"id":"pay_1","status":"PENDING","value":540.00,"externalReference":"{{Reference}}","invoiceUrl":"https://sandbox.asaas.com/i/1"}"""),
            "/v3/payments/pay_1/pixQrCode" => (HttpStatusCode.OK, """{"encodedImage":"iVBOR","payload":"00020126pix","expirationDate":"2026-12-05 23:59:59"}"""),
            _ => (HttpStatusCode.NotFound, "{}")
        });

        var result = await provider.CreateChargeAsync(
            Pix(splits: new[] { new ChargeSplit("wallet_host", null, 90m), new ChargeSplit("wallet_clean", 5_000, null) }), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        var charge = result.Value!;
        Assert.Equal("pay_1", charge.ProviderChargeId);
        Assert.Equal(Reference, charge.Reference);
        Assert.Equal(ChargeStatus.Pending, charge.Status);
        Assert.Equal(54_000, charge.AmountCents);
        Assert.Equal("00020126pix", charge.PixCopyPaste);
        Assert.Equal("iVBOR", charge.PixQrCodePngBase64);
        Assert.All(handler.Calls, c => Assert.Equal("test-key", c.Token));

        var customer = JsonDocument.Parse(handler.Calls[1].Body!).RootElement;
        Assert.Equal("12345678909", customer.GetProperty("cpfCnpj").GetString());
        Assert.Equal(PayerId.ToString(), customer.GetProperty("externalReference").GetString());

        Assert.StartsWith($"/v3/payments?externalReference={Reference}", handler.Calls[2].Path);
        var payment = JsonDocument.Parse(handler.Calls[3].Body!).RootElement;
        Assert.Equal("cus_1", payment.GetProperty("customer").GetString());
        Assert.Equal("PIX", payment.GetProperty("billingType").GetString());
        Assert.Equal(540.00m, payment.GetProperty("value").GetDecimal());
        Assert.Equal("2026-12-05", payment.GetProperty("dueDate").GetString());
        Assert.Equal(Reference.ToString(), payment.GetProperty("externalReference").GetString());
        var split = payment.GetProperty("split");
        Assert.Equal("wallet_host", split[0].GetProperty("walletId").GetString());
        Assert.Equal(90m, split[0].GetProperty("percentualValue").GetDecimal());
        Assert.Equal(50m, split[1].GetProperty("fixedValue").GetDecimal());
    }

    [Fact]
    public async Task ExistingCustomer_IsReused_AndCardReturnsThePaymentPage()
    {
        var (provider, handler) = Create((req, _) => req.RequestUri!.AbsolutePath switch
        {
            "/v3/customers" => (HttpStatusCode.OK, """{"data":[{"id":"cus_9"}]}"""),
            "/v3/payments" when req.Method == HttpMethod.Get => (HttpStatusCode.OK, """{"data":[]}"""),
            "/v3/payments" => (HttpStatusCode.OK, """{"id":"pay_2","status":"PENDING","value":10,"invoiceUrl":"https://sandbox.asaas.com/i/2"}"""),
            _ => (HttpStatusCode.NotFound, "{}")
        });

        var card = Pix() with { Method = ChargeMethod.Card };
        var result = await provider.CreateChargeAsync(card, CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("https://sandbox.asaas.com/i/2", result.Value!.PaymentUrl);
        Assert.Null(result.Value.PixCopyPaste);
        Assert.Equal(4, handler.Calls.Count);
        Assert.Equal("CREDIT_CARD", JsonDocument.Parse(handler.Calls[2].Body!).RootElement.GetProperty("billingType").GetString());
    }

    [Fact]
    public async Task Errors_AreReadable_AndCpfIsRequiredForNewCustomers()
    {
        var (provider, _) = Create((req, _) => req.RequestUri!.AbsolutePath switch
        {
            "/v3/customers" when req.Method == HttpMethod.Get => (HttpStatusCode.OK, """{"data":[]}"""),
            _ => (HttpStatusCode.BadRequest, """{"errors":[{"code":"invalid_value","description":"Valor inválido."}]}""")
        });

        Assert.Equal("Payer CPF/CNPJ is required.", (await provider.CreateChargeAsync(Pix(cpf: null), CancellationToken.None)).Error);
        Assert.Equal("Valor inválido.", (await provider.CreateChargeAsync(Pix(), CancellationToken.None)).Error);
        Assert.Equal("Amount must be positive.", (await provider.CreateChargeAsync(Pix() with { AmountCents = 0 }, CancellationToken.None)).Error);
    }

    [Theory]
    [InlineData("PENDING", ChargeStatus.Pending)]
    [InlineData("OVERDUE", ChargeStatus.Pending)]
    [InlineData("RECEIVED", ChargeStatus.Paid)]
    [InlineData("CONFIRMED", ChargeStatus.Paid)]
    [InlineData("REFUNDED", ChargeStatus.Refunded)]
    [InlineData("CHARGEBACK_REQUESTED", ChargeStatus.Disputed)]
    public void Statuses_AreTranslated(string asaas, ChargeStatus expected) =>
        Assert.Equal(expected, AsaasPaymentProvider.MapStatus(asaas));

    [Fact]
    public async Task GetCharge_ReadsThePaidDate()
    {
        var (provider, _) = Create((_, _) =>
            (HttpStatusCode.OK, $$"""{"id":"pay_1","status":"RECEIVED","value":540,"externalReference":"{{Reference}}","clientPaymentDate":"2026-12-04"}"""));
        var charge = (await provider.GetChargeAsync("pay_1", CancellationToken.None)).Value!;
        Assert.Equal(ChargeStatus.Paid, charge.Status);
        Assert.Equal(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc), charge.PaidAtUtc);
    }

    [Fact]
    public void Webhook_ChecksTheToken_AndTranslatesThePayment()
    {
        var (provider, _) = Create((_, _) => (HttpStatusCode.OK, "{}"));
        var body = $$$"""{"id":"evt_1","event":"PAYMENT_RECEIVED","payment":{"id":"pay_1","status":"RECEIVED","value":540,"externalReference":"{{{Reference}}}"}}""";

        Assert.False(provider.ParseWebhook(new Dictionary<string, string>(), body).Authentic);
        Assert.False(provider.ParseWebhook(new Dictionary<string, string> { ["asaas-access-token"] = "wrong" }, body).Authentic);

        var hook = provider.ParseWebhook(new Dictionary<string, string> { ["Asaas-Access-Token"] = "hook-secret" }, body);
        Assert.True(hook.Authentic);
        Assert.Equal("evt_1", hook.EventId);
        Assert.Equal("pay_1", hook.ProviderChargeId);
        Assert.Equal(Reference, hook.Reference);
        Assert.Equal(ChargeStatus.Paid, hook.Status);

        var other = provider.ParseWebhook(new Dictionary<string, string> { ["asaas-access-token"] = "hook-secret" }, """{"id":"evt_2","event":"TRANSFER_DONE"}""");
        Assert.True(other.Authentic);
        Assert.Null(other.ProviderChargeId);
    }

    [Fact]
    public async Task RetryingReusesTheOpenCharge_InsteadOfCreatingAnother()
    {
        var (provider, handler) = Create((req, _) => req.RequestUri!.AbsolutePath switch
        {
            "/v3/customers" => (HttpStatusCode.OK, """{"data":[{"id":"cus_9"}]}"""),
            "/v3/payments" when req.Method == HttpMethod.Get => (HttpStatusCode.OK,
                $$"""{"data":[{"id":"pay_7","status":"PENDING","value":540.00,"billingType":"PIX","externalReference":"{{Reference}}"}]}"""),
            "/v3/payments/pay_7/pixQrCode" => (HttpStatusCode.OK, """{"payload":"pix-7"}"""),
            _ => (HttpStatusCode.InternalServerError, "{}")
        });

        var result = await provider.CreateChargeAsync(Pix(), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("pay_7", result.Value!.ProviderChargeId);
        Assert.Equal("pix-7", result.Value.PixCopyPaste);
        Assert.DoesNotContain(handler.Calls, c => c.Method == HttpMethod.Post);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task ServerErrors_AreReportedAsTemporary(HttpStatusCode status)
    {
        var (provider, _) = Create((_, _) => (status, """{"errors":[{"description":"Erro interno"}]}"""));
        Assert.Equal(PaymentProviderErrors.Unavailable, (await provider.GetChargeAsync("pay_1", CancellationToken.None)).Error);
    }

    [Fact]
    public async Task ConcurrentDuplicates_ConvergeToTheOldestCharge()
    {
        var listed = 0;
        var (provider, handler) = Create((req, _) => req.RequestUri!.AbsolutePath switch
        {
            "/v3/customers" => (HttpStatusCode.OK, """{"data":[{"id":"cus_9"}]}"""),
            // 1ª listagem: nada em aberto; depois do POST, outra instância já tinha criado pay_0.
            "/v3/payments" when req.Method == HttpMethod.Get => (HttpStatusCode.OK, listed++ == 0
                ? """{"data":[]}"""
                : """{"data":[{"id":"pay_1","status":"PENDING","value":540.00,"billingType":"PIX","dateCreated":"2026-12-04 10:00:01"},{"id":"pay_0","status":"PENDING","value":540.00,"billingType":"PIX","dateCreated":"2026-12-04 10:00:00"}]}"""),
            "/v3/payments" => (HttpStatusCode.OK, """{"id":"pay_1","status":"PENDING","value":540.00,"billingType":"PIX"}"""),
            "/v3/payments/pay_1" => (HttpStatusCode.OK, """{"deleted":true,"id":"pay_1"}"""),
            "/v3/payments/pay_0/pixQrCode" => (HttpStatusCode.OK, """{"payload":"pix-0"}"""),
            _ => (HttpStatusCode.NotFound, "{}")
        });

        var result = await provider.CreateChargeAsync(Pix(), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("pay_0", result.Value!.ProviderChargeId);
        Assert.Equal("pix-0", result.Value.PixCopyPaste);
        Assert.Contains(handler.Calls, c => c.Method == HttpMethod.Delete && c.Path == "/v3/payments/pay_1");
    }
}
