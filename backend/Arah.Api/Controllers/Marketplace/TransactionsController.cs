using Arah.Api.Contracts.Transactions;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Modules.Marketplace.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/transactions")]
[Produces("application/json")]
[Tags("Transactions — FASE55")]
public sealed class TransactionsController : ControllerBase
{
    private readonly TransactionQuoteService _quotes;
    private readonly RefundService _refunds;
    private readonly PaymentService _payments;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly ICheckoutRepository _checkouts;
    private readonly IStoreRepository _stores;
    private readonly AccessEvaluator _access;
    private readonly SellerPayoutService _sellerPayouts;

    public TransactionsController(
        TransactionQuoteService quotes,
        RefundService refunds,
        PaymentService payments,
        CurrentUserAccessor currentUserAccessor,
        ICheckoutRepository checkouts,
        IStoreRepository stores,
        AccessEvaluator access,
        SellerPayoutService sellerPayouts)
    {
        _quotes = quotes;
        _refunds = refunds;
        _payments = payments;
        _currentUserAccessor = currentUserAccessor;
        _checkouts = checkouts;
        _stores = stores;
        _access = access;
        _sellerPayouts = sellerPayouts;
    }

    /// <summary>Quem pode agir sobre o pedido.</summary>
    [Flags]
    private enum Party
    {
        Buyer = 1,
        Seller = 2
    }

    /// <summary>
    /// Toda rota exige login. O pedido só aparece para quem comprou, para a loja que vendeu (conforme a
    /// rota) ou para o administrador do sistema; para os demais ele "não existe" (404, sem revelar nada).
    /// </summary>
    private async Task<ActionResult?> GuardAsync(Guid transactionId, Party allowed, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        var userId = user.User.Id;
        var checkout = await _checkouts.GetByIdAsync(transactionId, cancellationToken);
        if (checkout is not null)
        {
            if (allowed.HasFlag(Party.Buyer) && checkout.BuyerUserId == userId)
            {
                return null;
            }

            if (allowed.HasFlag(Party.Seller) &&
                (await _stores.GetByIdAsync(checkout.StoreId, cancellationToken))?.OwnerUserId == userId)
            {
                return null;
            }
        }

        if (await _access.HasSystemPermissionAsync(userId, SystemPermissionType.SystemAdmin, cancellationToken))
        {
            return null;
        }

        return NotFound(new { error = "Transaction not found." });
    }

    [HttpPost("{transactionId:guid}/quote")]
    [ProducesResponseType(typeof(TransactionQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionQuoteResponse>> Quote(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        if (await GuardAsync(transactionId, Party.Buyer | Party.Seller, cancellationToken) is { } denied)
        {
            return denied;
        }

        var result = await _quotes.QuoteAsync(transactionId, cancellationToken);
        if (result.IsFailure)
        {
            var message = result.Error ?? "Quote failed.";
            return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? NotFound(new { error = message })
                : BadRequest(new { error = message });
        }

        return Ok(ToQuoteResponse(result.Value!));
    }

    [HttpGet("{transactionId:guid}/receipt")]
    [ProducesResponseType(typeof(TransactionReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionReceiptResponse>> Receipt(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        if (await GuardAsync(transactionId, Party.Buyer | Party.Seller, cancellationToken) is { } denied)
        {
            return denied;
        }

        var result = await _quotes.GetReceiptAsync(transactionId, cancellationToken);
        if (result.IsFailure)
        {
            var message = result.Error ?? "Receipt unavailable.";
            return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? NotFound(new { error = message })
                : BadRequest(new { error = message });
        }

        var receipt = result.Value!;
        return Ok(new TransactionReceiptResponse(
            receipt.TransactionId,
            receipt.Status.ToString(),
            receipt.Currency,
            receipt.GrossAmount,
            receipt.FeeAmount,
            receipt.NetToSeller,
            receipt.Split.Select(s => new FeeSplitLineResponse(s.Recipient, s.Amount)).ToList(),
            receipt.FeeSplitRuleId,
            receipt.QuotedAtUtc,
            receipt.PaidAtUtc));
    }

    [HttpPost("{transactionId:guid}/refund")]
    [ProducesResponseType(typeof(TransactionRefundResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionRefundResponse>> Refund(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        if (await GuardAsync(transactionId, Party.Seller, cancellationToken) is { } denied)
        {
            return denied;
        }

        var result = await _refunds.RefundAsync(transactionId, cancellationToken);
        if (result.IsFailure)
        {
            var message = result.Error ?? "Refund failed.";
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(new { error = message });
            }

            if (message == RefundService.ProviderRefundFailed)
            {
                return StatusCode(StatusCodes.Status502BadGateway, new { error = message });
            }

            return message.Contains("already refunded", StringComparison.OrdinalIgnoreCase)
                ? Conflict(new { error = message })
                : BadRequest(new { error = message });
        }

        var refund = result.Value!;
        return Ok(new TransactionRefundResponse(
            refund.TransactionId,
            refund.Status.ToString(),
            refund.Currency,
            refund.ReversedGrossAmount,
            refund.ReversedFeeAmount,
            refund.ReversedNetToSeller,
            refund.ReversedSplit.Select(s => new FeeSplitLineResponse(s.Recipient, s.Amount)).ToList(),
            refund.FeeSplitRuleId,
            refund.RefundedAtUtc));
    }

    [HttpPost("{transactionId:guid}/pay")]
    [ProducesResponseType(typeof(TransactionPayResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionPayResponse>> Pay(
        Guid transactionId,
        [FromBody] TransactionPayRequest? request,
        CancellationToken cancellationToken)
    {
        if (await GuardAsync(transactionId, Party.Buyer, cancellationToken) is { } denied)
        {
            return denied;
        }

        var method = ParsePaymentMethod(request?.Method);
        var result = await _payments.InitiatePaymentAsync(transactionId, method, cancellationToken);
        if (result.IsFailure)
        {
            var message = result.Error ?? "Payment initiation failed.";
            return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? NotFound(new { error = message })
                : BadRequest(new { error = message });
        }

        var payment = result.Value!;
        return Ok(new TransactionPayResponse(
            payment.TransactionId,
            payment.Status.ToString(),
            payment.GatewayPaymentId,
            payment.Method.ToString().ToLowerInvariant(),
            payment.PixCopyPasteCode,
            payment.InitiatedAtUtc,
            payment.PaymentUrl,
            payment.PixQrCodePngBase64));
    }

    [HttpPost("{transactionId:guid}/confirm-payment")]
    [ProducesResponseType(typeof(TransactionConfirmPaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionConfirmPaymentResponse>> ConfirmPayment(
        Guid transactionId,
        [FromBody] TransactionConfirmPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (await GuardAsync(transactionId, Party.Buyer, cancellationToken) is { } denied)
        {
            return denied;
        }

        if (string.IsNullOrWhiteSpace(request.GatewayPaymentId))
        {
            return BadRequest(new { error = "GatewayPaymentId is required." });
        }

        var result = await _payments.ConfirmPaymentAsync(
            transactionId,
            request.GatewayPaymentId,
            cancellationToken);

        if (result.IsFailure)
        {
            var message = result.Error ?? "Payment confirmation failed.";
            return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? NotFound(new { error = message })
                : BadRequest(new { error = message });
        }

        var confirm = result.Value!;
        return Ok(new TransactionConfirmPaymentResponse(
            confirm.TransactionId,
            confirm.Status.ToString(),
            confirm.GatewayPaymentId,
            confirm.PaidAtUtc,
            confirm.AlreadyPaid));
    }

    /// <summary>
    /// Quem comprou confirma que recebeu o pedido: a venda fica confirmada e entra no próximo repasse sem
    /// esperar o prazo de reclamação. Só o comprador; repetir não muda nada. 409 se o pedido não foi pago.
    /// </summary>
    [HttpPost("{transactionId:guid}/confirm-received")]
    [ProducesResponseType(typeof(TransactionConfirmReceivedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionConfirmReceivedResponse>> ConfirmReceived(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        var outcome = await _sellerPayouts.ConfirmReceivedAsync(transactionId, user.User.Id, cancellationToken);
        return outcome switch
        {
            ConfirmReceivedOutcome.NotFound => NotFound(new { error = "Transaction not found." }),
            ConfirmReceivedOutcome.NotPaid => Conflict(new { error = "Transaction is not paid." }),
            _ => Ok(new TransactionConfirmReceivedResponse(transactionId, outcome == ConfirmReceivedOutcome.Released))
        };
    }

    private static PaymentMethod ParsePaymentMethod(string? method) =>
        method?.Trim().ToLowerInvariant() switch
        {
            "stripe" => PaymentMethod.Stripe,
            _ => PaymentMethod.Pix
        };

    private static TransactionQuoteResponse ToQuoteResponse(TransactionQuoteResult quote) =>
        new(
            quote.TransactionId,
            quote.TerritoryId,
            quote.StoreId,
            quote.Currency,
            quote.GrossAmount,
            quote.FeeAmount,
            quote.NetToSeller,
            quote.Split.Select(s => new FeeSplitLineResponse(s.Recipient, s.Amount)).ToList(),
            quote.FeeSplitRuleId,
            quote.QuotedAtUtc);
}
