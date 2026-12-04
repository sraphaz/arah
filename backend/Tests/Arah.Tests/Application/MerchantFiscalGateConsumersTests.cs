using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Fiscal;
using Arah.Domain.Fiscal;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// O gate fiscal (FASE62.a) nos serviços que vendem: ligar pagamentos da loja e o checkout, que manda
/// o item para pergunta enquanto a loja não tem o cadastro aprovado.
/// </summary>
public sealed class MerchantFiscalGateConsumersTests
{
    private static readonly Guid TerritoryB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private sealed record Fixture(
        InMemoryDataStore Data,
        MerchantFiscalGate Gate,
        InMemoryMerchantFiscalProfileRepository Profiles,
        InMemoryTerritoryFiscalPackBindingRepository Bindings,
        Store Store);

    private static async Task<Fixture> CreateAsync(bool paymentsEnabled)
    {
        var data = new InMemoryDataStore();
        var bindings = new InMemoryTerritoryFiscalPackBindingRepository(data);
        var profiles = new InMemoryMerchantFiscalProfileRepository(data);
        var gate = new MerchantFiscalGate(bindings, new InMemoryFiscalPackCatalog(), profiles);
        var owner = Guid.NewGuid();
        var store = new Store(Guid.NewGuid(), TerritoryB, owner, "Peixaria da Marta", null, StoreStatus.Active, paymentsEnabled,
            StoreContactVisibility.Public, null, null, null, null, null, null, DateTime.UtcNow, DateTime.UtcNow);
        await new InMemoryStoreRepository(data).AddAsync(store, CancellationToken.None);
        return new Fixture(data, gate, profiles, bindings, store);
    }

    private static Task ActivatePackAsync(Fixture f) =>
        f.Bindings.AddAsync(new TerritoryFiscalPackBinding(Guid.NewGuid(), TerritoryB, "brazil.v1", FiscalPackBindingStatus.Active,
            Guid.NewGuid(), DateTimeOffset.UtcNow, "3550308", DateTimeOffset.UtcNow), CancellationToken.None);

    private static Task ApproveAsync(Fixture f)
    {
        var profile = new MerchantFiscalProfile(f.Store.Id, TerritoryB, f.Store.OwnerUserId, MerchantTaxIdType.Cpf, "529.982.247-25",
            "Marta Souza", "3550308", MerchantTaxRegime.PessoaFisica, null, MerchantKycStatus.Approved, null, DateTime.UtcNow,
            DateTime.UtcNow, Guid.NewGuid());
        return f.Profiles.AddAsync(profile, CancellationToken.None);
    }

    // AC-62a-2
    [Fact]
    public async Task PaymentsDoNotTurnOn_UntilTheFiscalProfileIsApproved()
    {
        var f = await CreateAsync(paymentsEnabled: false);
        var shared = new InMemorySharedStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var rules = new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService());
        var access = new AccessEvaluator(memberships, new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared), rules, CacheTestHelper.CreateDistributedCacheService());
        var service = new StoreService(new InMemoryStoreRepository(f.Data), users, access, rules, new InMemoryUnitOfWork(),
            fiscalGate: f.Gate);
        var ct = CancellationToken.None;

        // Sem pacote ativo, liga como antes.
        Assert.True((await service.SetPaymentsEnabledAsync(f.Store.Id, f.Store.OwnerUserId, true, ct)).IsSuccess);
        Assert.True((await service.SetPaymentsEnabledAsync(f.Store.Id, f.Store.OwnerUserId, false, ct)).IsSuccess);

        await ActivatePackAsync(f);
        var blocked = await service.SetPaymentsEnabledAsync(f.Store.Id, f.Store.OwnerUserId, true, ct);
        Assert.True(blocked.IsFailure);
        Assert.Equal(MerchantFiscalGate.BlockedMessage, blocked.Error);
        // Desligar continua possível.
        Assert.True((await service.SetPaymentsEnabledAsync(f.Store.Id, f.Store.OwnerUserId, false, ct)).IsSuccess);

        await ApproveAsync(f);
        Assert.True((await service.SetPaymentsEnabledAsync(f.Store.Id, f.Store.OwnerUserId, true, ct)).IsSuccess);
    }

    // AC-62a-2
    [Fact]
    public async Task Checkout_TurnsTheItemIntoAQuestion_UntilTheStoreIsApproved()
    {
        var f = await CreateAsync(paymentsEnabled: true);
        var ct = CancellationToken.None;
        var buyer = Guid.NewGuid();
        var item = new StoreItem(Guid.NewGuid(), TerritoryB, f.Store.Id, ItemType.Product, "Robalo (kg)", null, null, null,
            ItemPricingType.Fixed, 60m, "BRL", "kg", null, null, ItemStatus.Active, DateTime.UtcNow, DateTime.UtcNow);
        await new InMemoryStoreItemRepository(f.Data).AddAsync(item, ct);

        async Task<CheckoutResult> CheckoutAsync()
        {
            var cart = new Cart(Guid.NewGuid(), TerritoryB, buyer, DateTime.UtcNow, DateTime.UtcNow);
            await new InMemoryCartRepository(f.Data).AddAsync(cart, ct);
            await new InMemoryCartItemRepository(f.Data).AddAsync(new CartItem(Guid.NewGuid(), cart.Id, item.Id, 1, null, DateTime.UtcNow, DateTime.UtcNow), ct);
            var flags = new InMemoryFeatureFlagService();
            flags.SetEnabledFlags(TerritoryB, new List<FeatureFlag> { FeatureFlag.MarketplaceEnabled });
            var guard = new TerritoryFeatureFlagGuard(new FeatureFlagCacheService(flags, CacheTestHelper.CreateDistributedCacheService()));
            var service = new CartService(new InMemoryCartRepository(f.Data), new InMemoryCartItemRepository(f.Data),
                new InMemoryStoreItemRepository(f.Data), new InMemoryStoreRepository(f.Data), new InMemoryCheckoutRepository(f.Data),
                new InMemoryCheckoutItemRepository(f.Data), new InMemoryInquiryRepository(f.Data), new InMemoryPlatformFeeConfigRepository(f.Data),
                guard, new InMemoryUnitOfWork(), null, f.Gate);
            var result = await service.CheckoutAsync(TerritoryB, buyer, null, ct);
            Assert.True(result.IsSuccess, result.Error);
            f.Data.Carts.RemoveAll(c => c.UserId == buyer);
            return result.Value!;
        }

        await ActivatePackAsync(f);
        var blocked = await CheckoutAsync();
        Assert.Empty(blocked.Checkouts);
        Assert.Single(blocked.Inquiries);

        await ApproveAsync(f);
        var paid = await CheckoutAsync();
        Assert.Single(paid.Checkouts);
    }
}
