using Arah.Application.Services;
using Arah.Modules.Marketplace.Domain;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Taxa em duas camadas (FASE66, ADR-027).</summary>
public sealed class MarketFeeLayersTests
{
    private static readonly Guid Territory = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private static PlatformFeeConfig Config(PlatformFeeMode mode, decimal value) =>
        new(Guid.NewGuid(), Territory, ItemType.Product, mode, value, "BRL", true, DateTime.UtcNow, DateTime.UtcNow);

    [Fact] // AC-F66-1
    public void LineFee_WithoutTerritoryConfig_UsesFourPlusThree_NeverZero()
    {
        var layers = new MarketFeeLayers(new PlatformLayerRateMemory());

        Assert.Equal(7m, layers.LineFee(4m, null, 100m, 1));
        Assert.Equal(4m, layers.LineFee(4m, Config(PlatformFeeMode.Percentage, 0m), 100m, 1));
        Assert.Equal(14m, layers.LineFee(4m, Config(PlatformFeeMode.Percentage, 0.10m), 100m, 1));
        Assert.Equal(4m + 1.5m * 2, layers.LineFee(4m, Config(PlatformFeeMode.Fixed, 1.5m), 100m, 2));
    }

    [Fact]
    public async Task PlatformRate_IsTheLatestAlreadyInForce_AndNoneBeforeTheModel()
    {
        var start = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var layers = new MarketFeeLayers(new PlatformLayerRateMemory(effectiveFromUtc: start), clock: () => start);

        Assert.Null(await layers.PlatformPercentAtAsync(start.AddSeconds(-1), CancellationToken.None));
        Assert.Equal(4m, await layers.PlatformPercentAtAsync(start, CancellationToken.None));
    }

    [Fact] // AC-F66-3
    public async Task Schedule_NeedsSixtyDaysNotice_AndAValidPercent_ThenAppliesFromTheDate()
    {
        var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var layers = new MarketFeeLayers(new PlatformLayerRateMemory(), clock: () => now);

        Assert.Equal(PlatformLayerScheduleOutcome.NoticeTooShort,
            (await layers.ScheduleAsync(Guid.NewGuid(), 5m, now.AddDays(59), CancellationToken.None)).Outcome);
        Assert.Equal(PlatformLayerScheduleOutcome.OutOfRange,
            (await layers.ScheduleAsync(Guid.NewGuid(), 11m, now.AddDays(60), CancellationToken.None)).Outcome);
        Assert.Equal(PlatformLayerScheduleOutcome.OutOfRange,
            (await layers.ScheduleAsync(Guid.NewGuid(), 0m, now.AddDays(60), CancellationToken.None)).Outcome);
        Assert.Equal(PlatformLayerScheduleOutcome.Scheduled,
            (await layers.ScheduleAsync(Guid.NewGuid(), 5m, now.AddDays(60), CancellationToken.None)).Outcome);

        Assert.Equal(4m, await layers.PlatformPercentAtAsync(now.AddDays(59), CancellationToken.None));
        Assert.Equal(5m, await layers.PlatformPercentAtAsync(now.AddDays(60), CancellationToken.None));
        Assert.Equal(5m, (await layers.ScheduledAsync(CancellationToken.None))!.Percent);
        Assert.Equal(PlatformLayerScheduleOutcome.ChangeAlreadyPending,
            (await layers.ScheduleAsync(Guid.NewGuid(), 6m, now.AddDays(90), CancellationToken.None)).Outcome);
    }

    [Fact] // AC-F66-4
    public void BuildLayered_GivesThePlatformItsShareOfTheSale_AndTheRestToTheFund_NoImplementer()
    {
        var split = FeeSplitCalculator.BuildLayered(7m, 100m, 4m);

        Assert.Equal(2, split.Count);
        Assert.Equal(4m, split.Single(l => l.Recipient == FeeSplitCalculator.Platform).Amount);
        Assert.Equal(3m, split.Single(l => l.Recipient == FeeSplitCalculator.TerritoryFund).Amount);

        // Território em 0%: tudo da plataforma, fundo zero; plataforma nunca passa da taxa.
        var zero = FeeSplitCalculator.BuildLayered(4m, 100m, 4m);
        Assert.Equal(0m, zero.Single(l => l.Recipient == FeeSplitCalculator.TerritoryFund).Amount);
        var capped = FeeSplitCalculator.BuildLayered(0.03m, 1m, 4m);
        Assert.Equal(0.03m, capped.Sum(l => l.Amount));
        Assert.True(capped.All(l => l.Amount >= 0));
    }

    [Fact]
    public void AllocateCents_RoundsTheOrderOnce_AndLinesAddUpToIt()
    {
        // Três linhas de 0,004 somam 0,012 → 0,01: nenhuma taxa pequena some, e as linhas batem com o pedido.
        var lines = FeeSplitCalculator.AllocateCents(new[] { 0.004m, 0.004m, 0.004m });
        Assert.Equal(0.01m, lines.Sum());
        Assert.All(lines, l => Assert.Equal(l, decimal.Round(l, 2)));

        var order = FeeSplitCalculator.AllocateCents(new[] { 1.3993m, 0.7m });
        Assert.Equal(2.10m, order.Sum());

        // Muitas linhas que arredondariam para cima: a soma continua sendo o total arredondado uma vez.
        var many = FeeSplitCalculator.AllocateCents(Enumerable.Repeat(0.015m, 10).ToList());
        Assert.Equal(0.15m, many.Sum());
        Assert.All(many, l => Assert.True(l >= 0));
    }
}

