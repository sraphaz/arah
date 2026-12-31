using Arah.Domain.Deliveries;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Entregador do território (tabela courier_profiles, FASE21).</summary>
public sealed class CourierProfileRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid UserId { get; set; }
    public CourierVehicle Vehicle { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Pedido de entrega (tabela delivery_requests, FASE21).</summary>
public sealed class DeliveryRequestRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid RequesterUserId { get; set; }
    public Guid? CourierUserId { get; set; }
    public string Pickup { get; set; } = string.Empty;
    public string Dropoff { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DeliverySize Size { get; set; }
    public long? FeeCents { get; set; }
    public DeliveryStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? PickedUpAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    /// <summary>Última posição do entregador, só durante a corrida; null se ele não a mostra.</summary>
    public double? CourierLatitude { get; set; }
    public double? CourierLongitude { get; set; }
    public DateTime? CourierLocatedAtUtc { get; set; }
}
