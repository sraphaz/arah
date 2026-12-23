using Arah.Application.Services;
using Arah.Domain.Financial;
using Arah.Infrastructure.InMemory;
using Arah.Modules.Marketplace.Domain;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Cobrança só sobre venda confirmada: a taxa do território é pública (percentual em pontos, divisão da taxa)
/// e receber pelo app não depende de assinatura.
/// </summary>
public sealed class MarketFeeTransparencyServiceTests
{
    private static readonly Guid Territory = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static (InMemoryDataStore Data, MarketFeeTransparencyService Service) Create()
    {
        var data = new InMemoryDataStore();
        var fees = new PlatformFeeService(new InMemoryPlatformFeeConfigRepository(data), new InMemoryUnitOfWork());
        return (data, new MarketFeeTransparencyService(fees, new InMemoryFeeSplitRuleRepository(data)));
    }

    [Fact]
    public async Task ShowsActiveFeesAsPercentPoints_AndTheSplit()
    {
        var (data, service) = Create();
        var now = DateTime.UtcNow;
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Product, PlatformFeeMode.Percentage,
            0.0825m, "BRL", true, now, now));
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Service, PlatformFeeMode.Fixed,
            2.505m, "BRL", true, now, now));
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Service, PlatformFeeMode.Percentage,
            0.20m, "BRL", false, now, now));
        data.FeeSplitRules.Add(new FeeSplitRule(Guid.NewGuid(), Territory, TransactionQuoteService.DefaultRevenueType,
            40m, 30m, 30m, DateTimeOffset.UtcNow.AddDays(-1)));

        var overview = await service.GetAsync(Territory, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Equal(2, overview.Fees.Count);
        var product = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Product);
        Assert.Equal(8.25m, product.Percent);
        Assert.Null(product.FixedAmount);
        var service2 = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Service);
        Assert.Equal(PlatformFeeMode.Fixed, service2.Mode);
        Assert.Equal(2.505m, service2.FixedAmount);
        Assert.NotNull(overview.Split);
        Assert.Equal(30m, overview.Split!.PlatformPercent);
    }

    [Fact]
    public async Task TerritoryWithoutConfig_HasNoFeesAndNoSplit()
    {
        var (_, service) = Create();

        var overview = await service.GetAsync(Territory, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Empty(overview.Fees);
        Assert.Null(overview.Split);
    }

    [Fact] // FASE66: parte do território fixa aparece como fixa, junto da parte do Arah (sem percentual inventado)
    public async Task Layers_WithFixedTerritoryFee_ShowPlatformPercentAndFixedAmount_WithoutInventedTerritoryPercent()
    {
        var data = new InMemoryDataStore();
        var fees = new PlatformFeeService(new InMemoryPlatformFeeConfigRepository(data), new InMemoryUnitOfWork());
        var service = new MarketFeeTransparencyService(fees, new InMemoryFeeSplitRuleRepository(data),
            new MarketFeeLayers(new PlatformLayerRateMemory()));
        var now = DateTime.UtcNow;
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Product, PlatformFeeMode.Fixed,
            2m, "BRL", true, now, now));

        var overview = await service.GetAsync(Territory, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.NotNull(overview.Layers);
        Assert.Null(overview.Layers!.TerritoryPercent);
        Assert.Equal(4m, overview.Layers.PlatformPercent);
        var product = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Product);
        Assert.Equal(PlatformFeeMode.Fixed, product.Mode);
        Assert.Equal(2m, product.FixedAmount);
        Assert.Equal(4m, product.PlatformPercent);
        var service2 = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Service);
        Assert.Equal(7m, service2.Percent);
    }
}

