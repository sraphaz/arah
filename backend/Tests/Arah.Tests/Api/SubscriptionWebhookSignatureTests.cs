using System.Net;
using System.Security.Cryptography;
using System.Text;
using Arah.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Auditoria 08/12, M7: webhooks de assinatura recusam o evento quando falta o segredo (fora de desenvolvimento)
/// e conferem a assinatura do Mercado Pago no formato atual (<c>ts=..,v1=..</c> sobre o manifesto).
/// </summary>
public sealed class SubscriptionWebhookSignatureTests
{
    private const string WebhookKey = "segredo-do-webhook";

    private static string Sign(string manifest) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookKey), Encoding.UTF8.GetBytes(manifest))).ToLowerInvariant();

    [Fact]
    public void MercadoPago_ValidSignature_IsAccepted()
    {
        var v1 = Sign("id:abc123;request-id:req-1;ts:1733650000;");
        Assert.True(WebhookSignatures.VerifyMercadoPago($"ts=1733650000,v1={v1}", "req-1", "ABC123", WebhookKey));
    }

    [Fact]
    public void MercadoPago_TamperedOrIncomplete_IsRejected()
    {
        var v1 = Sign("id:abc123;request-id:req-1;ts:1733650000;");
        Assert.False(WebhookSignatures.VerifyMercadoPago($"ts=1733650000,v1={v1}", "req-1", "outro-id", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago($"ts=1733650001,v1={v1}", "req-1", "abc123", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago($"ts=1733650000,v1={v1}", "req-2", "abc123", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago($"v1={v1}", "req-1", "abc123", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago($"sha256={v1}", "req-1", "abc123", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago(null, "req-1", "abc123", WebhookKey));
        Assert.False(WebhookSignatures.VerifyMercadoPago($"ts=1733650000,v1={v1}", "req-1", "abc123", "outro-segredo"));
    }

    private sealed class Env(string name) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Arah.Api";
        public string WebRootPath { get; set; } = string.Empty;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    [InlineData("Testing", false)]
    public void WithoutSecret_OnlyDevelopmentAccepts(string environment, bool accepted) =>
        Assert.Equal(accepted, WebhookSignatures.AllowWithoutSecret(new Env(environment)));

    [Theory]
    [InlineData("api/v1/webhooks/stripe", "Stripe-Signature", "t=1,v1=abc")]
    [InlineData("api/v1/webhooks/mercadopago", "x-signature", "ts=1,v1=abc")]
    public async Task Webhook_WithoutConfiguredSecret_IsRefused_OutsideDevelopment(string route, string header, string value)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = new StringContent("{\"type\":\"customer.subscription.deleted\",\"data\":{\"id\":\"sub_1\"}}", Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation(header, value);

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Invalid signature", await response.Content.ReadAsStringAsync());
    }
}
