using Arah.Application.Common;
using Arah.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Chaves que os serviços mandam no <c>metadata</c> do gateway.</summary>
public static class PaymentMetadata
{
    /// <summary>Id do usuário que paga (o adaptador busca nome e CPF).</summary>
    public const string PayerUserId = "payerUserId";

    /// <summary>Texto que aparece para quem paga no comprovante do provedor.</summary>
    public const string Description = "description";

    /// <summary>
    /// Conta do recebedor no provedor (id da subconta) para dividir a cobrança: a parte dele vai direto
    /// para essa conta. Usado pelo bem-estar (o profissional recebe o valor menos a taxa).
    /// </summary>
    public const string SplitRecipientAccountId = "splitRecipientAccountId";

    /// <summary>Quanto (centavos) vai para <see cref="SplitRecipientAccountId"/>.</summary>
    public const string SplitFixedCents = "splitFixedCents";
}

/// <summary>
/// Liga o fluxo de pagamento que já existe (<see cref="IPaymentGateway"/>, usado pelo checkout do
/// mercado) a qualquer <see cref="IPaymentProvider"/>. O serviço continua igual; quem muda é o
/// provedor registrado na configuração.
/// </summary>
public sealed class ProviderPaymentGateway : IPaymentGateway
{
    /// <summary>Prazo da cobrança: o Pix vale até o fim de amanhã.</summary>
    private const int DueInDays = 1;

    private readonly IPaymentProvider _provider;
    private readonly IUserRepository _users;

    public ProviderPaymentGateway(IPaymentProvider provider, IUserRepository users)
    {
        _provider = provider;
        _users = users;
    }

    public async Task<OperationResult<PaymentIntentResult>> CreatePaymentIntentAsync(
        Guid checkoutId,
        long amountInCents,
        string currency,
        PaymentMethod method,
        Dictionary<string, string>? metadata,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(currency, "BRL", StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult<PaymentIntentResult>.Failure("Only BRL is supported.");
        }

        if (metadata is null || !metadata.TryGetValue(PaymentMetadata.PayerUserId, out var payerText) ||
            !Guid.TryParse(payerText, out var payerId))
        {
            return OperationResult<PaymentIntentResult>.Failure("Payer is required.");
        }

        var user = await _users.GetByIdAsync(payerId, cancellationToken);
        if (user is null)
        {
            return OperationResult<PaymentIntentResult>.Failure("Payer not found.");
        }

        if (string.IsNullOrWhiteSpace(user.Cpf))
        {
            // O provedor exige CPF/CNPJ de quem paga; o app pede para completar o cadastro.
            return OperationResult<PaymentIntentResult>.Failure("Add your CPF to your profile to pay.");
        }

        var request = new ChargeRequest(
            checkoutId,
            amountInCents,
            method == PaymentMethod.Pix ? ChargeMethod.Pix : ChargeMethod.Card,
            new ChargePayer(user.Id, user.DisplayName, user.Email, user.Cpf),
            metadata.GetValueOrDefault(PaymentMetadata.Description) ?? "Pagamento no Arah",
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(DueInDays),
            SplitsFrom(metadata));
        var charge = await _provider.CreateChargeAsync(request, cancellationToken);
        if (charge.IsFailure)
        {
            return OperationResult<PaymentIntentResult>.Failure(charge.Error ?? "Payment provider failed.");
        }

        var c = charge.Value!;
        return OperationResult<PaymentIntentResult>.Success(new PaymentIntentResult(
            c.ProviderChargeId, ToIntentStatus(c.Status), method, c.PixCopyPaste, DateTime.UtcNow, c.PaymentUrl, c.PixQrCodePngBase64));
    }

    public async Task<OperationResult<PaymentStatusResult>> GetPaymentStatusAsync(string gatewayPaymentId, CancellationToken cancellationToken)
    {
        var charge = await _provider.GetChargeAsync(gatewayPaymentId, cancellationToken);
        if (charge.IsFailure)
        {
            return OperationResult<PaymentStatusResult>.Failure(charge.Error ?? "Payment provider failed.");
        }

        var c = charge.Value!;
        return OperationResult<PaymentStatusResult>.Success(new PaymentStatusResult(
            c.ProviderChargeId, ToIntentStatus(c.Status), c.FailureReason, c.PaidAtUtc, c.Reference));
    }

    /// <summary>Divisão pedida no metadata (conta do recebedor e valor fixo), ou nenhuma.</summary>
    public static IReadOnlyList<ChargeSplit> SplitsFrom(IReadOnlyDictionary<string, string> metadata) =>
        metadata.TryGetValue(PaymentMetadata.SplitRecipientAccountId, out var account) && !string.IsNullOrWhiteSpace(account) &&
        metadata.TryGetValue(PaymentMetadata.SplitFixedCents, out var centsText) && long.TryParse(centsText, out var cents) && cents > 0
            ? new[] { new ChargeSplit(account.Trim(), cents, null) }
            : Array.Empty<ChargeSplit>();

    /// <summary>Estornado e contestado não contam como aprovado: o checkout não é confirmado.</summary>
    public static PaymentIntentStatus ToIntentStatus(ChargeStatus status) => status switch
    {
        ChargeStatus.Paid => PaymentIntentStatus.Approved,
        ChargeStatus.Failed => PaymentIntentStatus.Rejected,
        ChargeStatus.Cancelled or ChargeStatus.Refunded => PaymentIntentStatus.Canceled,
        ChargeStatus.Disputed => PaymentIntentStatus.Rejected,
        _ => PaymentIntentStatus.Pending
    };
}
