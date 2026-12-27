namespace Arah.Domain.Stays;

/// <summary>
/// Quando a reserva automática vale (FASE18). Todas as regras são opcionais, e o pedido precisa cumprir todas. O que não
/// cumpre não é recusado: espera a resposta de quem hospeda.
/// </summary>
public sealed record StayInstantRules
{
    /// <summary>Bem abaixo de até quando dá para pedir (um ano): perto dele, quase nenhum pedido entraria aceito.</summary>
    public const int MaxNoticeDays = 180;

    public static readonly StayInstantRules None = new(null, null, false);

    public StayInstantRules(int? maxNights, int? minNoticeDays, bool verifiedGuestsOnly)
    {
        if (maxNights is < 1 or > StayRequest.MaxNights)
            throw new ArgumentException($"Instant booking nights must be between 1 and {StayRequest.MaxNights}.", nameof(maxNights));
        if (minNoticeDays is < 1 or > MaxNoticeDays)
            throw new ArgumentException($"Instant booking notice must be between 1 and {MaxNoticeDays} days.", nameof(minNoticeDays));
        MaxNights = maxNights;
        MinNoticeDays = minNoticeDays;
        VerifiedGuestsOnly = verifiedGuestsOnly;
    }

    /// <summary>Estadias de até tantas noites.</summary>
    public int? MaxNights { get; }

    /// <summary>Pedidas com pelo menos tantos dias antes da entrada.</summary>
    public int? MinNoticeDays { get; }

    /// <summary>Só de quem tem a identidade verificada.</summary>
    public bool VerifiedGuestsOnly { get; }

    /// <summary>Troca as regras: null mantém a que estava (um app antigo não as conhece) e 0 tira.</summary>
    public StayInstantRules With(int? maxNights, int? minNoticeDays, bool? verifiedGuestsOnly) =>
        new(Pick(maxNights, MaxNights), Pick(minNoticeDays, MinNoticeDays), verifiedGuestsOnly ?? VerifiedGuestsOnly);

    /// <summary>O pedido cumpre as regras: <paramref name="noticeDays"/> é quantos dias faltam para a entrada.</summary>
    public bool Allow(int nights, int noticeDays, bool guestIsVerified) =>
        nights <= (MaxNights ?? int.MaxValue) &&
        noticeDays >= (MinNoticeDays ?? int.MinValue) &&
        (guestIsVerified || !VerifiedGuestsOnly);

    private static int? Pick(int? sent, int? current) => sent switch
    {
        null => current,
        0 => null,
        _ => sent
    };
}
