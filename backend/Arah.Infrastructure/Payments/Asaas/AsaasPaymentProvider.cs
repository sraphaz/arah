using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Common;
using Arah.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arah.Infrastructure.Payments.Asaas;

/// <summary>
/// <see cref="IPaymentProvider"/> do Asaas (API v3). Tudo que é do Asaas (formato JSON, status,
/// cliente, QR Pix, cabeçalho do webhook) fica aqui dentro; o resto do Arah só vê os tipos neutros.
/// </summary>
public sealed class AsaasPaymentProvider : IPaymentProvider
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly AsaasOptions _options;
    private readonly ILogger<AsaasPaymentProvider> _logger;

    public AsaasPaymentProvider(HttpClient http, IOptions<AsaasOptions> options, ILogger<AsaasPaymentProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public string Name => "asaas";

    public async Task<OperationResult<ProviderCharge>> CreateChargeAsync(ChargeRequest request, CancellationToken cancellationToken)
    {
        if (request.AmountCents <= 0)
        {
            return OperationResult<ProviderCharge>.Failure("Amount must be positive.");
        }

        var customer = await EnsureCustomerAsync(request.Payer, cancellationToken);
        if (customer.IsFailure)
        {
            return OperationResult<ProviderCharge>.Failure(customer.Error!);
        }

        // Repetir o pagamento (ex.: o QR falhou depois de a cobrança ser criada) reaproveita a cobrança
        // em aberto da mesma referência em vez de criar outra.
        var billingType = request.Method == ChargeMethod.Pix ? "PIX" : "CREDIT_CARD";
        var open = await SendAsync<AsaasList<AsaasPayment>>(
            HttpMethod.Get, $"payments?externalReference={Uri.EscapeDataString(request.Reference.ToString())}&status=PENDING&limit=10", null, cancellationToken);
        if (open.IsFailure)
        {
            return OperationResult<ProviderCharge>.Failure(open.Error!);
        }

        var reusable = open.Value!.Data?.FirstOrDefault(p =>
            !p.Deleted && p.BillingType == billingType && p.Value == Reais(request.AmountCents));
        if (reusable is not null)
        {
            return await WithPixAsync(reusable, request.Method, cancellationToken);
        }

        var body = new AsaasPaymentRequest(
            customer.Value!,
            billingType,
            Reais(request.AmountCents),
            request.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Truncate(request.Description, 500),
            request.Reference.ToString(),
            request.Splits.Count == 0
                ? null
                : request.Splits.Select(s => new AsaasSplit(
                    s.RecipientAccountId,
                    s.FixedCents is { } cents ? Reais(cents) : null,
                    s.Percent)).ToList());
        var created = await SendAsync<AsaasPayment>(HttpMethod.Post, "payments", body, cancellationToken);
        if (created.IsFailure)
        {
            return OperationResult<ProviderCharge>.Failure(created.Error!);
        }

        // Dois pedidos ao mesmo tempo podem ter criado uma cobrança cada. Sem trava entre instâncias,
        // todos convergem: relistam as cobranças em aberto da referência, escolhem a mais antiga (mesma
        // ordem em qualquer instância) e cada um apaga só a que ele mesmo criou, se não for a escolhida.
        var chosen = await ConvergeAsync(request.Reference, billingType, request.AmountCents, created.Value!, cancellationToken);
        return await WithPixAsync(chosen, request.Method, cancellationToken);
    }

    private async Task<AsaasPayment> ConvergeAsync(
        Guid reference,
        string billingType,
        long amountCents,
        AsaasPayment created,
        CancellationToken cancellationToken)
    {
        var open = await SendAsync<AsaasList<AsaasPayment>>(
            HttpMethod.Get, $"payments?externalReference={Uri.EscapeDataString(reference.ToString())}&status=PENDING&limit=10", null, cancellationToken);
        var chosen = open.IsSuccess
            ? open.Value!.Data?
                .Where(p => !p.Deleted && p.BillingType == billingType && p.Value == Reais(amountCents))
                .OrderBy(p => p.DateCreated, StringComparer.Ordinal)
                .ThenBy(p => p.Id, StringComparer.Ordinal)
                .FirstOrDefault()
            : null;
        if (chosen is null || chosen.Id == created.Id)
        {
            return created;
        }

        var deleted = await SendAsync<AsaasDeleted>(HttpMethod.Delete, $"payments/{Uri.EscapeDataString(created.Id)}", null, cancellationToken);
        if (deleted.IsFailure)
        {
            // Não conseguiu apagar a duplicada: fica a que criou, para não deixar quem paga sem cobrança.
            _logger.LogWarning("Asaas duplicate charge {ChargeId} for {Reference} not deleted: {Error}", created.Id, reference, deleted.Error);
            return created;
        }

        return chosen;
    }

    private async Task<OperationResult<ProviderCharge>> WithPixAsync(AsaasPayment payment, ChargeMethod method, CancellationToken cancellationToken)
    {
        if (method != ChargeMethod.Pix)
        {
            return OperationResult<ProviderCharge>.Success(ToCharge(payment, null, null));
        }

        var qr = await SendAsync<AsaasPixQrCode>(HttpMethod.Get, $"payments/{Uri.EscapeDataString(payment.Id)}/pixQrCode", null, cancellationToken);
        return qr.IsFailure
            ? OperationResult<ProviderCharge>.Failure(qr.Error!)
            : OperationResult<ProviderCharge>.Success(ToCharge(payment, qr.Value!.Payload, qr.Value.EncodedImage));
    }

    public async Task<OperationResult<ProviderCharge>> GetChargeAsync(string providerChargeId, CancellationToken cancellationToken)
    {
        var payment = await SendAsync<AsaasPayment>(HttpMethod.Get, $"payments/{Uri.EscapeDataString(providerChargeId)}", null, cancellationToken);
        return payment.IsFailure
            ? OperationResult<ProviderCharge>.Failure(payment.Error!)
            : OperationResult<ProviderCharge>.Success(ToCharge(payment.Value!, null, null));
    }

    public async Task<OperationResult<ProviderCharge>> RefundAsync(string providerChargeId, long? amountCents, string? reason, CancellationToken cancellationToken)
    {
        var body = new AsaasRefundRequest(amountCents is { } cents ? Reais(cents) : null, reason is null ? null : Truncate(reason, 500));
        var payment = await SendAsync<AsaasPayment>(HttpMethod.Post, $"payments/{Uri.EscapeDataString(providerChargeId)}/refund", body, cancellationToken);
        return payment.IsFailure
            ? OperationResult<ProviderCharge>.Failure(payment.Error!)
            : OperationResult<ProviderCharge>.Success(ToCharge(payment.Value!, null, null));
    }

    public PaymentWebhookEvent ParseWebhook(IReadOnlyDictionary<string, string> headers, string body)
    {
        var token = headers.FirstOrDefault(h => string.Equals(h.Key, "asaas-access-token", StringComparison.OrdinalIgnoreCase)).Value;
        if (string.IsNullOrEmpty(_options.WebhookToken) || token is null || !SameSecret(token, _options.WebhookToken))
        {
            return PaymentWebhookEvent.Rejected;
        }

        AsaasWebhook? hook;
        try
        {
            hook = JsonSerializer.Deserialize<AsaasWebhook>(body, Json);
        }
        catch (JsonException)
        {
            return new PaymentWebhookEvent(true, null, null, null, null, null);
        }

        if (hook?.Payment is null)
        {
            return new PaymentWebhookEvent(true, hook?.Id, hook?.Event, null, null, null);
        }

        var status = hook.Event == "PAYMENT_DELETED" ? ChargeStatus.Cancelled : MapStatus(hook.Payment.Status, hook.Payment.Deleted);
        return new PaymentWebhookEvent(true, hook.Id, hook.Event, hook.Payment.Id, ParseReference(hook.Payment.ExternalReference), status);
    }

    /// <summary>Status do Asaas → status do Arah.</summary>
    public static ChargeStatus MapStatus(string? status, bool deleted = false)
    {
        if (deleted)
        {
            return ChargeStatus.Cancelled;
        }

        return status switch
        {
            "RECEIVED" or "CONFIRMED" or "RECEIVED_IN_CASH" => ChargeStatus.Paid,
            "REFUNDED" or "REFUND_REQUESTED" or "REFUND_IN_PROGRESS" => ChargeStatus.Refunded,
            "CHARGEBACK_REQUESTED" or "CHARGEBACK_DISPUTE" or "AWAITING_CHARGEBACK_REVERSAL" => ChargeStatus.Disputed,
            "DELETED" => ChargeStatus.Cancelled,
            "REFUSED" or "FAILED" => ChargeStatus.Failed,
            // PENDING, OVERDUE, AWAITING_RISK_ANALYSIS, DUNNING_*: ainda não pago.
            _ => ChargeStatus.Pending
        };
    }

    /// <summary>Acha o cliente pelo id do usuário (externalReference) ou cria.</summary>
    private async Task<OperationResult<string>> EnsureCustomerAsync(ChargePayer payer, CancellationToken cancellationToken)
    {
        var reference = payer.UserId.ToString();
        var found = await SendAsync<AsaasList<AsaasCustomer>>(
            HttpMethod.Get, $"customers?externalReference={Uri.EscapeDataString(reference)}&limit=1", null, cancellationToken);
        if (found.IsFailure)
        {
            return OperationResult<string>.Failure(found.Error!);
        }

        var existing = found.Value!.Data?.FirstOrDefault();
        if (existing is not null)
        {
            return OperationResult<string>.Success(existing.Id);
        }

        var digits = new string((payer.CpfCnpj ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length is not (11 or 14))
        {
            return OperationResult<string>.Failure("Payer CPF/CNPJ is required.");
        }

        var created = await SendAsync<AsaasCustomer>(
            HttpMethod.Post,
            "customers",
            new AsaasCustomerRequest(Truncate(payer.Name, 100), digits, payer.Email, reference, NotificationDisabled: true),
            cancellationToken);
        return created.IsFailure ? OperationResult<string>.Failure(created.Error!) : OperationResult<string>.Success(created.Value!.Id);
    }

    private async Task<OperationResult<T>> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return OperationResult<T>.Failure("Payment provider is not configured.");
        }

        using var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation("access_token", _options.ApiKey);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Asaas {Method} {Path} failed", method, path.Split('?')[0]);
            return OperationResult<T>.Failure(PaymentProviderErrors.Unavailable);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
                return value is null ? OperationResult<T>.Failure("Empty response from payment provider.") : OperationResult<T>.Success(value);
            }

            var error = await ReadErrorAsync(response, cancellationToken);
            if ((int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning("Asaas {Method} {Path} returned {Status}: {Error}", method, path.Split('?')[0], (int)response.StatusCode, error);
                return OperationResult<T>.Failure(PaymentProviderErrors.Unavailable);
            }

            _logger.LogWarning("Asaas {Method} {Path} returned {Status}: {Error}", method, path.Split('?')[0], (int)response.StatusCode, error);
            return OperationResult<T>.Failure(response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Payment provider rejected the credentials.",
                HttpStatusCode.NotFound => "Payment not found.",
                _ => error ?? "Payment provider failed."
            });
        }
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var errors = await response.Content.ReadFromJsonAsync<AsaasErrors>(Json, cancellationToken);
            return errors?.Errors?.FirstOrDefault()?.Description;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static ProviderCharge ToCharge(AsaasPayment p, string? pixPayload, string? pixImage)
    {
        var paidOn = p.ClientPaymentDate ?? p.PaymentDate ?? p.ConfirmedDate;
        DateTime? paidAt = paidOn is not null && DateTime.TryParse(paidOn, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed)
            ? parsed
            : null;
        var status = MapStatus(p.Status, p.Deleted);
        return new ProviderCharge(
            p.Id,
            ParseReference(p.ExternalReference),
            status,
            (long)Math.Round(p.Value * 100m, MidpointRounding.AwayFromZero),
            pixPayload,
            pixImage,
            p.InvoiceUrl,
            status == ChargeStatus.Paid ? paidAt ?? DateTime.UtcNow : null,
            status == ChargeStatus.Failed ? p.Status : null);
    }

    private static Guid? ParseReference(string? text) => Guid.TryParse(text, out var id) ? id : null;

    private static decimal Reais(long cents) => decimal.Divide(cents, 100m);

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];

    private static bool SameSecret(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}

internal sealed record AsaasCustomerRequest(string Name, string CpfCnpj, string? Email, string ExternalReference, bool NotificationDisabled);

internal sealed record AsaasCustomer(string Id);

internal sealed record AsaasList<T>(List<T>? Data);

internal sealed record AsaasSplit(string WalletId, decimal? FixedValue, decimal? PercentualValue);

internal sealed record AsaasPaymentRequest(
    string Customer,
    string BillingType,
    decimal Value,
    string DueDate,
    string Description,
    string ExternalReference,
    List<AsaasSplit>? Split);

internal sealed record AsaasRefundRequest(decimal? Value, string? Description);

internal sealed record AsaasPayment(
    string Id,
    string? Status,
    decimal Value,
    string? ExternalReference,
    string? InvoiceUrl,
    string? BillingType,
    string? DateCreated,
    string? PaymentDate,
    string? ClientPaymentDate,
    string? ConfirmedDate,
    bool Deleted = false);

internal sealed record AsaasDeleted(bool Deleted, string? Id);

internal sealed record AsaasPixQrCode(string? EncodedImage, string? Payload, string? ExpirationDate);

internal sealed record AsaasWebhook(string? Id, string? Event, AsaasPayment? Payment);

internal sealed record AsaasErrors(List<AsaasError>? Errors);

internal sealed record AsaasError(string? Code, string? Description);
