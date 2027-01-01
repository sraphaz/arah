namespace Arah.Domain.Demands;

/// <summary>Um horário que se repete toda semana, na hora local do território (ex.: terça, das 9h às 12h).</summary>
public sealed record WeeklySlot(DayOfWeek Day, TimeOnly From, TimeOnly To)
{
    /// <summary>Quantos horários cabem numa semana (dois por dia).</summary>
    public const int MaxPerWeek = 14;

    /// <summary>
    /// A semana de quem oferece um serviço, de segunda a domingo. Horário que termina antes de começar, que cruza
    /// outro do mesmo dia ou que passa do limite volta como erro.
    /// </summary>
    public static (IReadOnlyList<WeeklySlot> Week, string? Error) PlanWeek(IEnumerable<WeeklySlot> slots)
    {
        var week = slots.OrderBy(s => ((int)s.Day + 6) % 7).ThenBy(s => s.From).ToList();
        if (week.Count > MaxPerWeek) return ([], $"At most {MaxPerWeek} weekly slots.");
        if (week.Any(s => !Enum.IsDefined(s.Day) || s.From >= s.To)) return ([], "A weekly slot must start before it ends.");
        var overlap = week.Zip(week.Skip(1)).Any(pair => pair.First.Day == pair.Second.Day && pair.Second.From < pair.First.To);
        return overlap ? ([], "Weekly slots on the same day cannot overlap.") : (week, null);
    }
}
