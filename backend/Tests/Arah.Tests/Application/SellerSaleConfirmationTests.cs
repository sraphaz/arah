using Arah.Application.Interfaces;
using Arah.Application.Common;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Cobrança só sobre venda confirmada: a venda paga fica pendente até passar o prazo de reclamação do
/// território, ou até quem comprou dizer que recebeu; só então entra no repasse, com a taxa descontada.
/// </summary>
public sealed class SellerSaleConfirmationTests
{
    private sealed record Fixture(
        InMemoryDataStore Data,
        SellerPayoutService Service,
        Checkout Checkout,
        Store Store);

    private static async Task<Fixture> CreateAsync(int retentionDays)
    {
        var data = new InMemoryDataStore();
        var checkouts = new InMemoryCheckoutRepository(data);
        var stores = new InMemoryStoreRepository(data);
        var configs = new InMemoryTerritoryPayoutConfigRepository(data);
        var service = new SellerPayoutService(
            checkouts,
            stores,
            new InMemorySellerTransactionRepository(data),
            new InMemorySellerBalanceRepository(data),
            new InMemoryFinancialTransactionRepository(data),
            new InMemoryTransactionStatusHistoryRepository(data),
            new InMemoryPlatformRevenueTransactionRepository(data),
            new InMemoryPlatformFinancialBalanceRepository(data),
            new InMemoryPlatformExpenseTransactionRepository(data),
            configs,
            new Mock<IPayoutGateway>().Object,
            new InMemoryAuditLogger(data),
            new InMemoryUnitOfWork());

        var territoryId = Guid.NewGuid();
        var store = new Store(Guid.NewGuid(), territoryId, Guid.NewGuid(), "Doces da Vila (demo)", null, StoreStatus.Active, true,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        await stores.AddAsync(store, CancellationToken.None);
        await configs.AddAsync(new TerritoryPayoutConfig(Guid.NewGuid(), territoryId, retentionDays, 0, null,
            PayoutFrequency.Daily, autoPayoutEnabled: false, requiresApproval: false, currency: "BRL"), CancellationToken.None);

        var checkout = new Checkout(Guid.NewGuid(), territoryId, Guid.NewGuid(), store.Id, CheckoutStatus.Paid, "BRL",
            50m, 4m, 54m, DateTime.UtcNow, DateTime.UtcNow);
        await checkouts.AddAsync(checkout, CancellationToken.None);
        var paid = await service.ProcessPaidCheckoutAsync(checkout.Id, CancellationToken.None);
        Assert.True(paid.IsSuccess);
        return new Fixture(data, service, checkout, store);
    }

    private static SellerTransaction Sale(Fixture f) => Assert.Single(f.Data.SellerTransactions, t => t.CheckoutId == f.Checkout.Id);

    [Fact]
    public async Task PaidSale_StaysPending_UntilTheComplaintWindowEnds_ThenGoesToPayout()
    {
        var f = await CreateAsync(retentionDays: 7);
        Assert.Equal(SellerTransactionStatus.Pending, Sale(f).Status);

        Assert.Equal(0, await f.Service.ReleaseMaturedSalesAsync(f.Checkout.TerritoryId, DateTime.UtcNow.AddDays(6), CancellationToken.None));
        Assert.Equal(SellerTransactionStatus.Pending, Sale(f).Status);

        Assert.Equal(1, await f.Service.ReleaseMaturedSalesAsync(f.Checkout.TerritoryId, DateTime.UtcNow.AddDays(7).AddMinutes(1), CancellationToken.None));
        Assert.Equal(SellerTransactionStatus.ReadyForPayout, Sale(f).Status);
        var balance = Assert.Single(f.Data.SellerBalances, b => b.SellerUserId == f.Store.OwnerUserId);
        Assert.Equal(0, balance.PendingAmountInCents);
        Assert.Equal(Sale(f).NetAmountInCents, balance.ReadyForPayoutAmountInCents);
    }

    [Fact]
    public async Task BuyerConfirmsReceipt_ReleasesTheSaleRightAway_AndRepeatingChangesNothing()
    {
        var f = await CreateAsync(retentionDays: 7);

        Assert.Equal(ConfirmReceivedOutcome.Released,
            await f.Service.ConfirmReceivedAsync(f.Checkout.Id, f.Checkout.BuyerUserId, CancellationToken.None));
        Assert.Equal(SellerTransactionStatus.ReadyForPayout, Sale(f).Status);

        Assert.Equal(ConfirmReceivedOutcome.AlreadySettled,
            await f.Service.ConfirmReceivedAsync(f.Checkout.Id, f.Checkout.BuyerUserId, CancellationToken.None));
    }

    [Fact]
    public async Task OnlyTheBuyer_CanConfirmReceipt()
    {
        var f = await CreateAsync(retentionDays: 7);

        Assert.Equal(ConfirmReceivedOutcome.NotFound,
            await f.Service.ConfirmReceivedAsync(f.Checkout.Id, f.Store.OwnerUserId, CancellationToken.None));
        Assert.Equal(SellerTransactionStatus.Pending, Sale(f).Status);
    }

    [Fact]
    public async Task MyPurchases_ShowTheStore_AndWhetherTheOrderStillWaitsForReceipt()
    {
        var f = await CreateAsync(retentionDays: 7);
        var activity = new UserActivityService(
            new InMemoryFeedRepository(f.Data),
            new InMemoryTerritoryEventRepository(f.Data),
            new InMemoryCheckoutRepository(f.Data),
            new InMemoryEventParticipationRepository(f.Data),
            new InMemoryStoreRepository(f.Data),
            new InMemorySellerTransactionRepository(f.Data));

        var before = Assert.Single((await activity.GetUserPurchasesAsync(
            f.Checkout.BuyerUserId, new PaginationParameters(1, 20), CancellationToken.None)).Items);
        Assert.Equal("Doces da Vila (demo)", before.StoreName);
        Assert.True(before.AwaitingReceipt);

        await f.Service.ConfirmReceivedAsync(f.Checkout.Id, f.Checkout.BuyerUserId, CancellationToken.None);

        var after = Assert.Single((await activity.GetUserPurchasesAsync(
            f.Checkout.BuyerUserId, new PaginationParameters(1, 20), CancellationToken.None)).Items);
        Assert.False(after.AwaitingReceipt);
    }
}
