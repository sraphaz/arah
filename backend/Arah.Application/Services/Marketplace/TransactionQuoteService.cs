using Arah.Application.Common;
using Arah.Domain.Financial;
using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

public sealed record FeeSplitLine(string Recipient, decimal Amount);

public sealed record TransactionQuoteResult(
    Guid TransactionId,
    Guid TerritoryId,
    Guid StoreId,
    string Currency,
    decimal GrossAmount,
    decimal FeeAmount,
    decimal NetToSeller,
    IReadOnlyList<FeeSplitLine> Split,
    Guid FeeSplitRuleId,
    DateTimeOffset QuotedAtUtc);

public sealed record TransactionReceiptResult(
    Guid TransactionId,
    CheckoutStatus Status,
    string Currency,
    decimal GrossAmount,
    decimal FeeAmount,
    decimal NetToSeller,
    IReadOnlyList<FeeSplitLine> Split,
    Guid FeeSplitRuleId,
    DateTimeOffset QuotedAtUtc,
    DateTime? PaidAtUtc);

/// <summary>
/// Quote e receipt FASE55 — checkout.Id como transactionId na v1.
/// </summary>
public sealed class TransactionQuoteService
{
    public const string DefaultRevenueType = "marketplace";

    private readonly ICheckoutRepository _checkoutRepository;
    private readonly IFeeSplitRuleRepository _feeSplitRules;

    private readonly ISellerTransactionRepository? _sellerTransactions;
    private readonly MarketFeeLayers? _feeLayers;

    public TransactionQuoteService(
        ICheckoutRepository checkoutRepository,
        IFeeSplitRuleRepository feeSplitRules,
        ISellerTransactionRepository? sellerTransactions = null,
        MarketFeeLayers? feeLayers = null)
    {
        _feeLayers = feeLayers;
        _checkoutRepository = checkoutRepository;
        _feeSplitRules = feeSplitRules;
        _sellerTransactions = sellerTransactions;
    }

    public async Task<Result<TransactionQuoteResult>> QuoteAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var checkout = await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is null)
        {
            return Result<TransactionQuoteResult>.Failure("Transaction not found.");
        }

        if (checkout.ItemsSubtotalAmount is null || checkout.PlatformFeeAmount is null || checkout.TotalAmount is null)
        {
            return Result<TransactionQuoteResult>.Failure("Checkout amounts are not finalized.");
        }

        var gross = checkout.ItemsSubtotalAmount.Value;
        var fee = checkout.PlatformFeeAmount.Value;
        var net = FeeSplitCalculator.RoundBankers(gross - fee);

        // Pedido do modelo de duas camadas (FASE66): plataforma vigente quando o pedido nasceu, resto ao fundo.
        if (await LayeredPlatformPercentAsync(_feeLayers, checkout, cancellationToken) is { } platformPercent)
        {
            return Result<TransactionQuoteResult>.Success(new TransactionQuoteResult(
                checkout.Id, checkout.TerritoryId, checkout.StoreId, checkout.Currency, gross, fee, net,
                FeeSplitCalculator.BuildLayered(fee, gross, platformPercent), Guid.Empty, DateTimeOffset.UtcNow));
        }

        // Pedido pago (ou estornado): a divisão é a da hora do pagamento, como no estorno e no consolidado
        // (a curadoria pode ter mudado depois; nunca retroage). Pedido ainda aberto: a divisão de agora.
        var atUtc = DateTimeOffset.UtcNow;
        FeeSplitRule? rule = null;
        if (checkout.Status is CheckoutStatus.Paid or CheckoutStatus.Refunded)
        {
            // Hora do pagamento: a venda registrada no pagamento não muda depois (o UpdatedAt do pedido muda
            // no estorno). Sem a venda, o UpdatedAt (que no pedido pago é a hora do pagamento).
            var paidAt = checkout.UpdatedAtUtc;
            if (_sellerTransactions is not null &&
                await _sellerTransactions.GetByCheckoutIdAsync(checkout.Id, cancellationToken) is { } sale)
            {
                paidAt = sale.CreatedAtUtc;
            }

            rule = await _feeSplitRules.GetActiveAsync(
                checkout.TerritoryId,
                DefaultRevenueType,
                new DateTimeOffset(DateTime.SpecifyKind(paidAt, DateTimeKind.Utc)),
                cancellationToken);
        }

        rule ??= await _feeSplitRules.GetActiveAsync(
            checkout.TerritoryId,
            DefaultRevenueType,
            atUtc,
            cancellationToken);

        if (rule is null)
        {
            return Result<TransactionQuoteResult>.Failure("No active fee split rule for territory.");
        }

        var split = FeeSplitCalculator.Build(fee, rule);

        return Result<TransactionQuoteResult>.Success(new TransactionQuoteResult(
            checkout.Id,
            checkout.TerritoryId,
            checkout.StoreId,
            checkout.Currency,
            gross,
            fee,
            net,
            split,
            rule.Id,
            atUtc));
    }

    /// <summary>
    /// Percentual da plataforma se o pedido nasceu no modelo de duas camadas; nulo para pedidos antigos (divisão
    /// por regra). Compartilhado com estorno e consolidado.
    /// </summary>
    internal static async Task<decimal?> LayeredPlatformPercentAsync(
        MarketFeeLayers? layers,
        Checkout checkout,
        CancellationToken cancellationToken) =>
        layers is null
            ? null
            : await layers.PlatformPercentAtAsync(
                new DateTimeOffset(DateTime.SpecifyKind(checkout.CreatedAtUtc, DateTimeKind.Utc)), cancellationToken);

    public async Task<Result<TransactionReceiptResult>> GetReceiptAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var quoteResult = await QuoteAsync(transactionId, cancellationToken);
        if (quoteResult.IsFailure)
        {
            return Result<TransactionReceiptResult>.Failure(quoteResult.Error ?? "Quote failed.");
        }

        var checkout = await _checkoutRepository.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is null)
        {
            return Result<TransactionReceiptResult>.Failure("Transaction not found.");
        }

        if (checkout.Status != CheckoutStatus.Paid)
        {
            return Result<TransactionReceiptResult>.Failure("Receipt is available only for paid transactions.");
        }

        var quote = quoteResult.Value!;
        return Result<TransactionReceiptResult>.Success(new TransactionReceiptResult(
            quote.TransactionId,
            checkout.Status,
            quote.Currency,
            quote.GrossAmount,
            quote.FeeAmount,
            quote.NetToSeller,
            quote.Split,
            quote.FeeSplitRuleId,
            quote.QuotedAtUtc,
            checkout.UpdatedAtUtc));
    }

}
