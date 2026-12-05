using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

public sealed record PaymentInitiateResult(
    Guid TransactionId,
    CheckoutStatus Status,
    string GatewayPaymentId,
    PaymentMethod Method,
    string? PixCopyPasteCode,
    DateTimeOffset InitiatedAtUtc,
    string? PaymentUrl = null,
    string? PixQrCodePngBase64 = null);

public sealed record PaymentConfirmResult(
    Guid TransactionId,
    CheckoutStatus Status,
    string GatewayPaymentId,
    DateTime PaidAtUtc,
    bool AlreadyPaid);

/// <summary>
/// Transição de pagamento Checkout → Paid (DOD-05). Após confirmar, delega ledger a
/// <see cref="SellerPayoutService.ProcessPaidCheckoutAsync"/>.
/// </summary>
public sealed class PaymentService
{
    private readonly ICheckoutRepository _checkoutRepository;
    private readonly IPaymentGateway _paymentGateway;
    private readonly SellerPayoutService _sellerPayoutService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly Arah.Application.Services.Fiscal.MerchantFiscalGate? _fiscalGate;
    private readonly IPaymentProvider? _paymentProvider;

    /// <summary>Pagamento que chegou para um pedido já cancelado e foi devolvido a quem pagou.</summary>
    public const string CanceledOrderRefunded = "The order was canceled; the payment was refunded.";

    /// <summary>Pedido cancelado cuja cobrança não está paga: nada a devolver (se for paga depois, o aviso volta).</summary>
    public const string CanceledOrderNotPaid = "The order was canceled; its charge is not paid, so there is nothing to refund.";

    public PaymentService(
        ICheckoutRepository checkoutRepository,
        IPaymentGateway paymentGateway,
        SellerPayoutService sellerPayoutService,
        IUnitOfWork unitOfWork,
        Arah.Application.Services.Fiscal.MerchantFiscalGate? fiscalGate = null,
        IPaymentProvider? paymentProvider = null)
    {
        _paymentProvider = paymentProvider;
        _fiscalGate = fiscalGate;
        _checkoutRepository = checkoutRepository;
        _paymentGateway = paymentGateway;
        _sellerPayoutService = sellerPayoutService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PaymentInitiateResult>> InitiatePaymentAsync(
        Guid transactionId,
        PaymentMethod method,
        CancellationToken cancellationToken)
    {
        var checkout = await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is null)
        {
            return Result<PaymentInitiateResult>.Failure("Transaction not found.");
        }

        if (checkout.Status == CheckoutStatus.Paid)
        {
            return Result<PaymentInitiateResult>.Failure("Transaction is already paid.");
        }

        if (checkout.Status == CheckoutStatus.Refunded || checkout.Status == CheckoutStatus.Canceled)
        {
            return Result<PaymentInitiateResult>.Failure($"Cannot pay transaction in status {checkout.Status}.");
        }

        if (checkout.TotalAmount is null)
        {
            return Result<PaymentInitiateResult>.Failure("Checkout amounts are not finalized.");
        }

        // FASE62.a: pedido criado antes (do pacote fiscal, ou de a loja voltar para a conferência)
        // não é cobrado enquanto a loja não tiver o cadastro fiscal aprovado.
        if (_fiscalGate is not null &&
            await _fiscalGate.GetBlockReasonAsync(checkout.StoreId, checkout.TerritoryId, cancellationToken) is { } fiscalBlock)
        {
            return Result<PaymentInitiateResult>.Failure(fiscalBlock);
        }

        var atUtc = DateTimeOffset.UtcNow;

        if (checkout.Status == CheckoutStatus.Created)
        {
            checkout.MarkAsAwaitingPayment(atUtc.UtcDateTime);
        }

        var amountInCents = (long)(checkout.TotalAmount.Value * 100);
        var gatewayResult = await _paymentGateway.CreatePaymentIntentAsync(
            checkout.Id,
            amountInCents,
            checkout.Currency,
            method,
            new Dictionary<string, string>
            {
                { "checkoutId", checkout.Id.ToString() },
                // Quem paga: provedores reais pedem nome e CPF/CNPJ.
                { PaymentMetadata.PayerUserId, checkout.BuyerUserId.ToString() },
                { PaymentMetadata.Description, $"Pedido {checkout.Id.ToString()[..8]} no Arah" }
            },
            cancellationToken);

        if (gatewayResult.IsFailure)
        {
            return Result<PaymentInitiateResult>.Failure(gatewayResult.Error ?? "Payment initiation failed.");
        }

        // A cobrança fica anotada no pedido: o estorno devolve o dinheiro nela.
        checkout.AttachGatewayPayment(gatewayResult.Value!.GatewayPaymentId, atUtc.UtcDateTime);
        await _checkoutRepository.UpdateAsync(checkout, cancellationToken);
        // Persiste a transição para AwaitingPayment (necessário no Postgres, que só grava no commit).
        await _unitOfWork.CommitAsync(cancellationToken);

        var intent = gatewayResult.Value!;
        return Result<PaymentInitiateResult>.Success(new PaymentInitiateResult(
            checkout.Id,
            checkout.Status,
            intent.GatewayPaymentId,
            intent.Method,
            intent.PixCopyPasteCode,
            atUtc,
            intent.PaymentUrl,
            intent.PixQrCodePngBase64));
    }

    public async Task<Result<PaymentConfirmResult>> ConfirmPaymentAsync(
        Guid transactionId,
        string gatewayPaymentId,
        CancellationToken cancellationToken)
    {
        var checkout = await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is null)
        {
            return Result<PaymentConfirmResult>.Failure("Transaction not found.");
        }

        if (checkout.Status == CheckoutStatus.Paid)
        {
            // Idempotente e auto-recuperável: garante que o ledger existe mesmo que um
            // processamento anterior tenha falhado após marcar o checkout como Paid.
            var healResult = await _sellerPayoutService.ProcessPaidCheckoutAsync(checkout.Id, cancellationToken);
            if (healResult.IsFailure)
            {
                return Result<PaymentConfirmResult>.Failure(healResult.Error ?? "Failed to process paid checkout.");
            }

            return Result<PaymentConfirmResult>.Success(new PaymentConfirmResult(
                checkout.Id,
                checkout.Status,
                gatewayPaymentId,
                checkout.UpdatedAtUtc,
                AlreadyPaid: true));
        }

        if (checkout.Status == CheckoutStatus.Canceled && _paymentProvider is not null)
        {
            return await RefundLatePaymentAsync(checkout, gatewayPaymentId, cancellationToken);
        }

        if (checkout.Status is not (CheckoutStatus.Created or CheckoutStatus.AwaitingPayment))
        {
            return Result<PaymentConfirmResult>.Failure(
                $"Cannot confirm payment for transaction in status {checkout.Status}.");
        }

        var statusResult = await _paymentGateway.GetPaymentStatusAsync(gatewayPaymentId, cancellationToken);
        if (statusResult.IsFailure)
        {
            return Result<PaymentConfirmResult>.Failure(statusResult.Error ?? "Payment status unavailable.");
        }

        // Impede que um pagamento aprovado de outra transação (ou sem referência) confirme este checkout.
        if (statusResult.Value!.CheckoutId != transactionId)
        {
            return Result<PaymentConfirmResult>.Failure(
                "Payment does not belong to this transaction.");
        }

        if (statusResult.Value.Status != PaymentIntentStatus.Approved)
        {
            return Result<PaymentConfirmResult>.Failure(
                $"Payment not approved. Gateway status: {statusResult.Value.Status}.");
        }

        var paidAt = statusResult.Value.ApprovedAtUtc ?? DateTime.UtcNow;
        checkout.MarkAsPaid(paidAt);
        // A cobrança conferida é a que foi paga (também cobre pedidos pagos antes de a cobrança ser anotada).
        checkout.AttachGatewayPayment(gatewayPaymentId, paidAt);
        await _checkoutRepository.UpdateAsync(checkout, cancellationToken);

        var payoutResult = await _sellerPayoutService.ProcessPaidCheckoutAsync(checkout.Id, cancellationToken);
        if (payoutResult.IsFailure)
        {
            return Result<PaymentConfirmResult>.Failure(payoutResult.Error ?? "Failed to process paid checkout.");
        }

        return Result<PaymentConfirmResult>.Success(new PaymentConfirmResult(
            checkout.Id,
            checkout.Status,
            gatewayPaymentId,
            paidAt,
            AlreadyPaid: false));
    }

    /// <summary>
    /// Pix pago depois de o pedido ser cancelado (ex.: a conta de quem vendia ou comprava foi excluída com a
    /// cobrança ainda aberta): o dinheiro volta para quem pagou. Se o provedor falhar, a mensagem pede que o
    /// aviso seja reenviado.
    /// </summary>
    private async Task<Result<PaymentConfirmResult>> RefundLatePaymentAsync(Checkout checkout, string gatewayPaymentId, CancellationToken cancellationToken)
    {
        var charge = await _paymentProvider!.GetChargeAsync(gatewayPaymentId, cancellationToken);
        if (charge.IsFailure)
        {
            return Result<PaymentConfirmResult>.Failure(PaymentProviderErrors.Unavailable);
        }

        if (charge.Value!.Reference != checkout.Id)
        {
            return Result<PaymentConfirmResult>.Failure("Payment does not belong to this transaction.");
        }

        switch (charge.Value.Status)
        {
            case ChargeStatus.Refunded:
                return Result<PaymentConfirmResult>.Failure(CanceledOrderRefunded);
            case ChargeStatus.Paid:
                // A cobrança é relida antes: um aviso repetido depois do estorno cai em Refunded acima e não
                // estorna de novo.
                var refund = await _paymentProvider.RefundAsync(gatewayPaymentId, null, $"Pedido {checkout.Id.ToString()[..8]} cancelado", cancellationToken);
                return Result<PaymentConfirmResult>.Failure(refund.IsFailure ? PaymentProviderErrors.Unavailable : CanceledOrderRefunded);
            default:
                return Result<PaymentConfirmResult>.Failure(CanceledOrderNotPaid);
        }
    }
}
