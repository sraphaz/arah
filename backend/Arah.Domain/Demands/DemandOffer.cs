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
        DateTime updatedAtUtc,
        DemandCounterProposal? counter = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (demandId == Guid.Empty) throw new ArgumentException("Demand is required.", nameof(demandId));
        if (offeredByUserId == Guid.Empty) throw new ArgumentException("Offerer is required.", nameof(offeredByUserId));

        message = message?.Trim() ?? string.Empty;
        availability = NormalizeAvailability(availability);
        if (message.Length == 0 || message.Length > MaxMessageLength)
            throw new ArgumentException($"Message must have 1 to {MaxMessageLength} characters.", nameof(message));
        EnsurePrice(priceCents);

        Id = id;
        DemandId = demandId;
        OfferedByUserId = offeredByUserId;
        Message = message;
        PriceCents = priceCents;
        Availability = availability;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        _counter = counter;
    }

    private DemandCounterProposal? _counter;

    public Guid Id { get; }
    public Guid DemandId { get; }
    public Guid OfferedByUserId { get; }
    public string Message { get; }

    /// <summary>Preço proposto em centavos; null quando é de graça ou a combinar.</summary>
    public long? PriceCents { get; private set; }

    /// <summary>Quando consegue (texto curto, ex.: "sábado de manhã").</summary>
    public string? Availability { get; private set; }

    public DemandOfferStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Contraproposta de quem pediu, esperando resposta. Só existe enquanto a oferta está em aberto.</summary>
    public DemandCounterProposal? OpenCounter => Status == DemandOfferStatus.Pending ? _counter : null;

    /// <summary>Recebe uma contraproposta se a oferta estiver em aberto e não houver outra esperando resposta.</summary>
    public bool TryPropose(DemandCounterProposal counter, DateTime nowUtc)
    {
        if (Status != DemandOfferStatus.Pending || _counter is not null)
        {
            return false;
        }

        _counter = counter;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>Se a oferta pode ser escolhida: em aberto e, com contraproposta, sendo ela a que espera resposta.</summary>
    public bool CanBeChosen(Guid? counterId) =>
        Status == DemandOfferStatus.Pending && (counterId is null || counterId == _counter?.Id);

    /// <summary>A oferta fica escolhida: com os termos da contraproposta, se for por ela, ou com os de antes.</summary>
    public bool TryChoose(Guid? counterId, DateTime nowUtc)
    {
        if (!CanBeChosen(counterId))
        {
            return false;
        }

        if (counterId is not null)
        {
            PriceCents = _counter!.PriceCents ?? PriceCents;
            Availability = _counter.Availability ?? Availability;
        }

        _counter = null;
        Status = DemandOfferStatus.Accepted;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>Recusa a contraproposta: a oferta continua em aberto como estava.</summary>
    public bool TryDeclineCounter(Guid counterId, DateTime nowUtc)
    {
        if (OpenCounter?.Id != counterId)
        {
            return false;
        }

        _counter = null;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    internal static string? NormalizeAvailability(string? availability)
    {
        availability = string.IsNullOrWhiteSpace(availability) ? null : availability.Trim();
        return availability is { Length: > MaxAvailabilityLength }
            ? throw new ArgumentException($"Availability must have at most {MaxAvailabilityLength} characters.", nameof(availability))
            : availability;
    }

    internal static void EnsurePrice(long? priceCents)
    {
        if (priceCents is < 0)
            throw new ArgumentException("Price cannot be negative.", nameof(priceCents));
    }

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
