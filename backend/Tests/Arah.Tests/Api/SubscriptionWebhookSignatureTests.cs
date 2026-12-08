using System.Net;
using System.Security.Cryptography;
using System.Text;
using Arah.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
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

    [Fact]
    public void MercadoPago_OldSignatures_AreNotFresh()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_733_650_000);
        Assert.True(WebhookSignatures.IsFreshMercadoPago("ts=1733650000,v1=x", now));
        Assert.True(WebhookSignatures.IsFreshMercadoPago("ts=1733650000000,v1=x", now)); // milissegundos
        Assert.False(WebhookSignatures.IsFreshMercadoPago("ts=1733649000,v1=x", now));
        Assert.False(WebhookSignatures.IsFreshMercadoPago("v1=x", now));
    }

    private static HttpRequestMessage MercadoPagoRequest(string dataId, string requestId, long ts, string body)
    {
        var v1 = Sign($"id:{dataId.ToLowerInvariant()};request-id:{requestId};ts:{ts};");
        var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/webhooks/mercadopago?data.id={dataId}")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("x-signature", $"ts={ts},v1={v1}");
        request.Headers.TryAddWithoutValidation("x-request-id", requestId);
        return request;
    }

    [Fact]
    public async Task MercadoPago_SignedNotification_CannotCarryAnotherId_NorBeReplayed_NorBeOld()
    {
        using var baseFactory = new ApiFactory();
        using var factory = baseFactory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
            c.AddInMemoryCollection(new Dictionary<string, string?> { ["MercadoPago:WebhookSecret"] = WebhookKey })));
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Corpo trocado para outra assinatura, com a assinatura de uma notificação real.
        var swapped = await client.SendAsync(MercadoPagoRequest("sub_a", "req-1", now,
            "{\"type\":\"subscription.updated\",\"id\":\"sub_b\",\"status\":\"cancelled\"}"));
        Assert.Equal(HttpStatusCode.BadRequest, swapped.StatusCode);
        Assert.Contains("Invalid signature", await swapped.Content.ReadAsStringAsync());

        // Mesmo id: passa a assinatura (a assinatura local não existe aqui, então o serviço recusa por outro motivo).
        var update = "{\"type\":\"subscription.updated\",\"id\":\"sub_a\",\"status\":\"cancelled\"}";
        var first = await client.SendAsync(MercadoPagoRequest("sub_a", "req-2", now, update));
        Assert.DoesNotContain("Invalid signature", await first.Content.ReadAsStringAsync());

        // Notificação processada (evento que o serviço só registra) não vale de novo.
        var body = "{\"type\":\"test.ping\",\"id\":\"sub_a\"}";
        var processed = await client.SendAsync(MercadoPagoRequest("sub_a", "req-4", now, body));
        Assert.Equal(HttpStatusCode.OK, processed.StatusCode);

        // A mesma notificação de novo: ignorada.
        var replay = await client.SendAsync(MercadoPagoRequest("sub_a", "req-4", now, body));
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Contains("duplicate", await replay.Content.ReadAsStringAsync());

        // Notificação antiga (fora da janela de 5 min): recusada.
        var old = await client.SendAsync(MercadoPagoRequest("sub_a", "req-3", now - 3600, body));
        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);
        Assert.Contains("Invalid signature", await old.Content.ReadAsStringAsync());
    }
}
