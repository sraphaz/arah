using Arah.Domain.Demands;
using Xunit;

namespace Arah.Tests.Domain;

/// <summary>Os horários da semana de uma oferta de serviço (AC-F65-6).</summary>
public sealed class WeeklySlotTests
{
    private static WeeklySlot Slot(DayOfWeek day, int from, int to) => new(day, new TimeOnly(from, 0), new TimeOnly(to, 0));

    [Fact]
    public void Week_StartsOnMonday_AndSlotsMayTouch()
    {
        var (sunday, afternoon, morning) = (Slot(DayOfWeek.Sunday, 9, 10), Slot(DayOfWeek.Monday, 12, 14), Slot(DayOfWeek.Monday, 9, 12));

        var (week, error) = WeeklySlot.PlanWeek([sunday, afternoon, morning]);

        Assert.Null(error);
        Assert.Equal(new[] { morning, afternoon, sunday }, week);
    }

    [Fact]
    public void Week_RefusesBackwardOverlappingAndTooManySlots()
    {
        var backward = WeeklySlot.PlanWeek([Slot(DayOfWeek.Monday, 12, 12)]);
        var overlapping = WeeklySlot.PlanWeek([Slot(DayOfWeek.Monday, 9, 12), Slot(DayOfWeek.Monday, 11, 13)]);
        var otherDay = WeeklySlot.PlanWeek([Slot(DayOfWeek.Monday, 9, 12), Slot(DayOfWeek.Tuesday, 11, 13)]);
        var tooMany = WeeklySlot.PlanWeek(Enumerable.Range(0, WeeklySlot.MaxPerWeek + 1).Select(h => Slot(DayOfWeek.Monday, h, h + 1)));

        Assert.NotNull(backward.Error);
        Assert.NotNull(overlapping.Error);
        Assert.Null(otherDay.Error);
        Assert.NotNull(tooMany.Error);
    }
}
