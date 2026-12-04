using System.Net;
using System.Text;
using Arah.Application.Common;
using Arah.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Webhook do provedor: rota por nome, token conferido pelo provedor e avisos sempre confirmados.</summary>
public sealed class PaymentWebhookApiTests
{
    private sealed class FakeProvider : IPaymentProvider
    {
        public string Name => "fake";

        public Task<OperationResult<ProviderCharge>> CreateChargeAsync(ChargeRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<OperationResult<ProviderCharge>> GetChargeAsync(string providerChargeId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<OperationResult<ProviderCharge>> RefundAsync(string providerChargeId, long? amountCents, string? reason, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public PaymentWebhookEvent ParseWebhook(IReadOnlyDictionary<string, string> headers, string body) =>
            headers.TryGetValue("x-token", out var token) && token == "ok"
                ? new PaymentWebhookEvent(true, "evt_1", "PAYMENT_RECEIVED", "ch_1", Guid.NewGuid(), ChargeStatus.Paid)
                : PaymentWebhookEvent.Rejected;
    }

    private static HttpContent Body() => new StringContent("""{"id":"evt_1"}""", Encoding.UTF8, "application/json");

    [Fact]
    public async Task WithoutProvider_Is404()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsync("api/v1/webhooks/payments/asaas", Body());
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChecksTheProviderToken_AndAcknowledgesUnknownCheckouts()
    {
        using var baseFactory = new ApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.AddSingleton<IPaymentProvider, FakeProvider>()));
        using var client = factory.CreateClient();

        var wrongProvider = await client.PostAsync("api/v1/webhooks/payments/asaas", Body());
        var noToken = await client.PostAsync("api/v1/webhooks/payments/fake", Body());
        using var signed = new HttpRequestMessage(HttpMethod.Post, "api/v1/webhooks/payments/fake") { Content = Body() };
        signed.Headers.Add("x-token", "ok");
        var accepted = await client.SendAsync(signed);

        Assert.Equal(HttpStatusCode.NotFound, wrongProvider.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, noToken.StatusCode);
        // Checkout que não existe: confirmado para o provedor não reenviar; fica no log.
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }
}
