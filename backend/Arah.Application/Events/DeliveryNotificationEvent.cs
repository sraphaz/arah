namespace Arah.Application.Events;

/// <summary>Tipos de aviso das entregas (FASE21).</summary>
public enum DeliveryNotificationKind
{
    /// <summary>Para entregadores disponíveis: há um pedido novo.</summary>
    NewRequest,

    /// <summary>Para quem pediu: um entregador aceitou.</summary>
    Accepted,

    /// <summary>Para quem pediu: retirado, a caminho.</summary>
    PickedUp,

    /// <summary>Para quem pediu: entregue.</summary>
    Delivered,

    /// <summary>Para quem pediu: o entregador desistiu; o pedido voltou a ficar aberto.</summary>
    Released,

    /// <summary>Para o entregador: quem pediu cancelou.</summary>
    Cancelled
}

/// <summary>Aviso para uma pessoa sobre uma entrega.</summary>
public sealed record DeliveryNotificationEvent(
    Guid RecipientUserId,
    DeliveryNotificationKind Kind,
    Guid RequestId,
    Guid TerritoryId,
    string Pickup,
    string Dropoff,
    DateTime OccurredAtUtc) : IAppEvent;
