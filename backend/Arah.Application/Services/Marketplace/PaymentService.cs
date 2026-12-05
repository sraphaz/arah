using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Email;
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
    private readonly ICheckoutItemRepository? _checkoutItems;
    private readonly IStoreItemRepository? _storeItems;
    private readonly IStoreRepository? _stores;
    private readonly IUserRepository? _users;
    private readonly EmailQueueService? _emails;
    private readonly PublicLinks? _links;
    private readonly IResourceLock _locks;

    public PaymentService(
        ICheckoutRepository checkoutRepository,
        IPaymentGateway paymentGateway,
        SellerPayoutService sellerPayoutService,
        IUnitOfWork unitOfWork,
        Arah.Application.Services.Fiscal.MerchantFiscalGate? fiscalGate = null,
        IPaymentProvider? paymentProvider = null,
        ICheckoutItemRepository? checkoutItems = null,
        IStoreItemRepository? storeItems = null,
        IStoreRepository? stores = null,
        IUserRepository? users = null,
        EmailQueueService? emails = null,
        PublicLinks? links = null,
        IResourceLock? locks = null)
    {
        _locks = locks ?? NoResourceLock.Instance;
        _paymentProvider = paymentProvider;
        _checkoutItems = checkoutItems;
        _storeItems = storeItems;
        _stores = stores;
        _users = users;
        _emails = emails;
        _links = links;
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

        // A cobrança fica anotada no pedido (o estorno devolve o dinheiro nela), com transição condicional: um
        // pedido cancelado nesse meio-tempo não volta a esperar pagamento. Se essa cobrança ainda for paga, o
        // caminho de pedido cancelado devolve o dinheiro.
        if (!await _checkoutRepository.TryTransitionAsync(checkout.Id, new[] { CheckoutStatus.Created, CheckoutStatus.AwaitingPayment },
                CheckoutStatus.AwaitingPayment, gatewayResult.Value!.GatewayPaymentId, atUtc.UtcDateTime, cancellationToken))
        {
            return Result<PaymentInitiateResult>.Failure("This order was canceled.");
        }

        checkout.AttachGatewayPayment(gatewayResult.Value!.GatewayPaymentId, atUtc.UtcDateTime);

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
        // A confirmação inteira (status pago, livro-caixa e venda da loja) segura o pedido e a cobrança, as mesmas
        // chaves do estorno: um estorno nunca acontece entre o "pago" e a venda registrada para repasse, e dois
        // avisos da mesma cobrança não estornam duas vezes.
        await using var held = await _locks.AcquireAsync(
            new[] { ResourceLockKeys.Checkout(transactionId), ResourceLockKeys.Charge(gatewayPaymentId) }, cancellationToken);
        return await ConfirmLockedAsync(transactionId, gatewayPaymentId, cancellationToken);
    }

    private async Task<Result<PaymentConfirmResult>> ConfirmLockedAsync(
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

        // Baixa atômica das unidades antes de confirmar. Se alguma acabou (o pedido passou do tempo de reserva
        // e outra pessoa levou), o pedido é cancelado e o dinheiro volta a quem pagou.
        var lines = _checkoutItems is null
            ? (IReadOnlyList<CheckoutItem>)Array.Empty<CheckoutItem>()
            : await _checkoutItems.ListByCheckoutIdAsync(checkout.Id, cancellationToken);
        var taken = new List<CheckoutItem>();
        foreach (var line in lines)
        {
            if (_storeItems is null) break;
            if (!await _storeItems.TryTakeStockAsync(line.ItemId, line.Quantity, paidAt, cancellationToken))
            {
                await ReturnStockAsync(taken, cancellationToken);
                return await CancelForMissingStockAsync(checkout, gatewayPaymentId, cancellationToken);
            }

            taken.Add(line);
        }

        // Transição condicional: só vira pago se ninguém cancelou o pedido nesse meio-tempo. A cobrança
        // conferida é a que foi paga (também cobre pedidos pagos antes de a cobrança ser anotada).
        if (!await _checkoutRepository.TryTransitionAsync(checkout.Id, new[] { CheckoutStatus.Created, CheckoutStatus.AwaitingPayment },
                CheckoutStatus.Paid, gatewayPaymentId, paidAt, cancellationToken))
        {
            await ReturnStockAsync(taken, cancellationToken);
            var current = await _checkoutRepository.GetByIdAsync(checkout.Id, cancellationToken);
            if (current?.Status == CheckoutStatus.Canceled && _paymentProvider is not null)
            {
                // Cancelado enquanto o Pix era conferido: o dinheiro volta.
                return await RefundLatePaymentAsync(current, gatewayPaymentId, cancellationToken);
            }

            if (current?.Status == CheckoutStatus.Paid)
            {
                // Outra confirmação chegou primeiro: segue pelo caminho idempotente.
                return await ConfirmLockedAsync(checkout.Id, gatewayPaymentId, cancellationToken);
            }

            return Result<PaymentConfirmResult>.Failure($"Cannot confirm payment for transaction in status {current?.Status}.");
        }

        checkout.MarkAsPaid(paidAt);
        checkout.AttachGatewayPayment(gatewayPaymentId, paidAt);

        var payoutResult = await _sellerPayoutService.ProcessPaidCheckoutAsync(checkout.Id, cancellationToken);
        if (payoutResult.IsFailure)
        {
            // Não confirmou: as unidades voltam (o aviso do provedor tenta de novo).
            await ReturnStockAsync(taken, cancellationToken);
            return Result<PaymentConfirmResult>.Failure(payoutResult.Error ?? "Failed to process paid checkout.");
        }

        // Agora sim o pedido está confirmado: e-mail para quem comprou (pela fila; falha não desfaz o pagamento).
        await EnqueueOrderConfirmedAsync(checkout, lines, cancellationToken);

        return Result<PaymentConfirmResult>.Success(new PaymentConfirmResult(
            checkout.Id,
            checkout.Status,
            gatewayPaymentId,
            paidAt,
            AlreadyPaid: false));
    }

    /// <summary>Pagamento aprovado que não pôde ser atendido por falta de estoque.</summary>
    public const string OutOfStockRefunded = "Out of stock when the payment arrived; the order was canceled and the payment refunded.";

    private async Task ReturnStockAsync(IReadOnlyList<CheckoutItem> lines, CancellationToken cancellationToken)
    {
        if (_storeItems is null) return;
        var now = DateTime.UtcNow;
        foreach (var line in lines)
        {
            await _storeItems.ReturnStockAsync(line.ItemId, line.Quantity, now, cancellationToken);
        }
    }

    /// <summary>
    /// Cancela o pedido sem estoque e devolve o pagamento já aprovado. Se o provedor falhar no estorno, o
    /// aviso volta e cai no caminho de pedido cancelado (<see cref="RefundLatePaymentAsync"/>), que tenta de novo.
    /// </summary>
    private async Task<Result<PaymentConfirmResult>> CancelForMissingStockAsync(Checkout checkout, string gatewayPaymentId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        if (await _checkoutRepository.TryTransitionAsync(checkout.Id, new[] { CheckoutStatus.Created, CheckoutStatus.AwaitingPayment },
                CheckoutStatus.Canceled, gatewayPaymentId, now, cancellationToken))
        {
            checkout.SetStatus(CheckoutStatus.Canceled, now);
            checkout.AttachGatewayPayment(gatewayPaymentId, now);
        }

        if (_paymentProvider is null)
        {
            return Result<PaymentConfirmResult>.Failure(OutOfStockRefunded);
        }

        var refunded = await RefundLatePaymentAsync(checkout, gatewayPaymentId, cancellationToken);
        return refunded.Error == CanceledOrderRefunded ? Result<PaymentConfirmResult>.Failure(OutOfStockRefunded) : refunded;
    }

    private async Task EnqueueOrderConfirmedAsync(Checkout checkout, IReadOnlyList<CheckoutItem> lines, CancellationToken cancellationToken)
    {
        if (_emails is null || _users is null || _stores is null) return;
        try
        {
            var buyer = await _users.GetByIdAsync(checkout.BuyerUserId, cancellationToken);
            if (buyer is null || string.IsNullOrWhiteSpace(buyer.Email) || buyer.IsDeleted) return;
            var store = await _stores.GetByIdAsync(checkout.StoreId, cancellationToken);
            var links = _links ?? new PublicLinks(null);
            await _emails.EnqueueEmailAsync(
                new EmailMessage
                {
                    To = buyer.Email,
                    Subject = "Pedido Confirmado - Arah",
                    Body = string.Empty,
                    TemplateName = "marketplace-order",
                    TemplateData = new MarketplaceOrderEmailTemplateData
                    {
                        UserName = buyer.DisplayName,
                        BaseUrl = links.BaseUrl,
                        OrderId = checkout.Id,
                        Items = lines.Select(l => new OrderItem { Name = l.TitleSnapshot, Quantity = l.Quantity, UnitPrice = l.UnitPrice ?? 0 }).ToList(),
                        Total = checkout.TotalAmount ?? 0,
                        SellerName = store?.DisplayName ?? string.Empty,
                        OrderLink = links.For($"/orders/{checkout.Id}")
                    },
                    IsHtml = true
                },
                EmailQueuePriority.High,
                null,
                cancellationToken);
        }
        catch (Exception)
        {
            // E-mail é acessório: o pagamento já está confirmado.
        }
    }

    /// <summary>
    /// Pix pago depois de o pedido ser cancelado (ex.: a conta de quem vendia ou comprava foi excluída com a
    /// cobrança ainda aberta): o dinheiro volta para quem pagou. Se o provedor falhar, a mensagem pede que o
    /// aviso seja reenviado. Só roda dentro da confirmação, que já segura o pedido e a cobrança: dois avisos ao
    /// mesmo tempo esperam um pelo outro e o segundo relê a cobrança já estornada.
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
