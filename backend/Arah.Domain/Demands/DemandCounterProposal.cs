namespace Arah.Domain.Demands;

/// <summary>
/// Contraproposta de quem pediu para uma oferta em aberto (FASE19): outro valor, outro
/// "quando consegue" ou os dois. O que vier null continua como está na oferta.
/// </summary>
public sealed record DemandCounterProposal
{
    public DemandCounterProposal(long? priceCents, string? availability, DateTime proposedAtUtc)
    {
        DemandOffer.EnsurePrice(priceCents);
        Availability = DemandOffer.NormalizeAvailability(availability);
        if (priceCents is null && Availability is null)
            throw new ArgumentException("A counter-proposal needs a price or an availability.");

        PriceCents = priceCents;
        ProposedAtUtc = proposedAtUtc;
    }

    public long? PriceCents { get; }
    public string? Availability { get; }
    public DateTime ProposedAtUtc { get; }

    /// <summary>Se aceitar esta contraproposta mudaria algo na oferta.</summary>
    public bool Changes(DemandOffer offer) =>
        (PriceCents is not null && PriceCents != offer.PriceCents) ||
        (Availability is not null && Availability != offer.Availability);
}
