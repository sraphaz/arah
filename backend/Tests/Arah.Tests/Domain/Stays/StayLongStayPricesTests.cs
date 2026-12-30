using Arah.Domain.Stays;
using Xunit;

namespace Arah.Tests.Domain.Stays;

/// <summary>Preços para uma semana ou um mês (AC-F18-25).</summary>
public sealed class StayLongStayPricesTests
{
    [Theory]
    [InlineData(6, 18_000)]
    [InlineData(7, 15_000)]
    [InlineData(27, 15_000)]
    [InlineData(28, 11_000)]
    [InlineData(60, 11_000)]
    public void Nights_PickTheirPrice(int nights, long expected) =>
        Assert.Equal(expected, new StayLongStayPrices(15_000, 11_000).NightlyFor(nights, 18_000));

    [Fact]
    public void TheLowestPriceThatApplies_Wins()
    {
        Assert.Equal(18_000, StayLongStayPrices.None.NightlyFor(60, 18_000));
        Assert.Equal(15_000, new StayLongStayPrices(15_000, null).NightlyFor(30, 18_000));
        Assert.Equal(15_000, new StayLongStayPrices(15_000, 16_000).NightlyFor(30, 18_000));
        // A diária baixou num app antigo, que não conhece os outros preços: quem fica mais não paga mais.
        Assert.Equal(12_000, new StayLongStayPrices(15_000, null).NightlyFor(7, 12_000));
    }

    [Fact]
    public void Change_KeepsWhatIsNotSent_AndZeroRemoves()
    {
        var prices = new StayLongStayPrices(15_000, 11_000);

        Assert.Equal(prices, prices.With(null, null, 10_000));
        Assert.Equal(new StayLongStayPrices(null, 11_000), prices.With(0, null, 18_000));
        Assert.Equal(new StayLongStayPrices(14_000, 11_000), prices.With(14_000, null, 18_000));
    }

    [Theory]
    [InlineData(18_000L, null)]
    [InlineData(null, 19_000L)]
    [InlineData(-1L, null)]
    [InlineData(null, -1L)]
    public void Price_MustBeLowerThanTheNightlyOne(long? week, long? month) =>
        Assert.Throws<ArgumentException>(() => StayLongStayPrices.None.With(week, month, 18_000));
}
