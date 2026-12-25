namespace Arah.Domain.Stays;

/// <summary>
/// Período que quem hospeda deixou indisponível (viagem, reforma, família): as noites de
/// <see cref="From"/> (inclusive) a <see cref="To"/> (o primeiro dia livre, como o dia da saída numa estadia).
/// </summary>
public sealed class StayBlock
{
    public StayBlock(Guid id, Guid listingId, DateOnly from, DateOnly to, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (listingId == Guid.Empty) throw new ArgumentException("Listing is required.", nameof(listingId));
        if (to <= from) throw new ArgumentException("A blocked period must have at least 1 night.", nameof(to));

        Id = id;
        ListingId = listingId;
        From = from;
        To = to;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }
    public Guid ListingId { get; }
    public DateOnly From { get; }

    /// <summary>O primeiro dia livre depois do período.</summary>
    public DateOnly To { get; }

    public DateTime CreatedAtUtc { get; }

    /// <summary>As noites se cruzam com [<paramref name="from"/>, <paramref name="to"/>).</summary>
    public bool Overlaps(DateOnly from, DateOnly to) => From < to && from < To;

    /// <summary>
    /// Um período só, do começo do primeiro ao fim do último, no lugar dos que ele cruza: marcar de novo as
    /// mesmas datas, ou esticar um bloqueio, não deixa períodos repetidos na agenda.
    /// </summary>
    public StayBlock Merge(IReadOnlyCollection<StayBlock> overlapping) =>
        new(Id, ListingId, overlapping.Select(b => b.From).Append(From).Min(), overlapping.Select(b => b.To).Append(To).Max(), CreatedAtUtc);
}
