namespace Arah.Domain.Stays;

/// <summary>
/// Preço por noite para quem fica mais (FASE18): um a partir de <see cref="WeekNights"/> noites e outro a partir de
/// <see cref="MonthNights"/>. Os dois são opcionais.
/// </summary>
public sealed record StayLongStayPrices
{
    public const int WeekNights = 7;
    public const int MonthNights = 28;

    public static readonly StayLongStayPrices None = new(null, null);

    public StayLongStayPrices(long? weekCents, long? monthCents)
    {
        if (weekCents <= 0 || monthCents <= 0)
            throw new ArgumentException("Long stay prices must be positive.");
        WeekCents = weekCents;
        MonthCents = monthCents;
    }

    /// <summary>Por noite, em centavos, a partir de <see cref="WeekNights"/> noites.</summary>
    public long? WeekCents { get; }

    /// <summary>Por noite, em centavos, a partir de <see cref="MonthNights"/> noites.</summary>
    public long? MonthCents { get; }

    /// <summary>
    /// Troca os preços: null mantém o que estava (um app antigo não os conhece) e 0 tira. O que é trocado precisa ser
    /// menor que <paramref name="nightlyCents"/>, a diária do anúncio.
    /// </summary>
    public StayLongStayPrices With(long? weekCents, long? monthCents, long nightlyCents)
    {
        if ((weekCents > 0 && weekCents >= nightlyCents) || (monthCents > 0 && monthCents >= nightlyCents))
            throw new ArgumentException("Long stay prices must be lower than the nightly price.");
        return new StayLongStayPrices(Pick(weekCents, WeekCents), Pick(monthCents, MonthCents));
    }

    /// <summary>
    /// O preço da noite numa estadia de <paramref name="nights"/> noites: o menor dos que valem. Se a diária baixou
    /// depois e ficou menor que os outros, vale ela.
    /// </summary>
    public long NightlyFor(int nights, long nightlyCents)
    {
        var price = nightlyCents;
        if (nights >= WeekNights && WeekCents is { } week) price = Math.Min(price, week);
        if (nights >= MonthNights && MonthCents is { } month) price = Math.Min(price, month);
        return price;
    }

    private static long? Pick(long? sent, long? current) => sent switch
    {
        null => current,
        0 => null,
        _ => sent
    };
}
