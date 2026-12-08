using Arah.Application.Services;
using Arah.Api.Security;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/webhooks/mercadopago")]
[Produces("application/json")]
[Tags("Webhooks")]
public sealed class MercadoPagoWebhookController : ControllerBase
{
    private readonly MercadoPagoWebhookService _webhookService;
    private readonly ILogger<MercadoPagoWebhookController> _logger;
    private readonly IConfiguration _configuration;

    public MercadoPagoWebhookController(
        MercadoPagoWebhookService webhookService,
        ILogger<MercadoPagoWebhookController> logger,
        IConfiguration configuration)
    {
        _webhookService = webhookService;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Recebe webhooks do Mercado Pago para eventos de assinaturas.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> HandleWebhook(
        CancellationToken cancellationToken)
    {
        try
        {
            // Ler o body do request
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(cancellationToken);

            // Validar assinatura do Mercado Pago
            var mercadoPagoSignature = Request.Headers["X-Signature"].FirstOrDefault() ??
                                       Request.Headers["x-signature"].FirstOrDefault();
            var mercadoPagoRequestId = Request.Headers["X-Request-Id"].FirstOrDefault() ??
                                       Request.Headers["x-request-id"].FirstOrDefault();

            if (!ValidateMercadoPagoSignature(body, mercadoPagoSignature, mercadoPagoRequestId))
            {
                _logger.LogWarning("Invalid Mercado Pago webhook signature");
                return BadRequest("Invalid signature");
            }
            
            _logger.LogInformation("Received Mercado Pago webhook");

            // Parse do JSON do evento
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // Mercado Pago envia eventos de diferentes formas
            // Pode ser um objeto direto ou dentro de "data"
            var eventData = root;
            string? eventType = null;

            // Tentar extrair tipo do evento
            if (root.TryGetProperty("type", out var typeProp))
            {
                eventType = typeProp.GetString();
            }
            else if (root.TryGetProperty("action", out var actionProp))
            {
                eventType = actionProp.GetString();
            }
            else if (root.TryGetProperty("data", out var dataProp))
            {
                eventData = dataProp;
                if (dataProp.TryGetProperty("type", out var dataTypeProp))
                {
                    eventType = dataTypeProp.GetString();
                }
            }

            if (string.IsNullOrEmpty(eventType))
            {
                _logger.LogWarning("Mercado Pago webhook received without event type");
                return BadRequest("Event type is required");
            }

            // Processar evento
            var result = await _webhookService.ProcessEventAsync(
                eventType,
                eventData,
                cancellationToken);

            if (result.IsFailure)
            {
                _logger.LogError("Error processing Mercado Pago webhook: {Error}", result.Error);
                return BadRequest(new { error = result.Error });
            }

            return Ok(new { received = true, eventType });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling Mercado Pago webhook");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Valida a assinatura do webhook do Mercado Pago.
    /// O Mercado Pago usa HMAC-SHA256 com o formato: sha256=hash
    /// </summary>
    private bool ValidateMercadoPagoSignature(string payload, string? signature, string? requestId)
    {
        if (string.IsNullOrEmpty(signature))
        {
            _logger.LogWarning("Mercado Pago webhook signature header is missing");
            return false;
        }

        var webhookSecret = _configuration["MercadoPago:WebhookSecret"];
        if (string.IsNullOrEmpty(webhookSecret))
        {
            // Sem segredo, só em desenvolvimento (fora dele, e até sem variável de ambiente, recusa).
            if (WebhookSignatures.AllowWithoutSecret(HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>()))
            {
                _logger.LogWarning("Mercado Pago webhook secret not configured. Skipping validation in development.");
                return true;
            }

            _logger.LogError("Mercado Pago webhook secret not configured outside development");
            return false;
        }

        // data.id vem na query (?data.id=...) ou, se não, no corpo.
        var dataId = Request.Query["data.id"].FirstOrDefault();
        if (string.IsNullOrEmpty(dataId))
        {
            try
            {
                using var doc = JsonDocument.Parse(payload);
                if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("id", out var id))
                    dataId = id.ValueKind == JsonValueKind.String ? id.GetString() : id.ToString();
            }
            catch (JsonException)
            {
                return false;
            }
        }

        if (!WebhookSignatures.VerifyMercadoPago(signature, requestId, dataId, webhookSecret))
        {
            _logger.LogWarning("Mercado Pago signature mismatch");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Comparação segura contra timing attacks.
    /// </summary>
    private static bool TimingSafeEquals(string left, string right)
    {
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        var result = 0;
        for (var i = 0; i < left.Length; i++)
        {
            result |= left[i] ^ right[i];
        }

        return result == 0;
    }
}
