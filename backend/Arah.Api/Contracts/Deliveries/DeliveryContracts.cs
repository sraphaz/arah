namespace Arah.Api.Contracts.Deliveries;

/// <summary>Pedir uma entrega. Size: Small | Medium | Large. FeeCents: quanto paga ao entregador (vazio: a combinar).</summary>
public sealed record CreateDeliveryRequest(
    Guid TerritoryId,
    string? Pickup,
    string? Dropoff,
    string? Description,
    string? Size,
    long? FeeCents);

/// <summary>Ser entregador. Vehicle: OnFoot | Bicycle | Motorcycle | Car.</summary>
public sealed record CourierRequest(Guid TerritoryId, string? Vehicle, bool IsAvailable);

public sealed record CourierResponse(Guid TerritoryId, string Vehicle, bool IsAvailable);

public sealed record DeliveryPersonResponse(Guid UserId, string DisplayName);

/// <summary>
/// Um pedido de entrega. Status: Open | Accepted | PickedUp | Delivered | Cancelled.
/// IsRequester/IsCourier dizem o papel de quem olha; CanAccept vale para entregadores disponíveis.
/// </summary>
public sealed record DeliveryResponse(
    Guid Id,
    Guid TerritoryId,
    string Pickup,
    string Dropoff,
    string Description,
    string Size,
    long? FeeCents,
    string Status,
    DeliveryPersonResponse Requester,
    DeliveryPersonResponse? Courier,
    string? CourierVehicle,
    bool IsRequester,
    bool IsCourier,
    DateTime CreatedAtUtc,
    DateTime? AcceptedAtUtc,
    DateTime? PickedUpAtUtc,
    DateTime? DeliveredAtUtc);

/// <summary>Onde o entregador está agora.</summary>
public sealed record ShareCourierLocationRequest(double? Latitude, double? Longitude);

/// <summary>A última posição que o entregador mandou, e quando.</summary>
public sealed record CourierLocationResponse(double Latitude, double Longitude, DateTime AtUtc);

public sealed record ListDeliveriesResponse(IReadOnlyList<DeliveryResponse> Items, bool HasMore);
