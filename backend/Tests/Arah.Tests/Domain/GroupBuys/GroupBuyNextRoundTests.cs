using Arah.Domain.GroupBuys;
using Xunit;

namespace Arah.Tests.Domain.GroupBuys;

/// <summary>Quando a próxima rodada da compra coletiva fecha (AC-F17-9).</summary>
public sealed class GroupBuyNextRoundTests
{
    private static readonly DateTime Deadline = new(2027, 3, 12, 2, 59, 0, DateTimeKind.Utc);
    private static readonly GroupBuyParticipant[] NoOne = Array.Empty<GroupBuyParticipant>();

    private static GroupBuy Round(GroupBuyRecurrence recurrence) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Cesta de hortaliças", "Da horta do bairro.", "cestas", 30,
            new[] { new GroupBuyTier(10, 4_000), new GroupBuyTier(20, 3_500) }, Deadline, GroupBuyStatus.Open,
            Deadline.AddDays(-7), Deadline.AddDays(-7), recurrence);

    [Theory]
    [InlineData(GroupBuyRecurrence.Weekly, 7)]
    [InlineData(GroupBuyRecurrence.Biweekly, 14)]
    [InlineData(GroupBuyRecurrence.EveryFourWeeks, 28)]
    public void NextRound_KeepsTheTerms_AndTheWeekday(GroupBuyRecurrence recurrence, int days)
    {
        var round = Round(recurrence);

        var next = round.NextRound(Guid.NewGuid(), Deadline.AddHours(-3), NoOne)!;

        Assert.Equal(Deadline.AddDays(days), next.DeadlineUtc);
        Assert.Equal(GroupBuyStatus.Open, next.Status);
        Assert.Equal((round.OrganizerUserId, round.Title, round.Unit, round.GoalQuantity), (next.OrganizerUserId, next.Title, next.Unit, next.GoalQuantity));
        Assert.Equal(round.Tiers, next.Tiers);
        Assert.Equal(recurrence, next.Recurrence);
    }

    [Theory]
    [InlineData(5 * 24, 7)] // Faltam exatamente 2 dias para o próximo prazo: vale.
    [InlineData((5 * 24) + 1, 14)]
    [InlineData(24 * 24, 28)] // Mais de três semanas de atraso.
    public void ClosedLate_SkipsDeadlinesThatLeaveNoTimeToJoin(int hoursLate, int expectedDays)
    {
        var next = Round(GroupBuyRecurrence.Weekly).NextRound(Guid.NewGuid(), Deadline.AddHours(hoursLate), NoOne)!;

        Assert.Equal(Deadline.AddDays(expectedDays), next.DeadlineUtc);
    }

    [Fact]
    public void WithoutRecurrence_ThereIsNoNextRound() =>
        Assert.Null(Round(GroupBuyRecurrence.None).NextRound(Guid.NewGuid(), Deadline, NoOne));
}
