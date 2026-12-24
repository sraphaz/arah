using Arah.Domain.Demands;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Pedido do território (tabela demands, FASE19).</summary>
public sealed class DemandRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DemandKind Kind { get; set; }

    /// <summary>Procuro (1) ou ofereço (2).</summary>
    public DemandDirection Direction { get; set; } = DemandDirection.Need;
    public string? Wants { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Category { get; set; }
    public long? BudgetCents { get; set; }
    public DateTime? NeededByUtc { get; set; }
    public DemandVisibility Visibility { get; set; }
    public DemandStatus Status { get; set; }
    public Guid? AcceptedOfferId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Oferta para um pedido (tabela demand_offers, FASE19).</summary>
public sealed class DemandOfferRecord
{
    public Guid Id { get; set; }
    public Guid DemandId { get; set; }
    public Guid OfferedByUserId { get; set; }
    public string Message { get; set; } = string.Empty;
    public long? PriceCents { get; set; }
    public string? Availability { get; set; }
    public long? CounterPriceCents { get; set; }
    public string? CounterAvailability { get; set; }
    public DateTime? CounterProposedAtUtc { get; set; }
    public DemandOfferStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
