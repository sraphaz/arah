namespace Arah.Application.Events;

/// <summary>Tipos de aviso de pedidos e ofertas.</summary>
public enum DemandNotificationKind
{
    /// <summary>Para quem pediu: chegou uma oferta.</summary>
    OfferReceived,

    /// <summary>Para quem ofereceu: a oferta foi escolhida.</summary>
    OfferAccepted,

    /// <summary>Para quem ofereceu: a oferta não foi escolhida.</summary>
    OfferDeclined,

    /// <summary>Para quem ofereceu: o pedido foi cancelado.</summary>
    DemandCancelled
}

/// <summary>Aviso para uma pessoa sobre um pedido (FASE19).</summary>
public sealed record DemandNotificationEvent(
    Guid RecipientUserId,
    DemandNotificationKind Kind,
    Guid DemandId,
    Guid TerritoryId,
    string DemandTitle,
    DateTime OccurredAtUtc,
    bool IsOfferPost = false,
    bool IsTradePost = false) : IAppEvent;
