using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

public sealed record TransactionRefundResult(
    Guid TransactionId,
    CheckoutStatus Status,
    string Currency,
    decimal ReversedGrossAmount,
    decimal ReversedFeeAmount,
    decimal ReversedNetToSeller,
    IReadOnlyList<FeeSplitLine> ReversedSplit,
    Guid FeeSplitRuleId,
    DateTimeOffset RefundedAtUtc);

/// <summary>
/// Estorno FASE55 (AC-55-6): devolve o dinheiro ao comprador no provedor de pagamento e reverte fee e
/// splits proporcionalmente no ledger (DOD-06). Idempotente: um checkout só pode ser estornado uma vez.
/// O dinheiro volta primeiro; se o provedor recusar, nada muda e a loja pode tentar de novo. Se o
/// estorno no provedor já aconteceu (tentativa anterior que caiu antes do ledger), só o ledger é feito.
/// </summary>
public sealed class RefundService
{
    private readonly ICheckoutRepository _checkoutRepository;
    private readonly IFeeSplitRuleRepository _feeSplitRules;
    private readonly SellerPayoutService _sellerPayoutService;
    private readonly IPaymentProvider? _paymentProvider;
    private readonly IResourceLock _locks;
    private readonly ICheckoutItemRepository? _checkoutItems;
    private readonly IStoreItemRepository? _storeItems;
    private readonly MarketFeeLayers? _feeLayers;

    /// <summary>Mensagem quando o provedor não devolveu o dinheiro: nada mudou, dá para tentar de novo.</summary>
    public const string ProviderRefundFailed = "The payment provider did not refund the buyer. Nothing changed; try again.";

    public RefundService(
        ICheckoutRepository checkoutRepository,
        IFeeSplitRuleRepository feeSplitRules,
        SellerPayoutService sellerPayoutService,
        IPaymentProvider? paymentProvider = null,
        ICheckoutItemRepository? checkoutItems = null,
        IStoreItemRepository? storeItems = null,
        IResourceLock? locks = null,
        MarketFeeLayers? feeLayers = null)
    {
        _feeLayers = feeLayers;
        _locks = locks ?? NoResourceLock.Instance;
        _checkoutItems = checkoutItems;
        _storeItems = storeItems;

        _checkoutRepository = checkoutRepository;
        _feeSplitRules = feeSplitRules;
        _sellerPayoutService = sellerPayoutService;
        _paymentProvider = paymentProvider;
    }

    public async Task<Result<TransactionRefundResult>> RefundAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        // Um estorno por pedido e por cobrança de cada vez, e nunca junto com o repasse desse pedido (o repasse
        // trava o mesmo pedido): tudo abaixo é relido dentro da trava.
        var keys = new List<string> { ResourceLockKeys.Checkout(transactionId) };
        if ((await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken))?.GatewayPaymentId is { } chargeKey)
        {
            keys.Add(ResourceLockKeys.Charge(chargeKey));
        }

        await using var held = await _locks.AcquireAsync(keys, cancellationToken);
        return await RefundLockedAsync(transactionId, cancellationToken);
    }

    private async Task<Result<TransactionRefundResult>> RefundLockedAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var checkout = await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is null)
        {
            return Result<TransactionRefundResult>.Failure("Transaction not found.");
        }

        if (checkout.Status == CheckoutStatus.Refunded)
        {
            return Result<TransactionRefundResult>.Failure("Transaction is already refunded.");
        }

        if (checkout.Status != CheckoutStatus.Paid)
        {
            return Result<TransactionRefundResult>.Failure("Only paid transactions can be refunded.");
        }

        if (checkout.ItemsSubtotalAmount is null || checkout.PlatformFeeAmount is null)
        {
            return Result<TransactionRefundResult>.Failure("Checkout amounts are not finalized.");
        }

        // A divisão é a que valia quando o pedido foi pago (a curadoria pode ter mudado depois: nunca retroage);
        // sem regra naquela hora, a vigente agora.
        var atUtc = DateTimeOffset.UtcNow;
        var layeredPlatformPercent = await TransactionQuoteService.LayeredPlatformPercentAsync(_feeLayers, checkout, cancellationToken);
        var rule = layeredPlatformPercent is not null ? null : await _feeSplitRules.GetActiveAsync(
                checkout.TerritoryId,
                TransactionQuoteService.DefaultRevenueType,
                new DateTimeOffset(DateTime.SpecifyKind(checkout.UpdatedAtUtc, DateTimeKind.Utc)),
                cancellationToken)
            ?? await _feeSplitRules.GetActiveAsync(
                checkout.TerritoryId,
                TransactionQuoteService.DefaultRevenueType,
                atUtc,
                cancellationToken);

        if (rule is null && layeredPlatformPercent is null)
        {
            return Result<TransactionRefundResult>.Failure("No active fee split rule for territory.");
        }

        // O repasse para quem vendeu não pode ter saído (nem estar saindo): conferido antes de mover dinheiro.
        var refundable = await _sellerPayoutService.CheckRefundableAsync(transactionId, cancellationToken);
        if (refundable.IsFailure)
        {
            return Result<TransactionRefundResult>.Failure(refundable.Error ?? "Refund not allowed.");
        }

        // Primeiro o dinheiro volta para quem comprou. Sem provedor configurado (pagamento simulado) não há
        // cobrança real a estornar.
        if (_paymentProvider is not null && checkout.GatewayPaymentId is { } chargeId)
        {
            var charge = await _paymentProvider.GetChargeAsync(chargeId, cancellationToken);
            if (charge.IsFailure)
            {
                return Result<TransactionRefundResult>.Failure(ProviderRefundFailed);
            }

            if (charge.Value!.Status != ChargeStatus.Refunded)
            {
                var refund = await _paymentProvider.RefundAsync(chargeId, null, $"Estorno do pedido {checkout.Id.ToString()[..8]}", cancellationToken);
                if (refund.IsFailure)
                {
                    return Result<TransactionRefundResult>.Failure(ProviderRefundFailed);
                }
            }
        }

        // ReversePaidCheckoutAsync reverte o ledger E marca o checkout como Refunded no
        // mesmo commit (atomicidade/idempotência) — este serviço não persiste status por conta própria.
        var ledgerResult = await _sellerPayoutService.ReversePaidCheckoutAsync(transactionId, cancellationToken);
        if (ledgerResult.IsFailure)
        {
            return Result<TransactionRefundResult>.Failure(ledgerResult.Error ?? "Ledger reversal failed.");
        }

        // As unidades vendidas voltam ao estoque dos itens que controlam quantidade.
        await ReturnStockAsync(transactionId, cancellationToken);

        var gross = checkout.ItemsSubtotalAmount.Value;
        var fee = checkout.PlatformFeeAmount.Value;
        var net = FeeSplitCalculator.RoundBankers(gross - fee);
        var reversedSplit = FeeSplitCalculator.Reverse(layeredPlatformPercent is { } platformPercent
            ? FeeSplitCalculator.BuildLayered(fee, gross, platformPercent)
            : FeeSplitCalculator.Build(fee, rule!));

        return Result<TransactionRefundResult>.Success(new TransactionRefundResult(
            checkout.Id,
            CheckoutStatus.Refunded,
            checkout.Currency,
            -gross,
            -fee,
            -net,
            reversedSplit,
            rule?.Id ?? Guid.Empty,
            atUtc));
    }

    /// <summary>
    /// Devolve as unidades com incremento atômico, depois de o estorno estar gravado. Se o processo cair entre
    /// os dois, o estoque fica abaixo do real (nunca acima): a loja não vende o que não tem e corrige a
    /// quantidade pelo app.
    /// </summary>
    private async Task ReturnStockAsync(Guid checkoutId, CancellationToken cancellationToken)
    {
        if (_checkoutItems is null || _storeItems is null) return;
        var now = DateTime.UtcNow;
        foreach (var line in await _checkoutItems.ListByCheckoutIdAsync(checkoutId, cancellationToken))
        {
            await _storeItems.ReturnStockAsync(line.ItemId, line.Quantity, now, cancellationToken);
        }
    }
}
