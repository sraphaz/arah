namespace Arah.Api.Contracts.Notifications;

/// <summary>Resultado de "marcar todas como lidas": quantas notificações mudaram.</summary>
public sealed record NotificationsReadAllResponse(int Updated);

/// <summary>Quantas notificações ainda não foram lidas.</summary>
public sealed record NotificationsUnreadCountResponse(int Count);
