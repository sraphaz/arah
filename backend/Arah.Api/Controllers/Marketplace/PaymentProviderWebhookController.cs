using Arah.Application.Interfaces;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Avisos do provedor de pagamento (<c>POST api/v1/webhooks/payments/{provider}</c>, ex.:
/// <c>/asaas</c>). O provedor confere a autenticidade; o corpo nunca decide sozinho: para cobrança
/// paga, o checkout é confirmado pelo <see cref="PaymentService"/>, que consulta o status no
/// provedor e é idempotente (avisos repetidos não pagam duas vezes).
/// </summary>
[ApiController]
[Route("api/v1/webhooks/payments")]
[Produces("application/json")]
[Tags("Webhooks")]
public sealed class PaymentProviderWebhookController : ControllerBase
{
    private const int MaxBodyBytes = 256 * 1024;

    private readonly IServiceProvider _services;
    private readonly ILogger<PaymentProviderWebhookController> _logger;

    public PaymentProviderWebhookController(IServiceProvider services, ILogger<PaymentProviderWebhookController> logger)
    {
        _services = services;
        _logger = logger;
    }

    [HttpPost("{provider}")]
    [RequestSizeLimit(MaxBodyBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Receive(string provider, CancellationToken cancellationToken)
    {
        var paymentProvider = _services.GetService<IPaymentProvider>();
        if (paymentProvider is null || !string.Equals(paymentProvider.Name, provider, StringComparison.OrdinalIgnoreCase))
        {
            return NotFound();
        }

        string body;
        using (var reader = new StreamReader(Request.Body))
        {
            body = await reader.ReadToEndAsync(cancellationToken);
        }

        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var hook = paymentProvider.ParseWebhook(headers, body);
        if (!hook.Authentic)
        {
            _logger.LogWarning("Payment webhook from {Provider} rejected: invalid token.", provider);
            return Unauthorized();
        }

        // Avisos que não são de cobrança paga (criada, vencida, transferência...) só são confirmados.
        if (hook.Status != ChargeStatus.Paid || hook.ProviderChargeId is null || hook.Reference is null)
        {
            return Ok(new { received = true });
        }

        var payments = _services.GetRequiredService<PaymentService>();
        var result = await payments.ConfirmPaymentAsync(hook.Reference.Value, hook.ProviderChargeId, cancellationToken);

        // Referência que não é um checkout: pode ser um agendamento do bem-estar (FASE51).
        if (result.IsFailure && result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true &&
            _services.GetService<Arah.Application.Services.Wellness.WellnessService>() is { } wellness)
        {
            var (found, error) = await wellness.ConfirmFromProviderAsync(hook.Reference.Value, hook.ProviderChargeId, cancellationToken);
            if (found)
            {
                if (error is not null && ShouldRetryWellness(error))
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);
                }

                if (error is not null)
                {
                    _logger.LogWarning("Payment webhook {EventId} for wellness booking {Reference} not applied: {Error}", hook.EventId, hook.Reference, error);
                }

                return Ok(new { received = true });
            }
        }
        if (result.IsFailure && ShouldRetry(result.Error))
        {
            // Provedor fora do ar na consulta: 503 faz o provedor reenviar o aviso depois.
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (result.IsFailure)
        {
            // Referência que não é um checkout (ou estado que não aceita mais pagamento): não adianta
            // o provedor repetir. Fica no log para conciliação.
            _logger.LogWarning(
                "Payment webhook {EventId} for {Reference} not applied: {Error}",
                hook.EventId, hook.Reference, result.Error);
        }

        return Ok(new { received = true });
    }

    /// <summary>
    /// Só não vale tentar de novo quando o aviso nunca vai poder ser aplicado (referência que não é um
    /// checkout, checkout em estado que não aceita pagamento, cobrança de outro checkout, ainda não
    /// aprovada). Qualquer outra falha — inclusive desconhecida — responde 503 e o provedor reenvia.
    /// </summary>
    /// <summary>
    /// Bem-estar: só não repete quando o aviso nunca vai valer (agendamento que não espera mais pagamento,
    /// cobrança de outra coisa, vagas esgotadas — já estornado). Provedor fora do ar: 503 e o provedor reenvia.
    /// </summary>
    public static bool ShouldRetryWellness(string error) =>
        !(error.StartsWith("This booking", StringComparison.OrdinalIgnoreCase) ||
          error.StartsWith("Payment does not belong", StringComparison.OrdinalIgnoreCase) ||
          error.StartsWith("Payment not approved", StringComparison.OrdinalIgnoreCase) ||
          error.StartsWith("The spots ran out", StringComparison.OrdinalIgnoreCase));

    public static bool ShouldRetry(string? error) =>
        error is null ||
        !(error.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
          error.StartsWith("Cannot confirm payment", StringComparison.OrdinalIgnoreCase) ||
          error == PaymentService.CanceledOrderRefunded ||
          error == PaymentService.CanceledOrderNotPaid ||
          error == PaymentService.OutOfStockRefunded ||
          error.StartsWith("Payment does not belong", StringComparison.OrdinalIgnoreCase) ||
          error.StartsWith("Payment not approved", StringComparison.OrdinalIgnoreCase));
}
