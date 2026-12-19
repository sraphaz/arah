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
            0.08m, "BRL", true, now, now));
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Service, PlatformFeeMode.Fixed,
            2.5m, "BRL", true, now, now));
        data.PlatformFeeConfigs.Add(new PlatformFeeConfig(Guid.NewGuid(), Territory, ItemType.Service, PlatformFeeMode.Percentage,
            0.20m, "BRL", false, now, now));
        data.FeeSplitRules.Add(new FeeSplitRule(Guid.NewGuid(), Territory, TransactionQuoteService.DefaultRevenueType,
            40m, 30m, 30m, DateTimeOffset.UtcNow.AddDays(-1)));

        var overview = await service.GetAsync(Territory, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Equal(2, overview.Fees.Count);
        var product = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Product);
        Assert.Equal(8m, product.Percent);
        Assert.Null(product.FixedAmountInCents);
        var service2 = Assert.Single(overview.Fees, f => f.ItemType == ItemType.Service);
        Assert.Equal(PlatformFeeMode.Fixed, service2.Mode);
        Assert.Equal(250, service2.FixedAmountInCents);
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
}
