using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Financial;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Locks;
using Arah.Infrastructure.Payments;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// DOD-06 — estorno persiste reversão append-only no ledger.
/// </summary>
public sealed class RefundLedgerIntegrationTests
{
    [Fact]
    public async Task RefundAsync_ReturnsTheMoneyThroughTheProvider_AndChangesNothingWhenItRefuses()
    {
        var provider = new Mock<IPaymentProvider>();
        ProviderCharge Charge(string id, ChargeStatus status) => new(id, null, status, 11000, null, null, null, DateTime.UtcNow, null);
        var (refundService, checkout, gatewayPaymentId, ledgerRepo) = await PaidCheckoutAsync(provider.Object);
        Assert.Equal(gatewayPaymentId, checkout.GatewayPaymentId);

        provider.Setup(p => p.GetChargeAsync(gatewayPaymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Success(Charge(gatewayPaymentId, ChargeStatus.Paid)));
        provider.Setup(p => p.RefundAsync(gatewayPaymentId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Failure(PaymentProviderErrors.Unavailable));

        // O provedor recusou: nada muda (pedido pago, sem reversão no ledger), dá para tentar de novo.
        var refused = await refundService.RefundAsync(checkout.Id, CancellationToken.None);
        Assert.True(refused.IsFailure);
        Assert.Equal(RefundService.ProviderRefundFailed, refused.Error);
        Assert.DoesNotContain(await ledgerRepo.GetByRelatedEntityIdAsync(checkout.Id, "Checkout", CancellationToken.None),
            t => t.Type == TransactionType.Refund);

        provider.Setup(p => p.RefundAsync(gatewayPaymentId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Success(Charge(gatewayPaymentId, ChargeStatus.Refunded)));
        var refunded = await refundService.RefundAsync(checkout.Id, CancellationToken.None);
        Assert.True(refunded.IsSuccess, refunded.Error);
        Assert.Equal(CheckoutStatus.Refunded, refunded.Value!.Status);
        provider.Verify(p => p.RefundAsync(gatewayPaymentId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task RefundAsync_WhenTheProviderAlreadyRefunded_OnlyReversesTheLedger()
    {
        var provider = new Mock<IPaymentProvider>();
        var (refundService, checkout, gatewayPaymentId, _) = await PaidCheckoutAsync(provider.Object);
        provider.Setup(p => p.GetChargeAsync(gatewayPaymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Success(
                new ProviderCharge(gatewayPaymentId, null, ChargeStatus.Refunded, 11000, null, null, null, DateTime.UtcNow, null)));

        var refunded = await refundService.RefundAsync(checkout.Id, CancellationToken.None);

        Assert.True(refunded.IsSuccess, refunded.Error);
        provider.Verify(p => p.RefundAsync(It.IsAny<string>(), It.IsAny<long?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefundAsync_AfterThePayoutStarted_MovesNoMoney()
    {
        var provider = new Mock<IPaymentProvider>();
        var (refundService, checkout, _, _, sellerTransactions) = await PaidCheckoutWithSalesAsync(provider.Object);
        var sale = (await sellerTransactions.GetByCheckoutIdAsync(checkout.Id, CancellationToken.None))!;
        sale.MarkAsReadyForPayout();
        sale.StartPayout("payout_1");
        await sellerTransactions.UpdateAsync(sale, CancellationToken.None);

        var refused = await refundService.RefundAsync(checkout.Id, CancellationToken.None);

        Assert.True(refused.IsFailure);
        Assert.Contains("payout is processing", refused.Error);
        provider.Verify(p => p.GetChargeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        provider.Verify(p => p.RefundAsync(It.IsAny<string>(), It.IsAny<long?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefundAsync_TwoRequestsAtOnce_ReturnTheMoneyOnlyOnce()
    {
        var provider = new Mock<IPaymentProvider>();
        var (refundService, checkout, gatewayPaymentId, _, _) = await PaidCheckoutWithSalesAsync(provider.Object, new InMemoryResourceLock());
        var status = ChargeStatus.Paid;
        var refunds = 0;
        provider.Setup(p => p.GetChargeAsync(gatewayPaymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<ProviderCharge>.Success(
                new ProviderCharge(gatewayPaymentId, null, status, 11000, null, null, null, DateTime.UtcNow, null)));
        provider.Setup(p => p.RefundAsync(gatewayPaymentId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                Interlocked.Increment(ref refunds);
                await Task.Delay(50);
                status = ChargeStatus.Refunded;
                return OperationResult<ProviderCharge>.Success(
                    new ProviderCharge(gatewayPaymentId, null, ChargeStatus.Refunded, 11000, null, null, null, DateTime.UtcNow, null));
            });

        var both = await Task.WhenAll(
            Task.Run(() => refundService.RefundAsync(checkout.Id, CancellationToken.None)),
            Task.Run(() => refundService.RefundAsync(checkout.Id, CancellationToken.None)));

        Assert.Single(both, r => r.IsSuccess);
        Assert.Single(both, r => r.Error == "Transaction is already refunded.");
        Assert.Equal(1, refunds);
    }

    private static async Task<(RefundService Refunds, Checkout Checkout, string GatewayPaymentId, InMemoryFinancialTransactionRepository Ledger)>
        PaidCheckoutAsync(IPaymentProvider provider)
    {
        var (refunds, checkout, gatewayPaymentId, ledger, _) = await PaidCheckoutWithSalesAsync(provider);
        return (refunds, checkout, gatewayPaymentId, ledger);
    }

    /// <summary>Pedido pago pelo gateway simulado; o estorno usa o provedor dado.</summary>
    private static async Task<(RefundService Refunds, Checkout Checkout, string GatewayPaymentId, InMemoryFinancialTransactionRepository Ledger,
        InMemorySellerTransactionRepository Sales)> PaidCheckoutWithSalesAsync(IPaymentProvider provider, IResourceLock? locks = null)
    {
        var dataStore = new InMemoryDataStore();
        var sales = new InMemorySellerTransactionRepository(dataStore);
        var checkoutRepository = new InMemoryCheckoutRepository(dataStore);
        var storeRepository = new InMemoryStoreRepository(dataStore);
        var ledger = new InMemoryFinancialTransactionRepository(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var paymentGateway = new MockPaymentGateway();
        var sellerPayoutService = new SellerPayoutService(
            checkoutRepository, storeRepository, sales, new InMemorySellerBalanceRepository(dataStore),
            ledger, new InMemoryTransactionStatusHistoryRepository(dataStore), new InMemoryPlatformRevenueTransactionRepository(dataStore),
            new InMemoryPlatformFinancialBalanceRepository(dataStore), new InMemoryPlatformExpenseTransactionRepository(dataStore),
            new InMemoryTerritoryPayoutConfigRepository(dataStore), new Mock<IPayoutGateway>().Object, new InMemoryAuditLogger(dataStore), unitOfWork);
        var paymentService = new PaymentService(checkoutRepository, paymentGateway, sellerPayoutService, unitOfWork);
        var refundService = new RefundService(checkoutRepository, new InMemoryFeeSplitRuleRepository(dataStore), sellerPayoutService, provider, locks: locks);
        var store = new Store(Guid.NewGuid(), TestIds.Territory1, TestIds.ResidentUser, "Refund Provider Store", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        await storeRepository.AddAsync(store, CancellationToken.None);
        var checkout = new Checkout(Guid.NewGuid(), TestIds.Territory1, Guid.NewGuid(), store.Id, CheckoutStatus.Created, "BRL",
            100m, 10m, 110m, DateTime.UtcNow, DateTime.UtcNow);
        await checkoutRepository.AddAsync(checkout, CancellationToken.None);
        var initiate = await paymentService.InitiatePaymentAsync(checkout.Id, PaymentMethod.Pix, CancellationToken.None);
        paymentGateway.SimulatePaymentApproved(initiate.Value!.GatewayPaymentId);
        await paymentService.ConfirmPaymentAsync(checkout.Id, initiate.Value.GatewayPaymentId, CancellationToken.None);
        var stored = (await checkoutRepository.GetByIdAsync(checkout.Id, CancellationToken.None))!;
        return (refundService, stored, initiate.Value.GatewayPaymentId, ledger, sales);
    }

    [Fact]
    public async Task RefundAsync_AfterPaidCheckout_CreatesRefundFinancialTransactions()
    {
        var dataStore = new InMemoryDataStore();
        var checkoutRepository = new InMemoryCheckoutRepository(dataStore);
        var storeRepository = new InMemoryStoreRepository(dataStore);
        var sellerTransactionRepository = new InMemorySellerTransactionRepository(dataStore);
        var sellerBalanceRepository = new InMemorySellerBalanceRepository(dataStore);
        var financialTransactionRepository = new InMemoryFinancialTransactionRepository(dataStore);
        var transactionStatusHistoryRepository = new InMemoryTransactionStatusHistoryRepository(dataStore);
        var platformRevenueTransactionRepository = new InMemoryPlatformRevenueTransactionRepository(dataStore);
        var platformFinancialBalanceRepository = new InMemoryPlatformFinancialBalanceRepository(dataStore);
        var platformExpenseTransactionRepository = new InMemoryPlatformExpenseTransactionRepository(dataStore);
        var payoutConfigRepository = new InMemoryTerritoryPayoutConfigRepository(dataStore);
        var feeSplitRules = new InMemoryFeeSplitRuleRepository(dataStore);
        var payoutGatewayMock = new Mock<IPayoutGateway>();
        var auditLogger = new InMemoryAuditLogger(dataStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var paymentGateway = new MockPaymentGateway();

        var sellerPayoutService = new SellerPayoutService(
            checkoutRepository,
            storeRepository,
            sellerTransactionRepository,
            sellerBalanceRepository,
            financialTransactionRepository,
            transactionStatusHistoryRepository,
            platformRevenueTransactionRepository,
            platformFinancialBalanceRepository,
            platformExpenseTransactionRepository,
            payoutConfigRepository,
            payoutGatewayMock.Object,
            auditLogger,
            unitOfWork);

        var paymentService = new PaymentService(
            checkoutRepository,
            paymentGateway,
            sellerPayoutService,
            unitOfWork);

        var refundService = new RefundService(
            checkoutRepository,
            feeSplitRules,
            sellerPayoutService);

        var store = new Store(
            Guid.NewGuid(),
            TestIds.Territory1,
            TestIds.ResidentUser,
            "Refund Ledger Store",
            null,
            StoreStatus.Active,
            true,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow);
        await storeRepository.AddAsync(store, CancellationToken.None);

        var checkout = new Checkout(
            Guid.NewGuid(),
            TestIds.Territory1,
            Guid.NewGuid(),
            store.Id,
            CheckoutStatus.Created,
            "BRL",
            100m,
            10m,
            110m,
            DateTime.UtcNow,
            DateTime.UtcNow);
        await checkoutRepository.AddAsync(checkout, CancellationToken.None);

        var initiate = await paymentService.InitiatePaymentAsync(checkout.Id, PaymentMethod.Pix, CancellationToken.None);
        paymentGateway.SimulatePaymentApproved(initiate.Value!.GatewayPaymentId);
        await paymentService.ConfirmPaymentAsync(checkout.Id, initiate.Value.GatewayPaymentId, CancellationToken.None);

        var refund = await refundService.RefundAsync(checkout.Id, CancellationToken.None);

        Assert.True(refund.IsSuccess);
        Assert.Equal(CheckoutStatus.Refunded, refund.Value!.Status);

        var ledger = await financialTransactionRepository.GetByRelatedEntityIdAsync(
            checkout.Id,
            "Checkout",
            CancellationToken.None);

        Assert.Contains(ledger, t => t.Type == TransactionType.Refund && t.AmountInCents < 0);
        Assert.Equal(2, ledger.Count(t => t.Type == TransactionType.Refund));

        var sellerTx = await sellerTransactionRepository.GetByCheckoutIdAsync(checkout.Id, CancellationToken.None);
        Assert.NotNull(sellerTx);
        Assert.Equal(SellerTransactionStatus.Canceled, sellerTx!.Status);
    }
}
