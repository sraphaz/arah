using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Payments;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Mercado: o estoque baixa quando o pagamento é confirmado e volta no estorno; o e-mail de pedido
/// confirmado sai só depois do pagamento, com o link montado a partir de BaseUrl.
/// </summary>
public sealed class MarketplaceStockAndEmailTests
{
    [Fact]
    public async Task PaidOrder_TakesStock_SendsTheEmail_AndTheRefundGivesTheStockBack()
    {
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var users = new InMemoryUserRepository(shared);
        var buyer = new User(Guid.NewGuid(), "Ana Ribeiro", "ana@exemplo.com", "529.982.247-25", null, null, null, "google", "ana-ext",
            false, null, null, null, UserIdentityVerificationStatus.Unverified, null, null, null, null, DateTime.UtcNow);
        await users.AddAsync(buyer, CancellationToken.None);

        var checkouts = new InMemoryCheckoutRepository(data);
        var checkoutItems = new InMemoryCheckoutItemRepository(data);
        var storeItems = new InMemoryStoreItemRepository(data);
        var stores = new InMemoryStoreRepository(data);
        var unitOfWork = new InMemoryUnitOfWork();
        var gateway = new MockPaymentGateway();
        var payouts = new SellerPayoutService(checkouts, stores, new InMemorySellerTransactionRepository(data), new InMemorySellerBalanceRepository(data),
            new InMemoryFinancialTransactionRepository(data), new InMemoryTransactionStatusHistoryRepository(data),
            new InMemoryPlatformRevenueTransactionRepository(data), new InMemoryPlatformFinancialBalanceRepository(data),
            new InMemoryPlatformExpenseTransactionRepository(data), new InMemoryTerritoryPayoutConfigRepository(data),
            new Mock<IPayoutGateway>().Object, new InMemoryAuditLogger(data), unitOfWork);
        var emails = new EmailQueueService(new InMemoryEmailQueueRepository(data), new Mock<IEmailSender>().Object,
            NullLogger<EmailQueueService>.Instance);
        var payments = new PaymentService(checkouts, gateway, payouts, unitOfWork, checkoutItems: checkoutItems, storeItems: storeItems,
            stores: stores, users: users, emails: emails, links: new PublicLinks("https://app.exemplo.org/"));
        var refunds = new RefundService(checkouts, new InMemoryFeeSplitRuleRepository(data), payouts,
            checkoutItems: checkoutItems, storeItems: storeItems);

        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), TestIds.Territory1, TestIds.ResidentUser, "Ateliê da Maré", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        await stores.AddAsync(store, CancellationToken.None);
        var item = new StoreItem(Guid.NewGuid(), TestIds.Territory1, store.Id, ItemType.Product, "Cesto de palha", null, null, null,
            ItemPricingType.Fixed, 50m, "BRL", null, null, null, ItemStatus.Active, now, now, stockQuantity: 2);
        await storeItems.AddAsync(item, CancellationToken.None);
        var checkout = new Checkout(Guid.NewGuid(), TestIds.Territory1, buyer.Id, store.Id, CheckoutStatus.Created, "BRL", 100m, 10m, 110m, now, now);
        await checkouts.AddAsync(checkout, CancellationToken.None);
        await checkoutItems.AddRangeAsync(new[] { new CheckoutItem(Guid.NewGuid(), checkout.Id, item.Id, ItemType.Product, item.Title, 2, 50m, 100m, 10m, 110m, now) },
            CancellationToken.None);

        var initiate = await payments.InitiatePaymentAsync(checkout.Id, PaymentMethod.Pix, CancellationToken.None);
        Assert.Empty(data.EmailQueueItems); // criado e esperando o Pix: nada de "pedido confirmado" ainda
        gateway.SimulatePaymentApproved(initiate.Value!.GatewayPaymentId);
        Assert.True((await payments.ConfirmPaymentAsync(checkout.Id, initiate.Value.GatewayPaymentId, CancellationToken.None)).IsSuccess);

        var sold = (await storeItems.GetByIdAsync(item.Id, CancellationToken.None))!;
        Assert.Equal(0, sold.StockQuantity);
        Assert.Equal(ItemStatus.OutOfStock, sold.Status);
        var email = Assert.Single(data.EmailQueueItems);
        Assert.Equal("ana@exemplo.com", email.To);
        Assert.Contains($"https://app.exemplo.org/orders/{checkout.Id}", email.TemplateDataJson);

        Assert.True((await refunds.RefundAsync(checkout.Id, CancellationToken.None)).IsSuccess);
        var back = (await storeItems.GetByIdAsync(item.Id, CancellationToken.None))!;
        Assert.Equal(2, back.StockQuantity);
        Assert.Equal(ItemStatus.Active, back.Status);
    }

    [Fact]
    public async Task PaymentAfterTheStockRanOut_CancelsTheOrder_AndRefundsThroughTheProvider()
    {
        var data = new InMemoryDataStore();
        var checkouts = new InMemoryCheckoutRepository(data);
        var checkoutItems = new InMemoryCheckoutItemRepository(data);
        var storeItems = new InMemoryStoreItemRepository(data);
        var stores = new InMemoryStoreRepository(data);
        var unitOfWork = new InMemoryUnitOfWork();
        var gateway = new MockPaymentGateway();
        var payouts = new SellerPayoutService(checkouts, stores, new InMemorySellerTransactionRepository(data), new InMemorySellerBalanceRepository(data),
            new InMemoryFinancialTransactionRepository(data), new InMemoryTransactionStatusHistoryRepository(data),
            new InMemoryPlatformRevenueTransactionRepository(data), new InMemoryPlatformFinancialBalanceRepository(data),
            new InMemoryPlatformExpenseTransactionRepository(data), new InMemoryTerritoryPayoutConfigRepository(data),
            new Mock<IPayoutGateway>().Object, new InMemoryAuditLogger(data), unitOfWork);
        var provider = new Mock<IPaymentProvider>();
        var payments = new PaymentService(checkouts, gateway, payouts, unitOfWork, paymentProvider: provider.Object,
            checkoutItems: checkoutItems, storeItems: storeItems);

        var now = DateTime.UtcNow;
        var store = new Store(Guid.NewGuid(), TestIds.Territory1, TestIds.ResidentUser, "Ateliê", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now);
        await stores.AddAsync(store, CancellationToken.None);
        var item = new StoreItem(Guid.NewGuid(), TestIds.Territory1, store.Id, ItemType.Product, "Peça única", null, null, null,
            ItemPricingType.Fixed, 50m, "BRL", null, null, null, ItemStatus.Active, now, now, stockQuantity: 1);
        await storeItems.AddAsync(item, CancellationToken.None);
        var checkout = new Checkout(Guid.NewGuid(), TestIds.Territory1, Guid.NewGuid(), store.Id, CheckoutStatus.Created, "BRL", 50m, 5m, 55m, now, now);
        await checkouts.AddAsync(checkout, CancellationToken.None);
        await checkoutItems.AddRangeAsync(new[] { new CheckoutItem(Guid.NewGuid(), checkout.Id, item.Id, ItemType.Product, item.Title, 1, 50m, 50m, 5m, 55m, now) },
            CancellationToken.None);
        var initiate = await payments.InitiatePaymentAsync(checkout.Id, PaymentMethod.Pix, CancellationToken.None);
        var chargeId = initiate.Value!.GatewayPaymentId;
        gateway.SimulatePaymentApproved(chargeId);
        provider.Setup(p => p.GetChargeAsync(chargeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Success(new ProviderCharge(chargeId, checkout.Id, ChargeStatus.Paid, 5500, null, null, null, now, null)));
        provider.Setup(p => p.RefundAsync(chargeId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ProviderCharge>.Success(new ProviderCharge(chargeId, checkout.Id, ChargeStatus.Refunded, 5500, null, null, null, now, null)));

        // Outra pessoa levou a última unidade enquanto este Pix esperava.
        Assert.True(await storeItems.TryTakeStockAsync(item.Id, 1, now, CancellationToken.None));

        var result = await payments.ConfirmPaymentAsync(checkout.Id, chargeId, CancellationToken.None);

        Assert.Equal(PaymentService.OutOfStockRefunded, result.Error);
        Assert.False(Arah.Api.Controllers.PaymentProviderWebhookController.ShouldRetry(result.Error));
        Assert.Equal(CheckoutStatus.Canceled, (await checkouts.GetByIdAsync(checkout.Id, CancellationToken.None))!.Status);
        Assert.Equal(0, (await storeItems.GetByIdAsync(item.Id, CancellationToken.None))!.StockQuantity);
        provider.Verify(p => p.RefundAsync(chargeId, null, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void PublicLinks_ComeFromConfiguration_AndRejectBadValues()
    {
        Assert.Equal("https://app.exemplo.org/orders/1", new PublicLinks("https://app.exemplo.org/").For("/orders/1"));
        Assert.Equal("/orders/1", new PublicLinks(null).For("orders/1"));
        Assert.False(new PublicLinks("  ").IsConfigured);
        Assert.Throws<InvalidOperationException>(() => new PublicLinks("not a url"));
    }
}
