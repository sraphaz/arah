namespace Arah.Domain.Deliveries;

/// <summary>Como o entregador se desloca.</summary>
public enum CourierVehicle
{
    OnFoot = 1,
    Bicycle = 2,
    Motorcycle = 3,
    Car = 4
}

/// <summary>Tamanho do que vai ser levado.</summary>
public enum DeliverySize
{
    /// <summary>Cabe na mão ou numa sacola.</summary>
    Small = 1,

    /// <summary>Uma caixa ou várias sacolas.</summary>
    Medium = 2,

    /// <summary>Precisa de carro (móvel, eletrodoméstico, muitas caixas).</summary>
    Large = 3
}

/// <summary>Andamento da entrega.</summary>
public enum DeliveryStatus
{
    /// <summary>Esperando um entregador.</summary>
    Open = 1,

    /// <summary>Um entregador aceitou e vai buscar.</summary>
    Accepted = 2,

    /// <summary>Retirado; a caminho do destino.</summary>
    PickedUp = 3,

    Delivered = 4,
    Cancelled = 5
}

/// <summary>
/// Morador que se dispõe a fazer entregas no território (FASE21). Só quem está disponível vê os
/// pedidos abertos como entregador e é avisado de pedido novo.
/// </summary>
public sealed class CourierProfile
{
    public CourierProfile(
        Guid id,
        Guid territoryId,
        Guid userId,
        CourierVehicle vehicle,
        bool isAvailable,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (userId == Guid.Empty) throw new ArgumentException("User is required.", nameof(userId));
        if (!Enum.IsDefined(vehicle)) throw new ArgumentException("Invalid vehicle.", nameof(vehicle));

        Id = id;
        TerritoryId = territoryId;
        UserId = userId;
        Vehicle = vehicle;
        IsAvailable = isAvailable;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid UserId { get; }
    public CourierVehicle Vehicle { get; private set; }
    public bool IsAvailable { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Veículos que levam coisa grande.</summary>
    public bool CanCarry(DeliverySize size) => size != DeliverySize.Large || Vehicle == CourierVehicle.Car;

    public void Update(CourierVehicle vehicle, bool isAvailable, DateTime nowUtc)
    {
        if (!Enum.IsDefined(vehicle)) throw new ArgumentException("Invalid vehicle.", nameof(vehicle));
        Vehicle = vehicle;
        IsAvailable = isAvailable;
        UpdatedAtUtc = nowUtc;
    }
}

/// <summary>
/// A última posição que o entregador mandou durante a corrida, e quando. Só esta é guardada: não há trajeto.
/// </summary>
public sealed record CourierLocation
{
    public CourierLocation(double latitude, double longitude, DateTime atUtc)
    {
        // As comparações com NaN são sempre falsas: por isso a condição diz o que vale, não o que não vale.
        if (!(latitude is >= -90 and <= 90)) throw new ArgumentException("Invalid latitude.", nameof(latitude));
        if (!(longitude is >= -180 and <= 180)) throw new ArgumentException("Invalid longitude.", nameof(longitude));
        Latitude = latitude;
        Longitude = longitude;
        AtUtc = atUtc;
    }

    public double Latitude { get; }
    public double Longitude { get; }
    public DateTime AtUtc { get; }
}

/// <summary>
/// Pedido de entrega entre vizinhos (FASE21): de onde, para onde, o que e quanto paga. Um
/// entregador do território aceita, retira e entrega; quem pediu acompanha. O pagamento ainda é
/// combinado entre os dois.
/// </summary>
public sealed class DeliveryRequest
{
    public const int MaxPlaceLength = 160;
    public const int MaxDescriptionLength = 500;

    public DeliveryRequest(
        Guid id,
        Guid territoryId,
        Guid requesterUserId,
        string pickup,
        string dropoff,
        string description,
        DeliverySize size,
        long? feeCents,
        DeliveryStatus status,
        Guid? courierUserId,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        DateTime? acceptedAtUtc = null,
        DateTime? pickedUpAtUtc = null,
        DateTime? deliveredAtUtc = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (requesterUserId == Guid.Empty) throw new ArgumentException("Requester is required.", nameof(requesterUserId));
        if (!Enum.IsDefined(size)) throw new ArgumentException("Invalid size.", nameof(size));
        if (!Enum.IsDefined(status)) throw new ArgumentException("Invalid status.", nameof(status));

        pickup = pickup?.Trim() ?? string.Empty;
        dropoff = dropoff?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        if (pickup.Length == 0 || pickup.Length > MaxPlaceLength)
            throw new ArgumentException($"Pickup must have 1 to {MaxPlaceLength} characters.", nameof(pickup));
        if (dropoff.Length == 0 || dropoff.Length > MaxPlaceLength)
            throw new ArgumentException($"Dropoff must have 1 to {MaxPlaceLength} characters.", nameof(dropoff));
        if (description.Length == 0 || description.Length > MaxDescriptionLength)
            throw new ArgumentException($"Description must have 1 to {MaxDescriptionLength} characters.", nameof(description));
        if (feeCents is < 0)
            throw new ArgumentException("Fee cannot be negative.", nameof(feeCents));

        Id = id;
        TerritoryId = territoryId;
        RequesterUserId = requesterUserId;
        Pickup = pickup;
        Dropoff = dropoff;
        Description = description;
        Size = size;
        FeeCents = feeCents is 0 ? null : feeCents;
        Status = status;
        CourierUserId = courierUserId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        AcceptedAtUtc = acceptedAtUtc;
        PickedUpAtUtc = pickedUpAtUtc;
        DeliveredAtUtc = deliveredAtUtc;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid RequesterUserId { get; }
    public string Pickup { get; }
    public string Dropoff { get; }
    public string Description { get; }
    public DeliverySize Size { get; }

    /// <summary>Quanto quem pede paga ao entregador; null = a combinar.</summary>
    public long? FeeCents { get; }
    public DeliveryStatus Status { get; }
    public Guid? CourierUserId { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; }
    public DateTime? AcceptedAtUtc { get; }
    public DateTime? PickedUpAtUtc { get; }
    public DateTime? DeliveredAtUtc { get; }

    /// <summary>A corrida: do aceite à entrega. Só nela o entregador pode mostrar onde está.</summary>
    public bool IsUnderWay => Status is DeliveryStatus.Accepted or DeliveryStatus.PickedUp;

    public bool IsFinished => Status is DeliveryStatus.Delivered or DeliveryStatus.Cancelled;
}
