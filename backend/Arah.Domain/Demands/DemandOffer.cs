namespace Arah.Domain.Demands;

/// <summary>
/// Resposta de um vizinho a um pedido: o que oferece, por quanto (ou de graça)
/// e quando consegue. Só quem pediu e quem ofereceu veem a oferta.
/// </summary>
public sealed class DemandOffer
{
    public const int MaxMessageLength = 1000;
    public const int MaxAvailabilityLength = 120;

    public DemandOffer(
        Guid id,
        Guid demandId,
        Guid offeredByUserId,
        string message,
        long? priceCents,
        string? availability,
        DemandOfferStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (demandId == Guid.Empty) throw new ArgumentException("Demand is required.", nameof(demandId));
        if (offeredByUserId == Guid.Empty) throw new ArgumentException("Offerer is required.", nameof(offeredByUserId));

        message = message?.Trim() ?? string.Empty;
        availability = string.IsNullOrWhiteSpace(availability) ? null : availability.Trim();
        if (message.Length == 0 || message.Length > MaxMessageLength)
            throw new ArgumentException($"Message must have 1 to {MaxMessageLength} characters.", nameof(message));
        if (availability is { Length: > MaxAvailabilityLength })
            throw new ArgumentException($"Availability must have at most {MaxAvailabilityLength} characters.", nameof(availability));
        if (priceCents is < 0)
            throw new ArgumentException("Price cannot be negative.", nameof(priceCents));

        Id = id;
        DemandId = demandId;
        OfferedByUserId = offeredByUserId;
        Message = message;
        PriceCents = priceCents;
        Availability = availability;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid DemandId { get; }
    public Guid OfferedByUserId { get; }
    public string Message { get; }

    /// <summary>Preço proposto em centavos; null quando é de graça ou a combinar.</summary>
    public long? PriceCents { get; }

    /// <summary>Quando consegue (texto curto, ex.: "sábado de manhã").</summary>
    public string? Availability { get; }

    public DemandOfferStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Vai para <paramref name="to"/> se o status atual for <paramref name="from"/>
    /// (usado pelos repositórios na troca atômica). Devolve se mudou.
    /// </summary>
    public bool TryMove(DemandOfferStatus from, DemandOfferStatus to, DateTime nowUtc)
    {
        if (Status != from)
        {
            return false;
        }

        Status = to;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    public void Accept(DateTime nowUtc) => Move(DemandOfferStatus.Accepted, nowUtc);

    public void Decline(DateTime nowUtc) => Move(DemandOfferStatus.Declined, nowUtc);

    public void Withdraw(DateTime nowUtc) => Move(DemandOfferStatus.Withdrawn, nowUtc);

    private void Move(DemandOfferStatus to, DateTime nowUtc)
    {
        if (Status != DemandOfferStatus.Pending)
            throw new InvalidOperationException("Only a pending offer can change.");
        Status = to;
        UpdatedAtUtc = nowUtc;
    }
}
