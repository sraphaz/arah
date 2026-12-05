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
    private readonly ICheckoutItemRepository? _checkoutItems;
    private readonly IStoreItemRepository? _storeItems;
    private readonly IStoreRepository? _stores;
    private readonly IUserRepository? _users;
    private readonly EmailQueueService? _emails;
    private readonly PublicLinks? _links;

    public PaymentService(
        ICheckoutRepository checkoutRepository,
        IPaymentGateway paymentGateway,
        SellerPayoutService sellerPayoutService,
        IUnitOfWork unitOfWork,
        Arah.Application.Services.Fiscal.MerchantFiscalGate? fiscalGate = null,
        ICheckoutItemRepository? checkoutItems = null,
        IStoreItemRepository? storeItems = null,
        IStoreRepository? stores = null,
        IUserRepository? users = null,
        EmailQueueService? emails = null,
        PublicLinks? links = null)
    {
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

        // Baixa do estoque das unidades vendidas, no mesmo commit do pagamento (feito pelo repasse abaixo).
        var lines = _checkoutItems is null
            ? (IReadOnlyList<CheckoutItem>)Array.Empty<CheckoutItem>()
            : await _checkoutItems.ListByCheckoutIdAsync(checkout.Id, cancellationToken);
        await MoveStockAsync(lines, take: true, paidAt, cancellationToken);

        var payoutResult = await _sellerPayoutService.ProcessPaidCheckoutAsync(checkout.Id, cancellationToken);
        if (payoutResult.IsFailure)
        {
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

    /// <summary>Baixa (venda paga) ou devolve (estorno) as unidades dos itens com estoque controlado.</summary>
    private async Task MoveStockAsync(IReadOnlyList<CheckoutItem> lines, bool take, DateTime atUtc, CancellationToken cancellationToken)
    {
        if (_storeItems is null) return;
        foreach (var line in lines)
        {
            var item = await _storeItems.GetByIdAsync(line.ItemId, cancellationToken);
            if (item?.StockQuantity is null) continue;
            if (take) item.TakeStock(line.Quantity, atUtc);
            else item.ReturnStock(line.Quantity, atUtc);
            await _storeItems.UpdateAsync(item, cancellationToken);
        }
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
}
