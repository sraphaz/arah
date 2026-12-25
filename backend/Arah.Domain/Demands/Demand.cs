namespace Arah.Domain.Demands;

/// <summary>
/// Pedido de um morador ao território: "procuro uma coisa ou um serviço".
/// Os vizinhos respondem com ofertas; quem pediu escolhe uma.
/// </summary>
public sealed class Demand
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxCategoryLength = 60;
    public const int MaxWantsLength = 200;

    public Demand(
        Guid id,
        Guid territoryId,
        Guid createdByUserId,
        DemandKind kind,
        string title,
        string description,
        string? category,
        long? budgetCents,
        DateTime? neededByUtc,
        DemandVisibility visibility,
        DemandStatus status,
        Guid? acceptedOfferId,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        DemandDirection direction = DemandDirection.Need,
        string? wants = null)
    {
        if (!Enum.IsDefined(direction)) throw new ArgumentException("Invalid direction.", nameof(direction));
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (createdByUserId == Guid.Empty) throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Invalid kind.", nameof(kind));
        if (!Enum.IsDefined(visibility)) throw new ArgumentException("Invalid visibility.", nameof(visibility));

        title = title?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        if (title.Length == 0 || title.Length > MaxTitleLength)
            throw new ArgumentException($"Title must have 1 to {MaxTitleLength} characters.", nameof(title));
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException($"Description must have at most {MaxDescriptionLength} characters.", nameof(description));
        if (category is { Length: > MaxCategoryLength })
            throw new ArgumentException($"Category must have at most {MaxCategoryLength} characters.", nameof(category));
        if (budgetCents is < 0)
            throw new ArgumentException("Budget cannot be negative.", nameof(budgetCents));
        wants = string.IsNullOrWhiteSpace(wants) ? null : wants.Trim();
        if (direction == DemandDirection.Trade && wants is null)
            throw new ArgumentException("A trade must say what is wanted in return.", nameof(wants));
        if (direction != DemandDirection.Trade)
            wants = null;
        if (wants is { Length: > MaxWantsLength })
            throw new ArgumentException($"Wants must have at most {MaxWantsLength} characters.", nameof(wants));
        // Troca é sem dinheiro.
        if (direction == DemandDirection.Trade)
            budgetCents = null;

        Id = id;
        TerritoryId = territoryId;
        CreatedByUserId = createdByUserId;
        Kind = kind;
        Direction = direction;
        Wants = wants;
        Title = title;
        Description = description;
        Category = category;
        BudgetCents = budgetCents;
        NeededByUtc = neededByUtc;
        Visibility = visibility;
        Status = status;
        AcceptedOfferId = acceptedOfferId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid CreatedByUserId { get; }
    public DemandKind Kind { get; }

    /// <summary>Procuro (pedido) ou ofereço (oferta).</summary>
    public DemandDirection Direction { get; }

    /// <summary>Em trocas: o que a pessoa quer em troca (ex.: "mudas de ervas").</summary>
    public string? Wants { get; }
    public string Title { get; }
    public string Description { get; }
    public string? Category { get; }

    /// <summary>Quanto a pessoa imagina pagar, em centavos (opcional).</summary>
    public long? BudgetCents { get; }

    /// <summary>Até quando precisa (opcional).</summary>
    public DateTime? NeededByUtc { get; }

    public DemandVisibility Visibility { get; }
    public DemandStatus Status { get; private set; }

    /// <summary>A oferta escolhida, depois de aceita.</summary>
    public Guid? AcceptedOfferId { get; private set; }

    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Só quem pediu e quem ofereceu veem a oferta; para os outros, ela não existe.</summary>
    public bool IsOfferVisibleTo(DemandOffer offer, Guid userId) =>
        offer.DemandId == Id && (userId == CreatedByUserId || userId == offer.OfferedByUserId);

    /// <summary>
    /// Vai para <paramref name="to"/> se o status atual estiver em <paramref name="from"/>
    /// (usado pelos repositórios na troca atômica). Devolve se mudou.
    /// </summary>
    public bool TryMove(IReadOnlyCollection<DemandStatus> from, DemandStatus to, Guid? acceptedOfferId, DateTime nowUtc)
    {
        if (!from.Contains(Status))
        {
            return false;
        }

        Status = to;
        if (to == DemandStatus.Accepted)
        {
            AcceptedOfferId = acceptedOfferId;
        }

        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>Escolhe a oferta. Só um pedido aberto aceita oferta.</summary>
    public void AcceptOffer(Guid offerId, DateTime nowUtc)
    {
        if (Status != DemandStatus.Active)
            throw new InvalidOperationException("Only an open demand can accept an offer.");
        AcceptedOfferId = offerId;
        Status = DemandStatus.Accepted;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Confirma que foi atendido (depois de aceitar uma oferta).</summary>
    public void Fulfill(DateTime nowUtc)
    {
        if (Status != DemandStatus.Accepted)
            throw new InvalidOperationException("Only an accepted demand can be fulfilled.");
        Status = DemandStatus.Fulfilled;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Cancela um pedido que ainda não foi atendido.</summary>
    public void Cancel(DateTime nowUtc)
    {
        if (Status is not (DemandStatus.Active or DemandStatus.Accepted))
            throw new InvalidOperationException("Only an open or accepted demand can be cancelled.");
        Status = DemandStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
    }
}
