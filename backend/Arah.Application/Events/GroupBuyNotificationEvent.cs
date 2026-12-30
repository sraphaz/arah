namespace Arah.Application.Events;

/// <summary>Tipos de aviso da compra coletiva.</summary>
public enum GroupBuyNotificationKind
{
    /// <summary>Para quem organizou: a meta foi alcançada.</summary>
    GoalReached,

    /// <summary>Para quem entrou: o organizador fechou a compra.</summary>
    Confirmed,

    /// <summary>Para quem entrou: o organizador cancelou.</summary>
    Cancelled,

    /// <summary>Para quem entrou: com a compra fechada, o organizador disse ou mudou onde e quando retirar.</summary>
    PickupChanged
}

/// <summary>Aviso da compra coletiva (FASE17) para uma ou mais pessoas.</summary>
public sealed record GroupBuyNotificationEvent(
    IReadOnlyCollection<Guid> RecipientUserIds,
    GroupBuyNotificationKind Kind,
    Guid GroupBuyId,
    Guid TerritoryId,
    string Title,
    string? PriceLabel,
    DateTime OccurredAtUtc,
    bool NextRoundOpened = false) : IAppEvent;
