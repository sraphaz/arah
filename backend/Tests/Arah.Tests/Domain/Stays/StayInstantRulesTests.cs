using Arah.Domain.Stays;
using Xunit;

namespace Arah.Tests.Domain.Stays;

/// <summary>Regras da reserva automática (AC-F18-27).</summary>
public sealed class StayInstantRulesTests
{
    [Theory]
    [InlineData(5, 3, true, true)]
    [InlineData(6, 3, true, false)]
    [InlineData(5, 2, true, false)]
    [InlineData(5, 3, false, false)]
    public void Request_MustMeetEveryRule(int nights, int noticeDays, bool verified, bool expected) =>
        Assert.Equal(expected, new StayInstantRules(5, 3, true).Allow(nights, noticeDays, verified));

    [Fact]
    public void WithoutRules_EveryRequestIsAllowed() =>
        // Entrada ontem: a folga de fuso que o pedido aceita.
        Assert.True(StayInstantRules.None.Allow(StayRequest.MaxNights, -1, false));

    [Fact]
    public void Change_KeepsWhatIsNotSent_AndZeroOrFalseRemoves()
    {
        var rules = new StayInstantRules(5, 3, true);

        Assert.Equal(rules, rules.With(null, null, null));
        Assert.Equal(new StayInstantRules(null, 3, true), rules.With(0, null, null));
        Assert.Equal(new StayInstantRules(7, null, false), rules.With(7, 0, false));
    }

    [Theory]
    [InlineData(-1, null)]
    [InlineData(61, null)]
    [InlineData(null, -1)]
    [InlineData(null, 366)]
    public void OutOfRange_IsRefused(int? maxNights, int? minNoticeDays) =>
        Assert.Throws<ArgumentException>(() => StayInstantRules.None.With(maxNights, minNoticeDays, null));
}
