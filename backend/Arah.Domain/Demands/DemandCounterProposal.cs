namespace Arah.Domain.Demands;

/// <summary>
/// Contraproposta de quem pediu para uma oferta em aberto (FASE19): outro valor, outro
/// "quando consegue" ou os dois. O que vier null continua como está na oferta.
/// </summary>
public sealed record DemandCounterProposal
{
    public DemandCounterProposal(Guid id, long? priceCents, string? availability)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        DemandOffer.EnsurePrice(priceCents);
        Availability = DemandOffer.NormalizeAvailability(availability);
        if (priceCents is null && Availability is null)
            throw new ArgumentException("A counter-proposal needs a price or an availability.");

        Id = id;
        PriceCents = priceCents;
    }

    /// <summary>Quem responde diz a qual contraproposta: nunca aceita uma que não leu.</summary>
    public Guid Id { get; }
    public long? PriceCents { get; }
    public string? Availability { get; }

    /// <summary>Se aceitar esta contraproposta mudaria algo na oferta.</summary>
    public bool Changes(DemandOffer offer) =>
        (PriceCents is not null && PriceCents != offer.PriceCents) ||
        (Availability is not null && Availability != offer.Availability);
}
