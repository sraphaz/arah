using Arah.Application.Models;

namespace Arah.Application.Interfaces;

public interface INotificationInboxRepository
{
    Task AddAsync(UserNotification notification, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserNotification>> ListByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken);
    Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, DateTime readAtUtc, CancellationToken cancellationToken);

    /// <summary>Marca como lidas todas as notificações ainda não lidas do usuário; devolve quantas mudaram.</summary>
    Task<int> MarkAllAsReadAsync(Guid userId, DateTime readAtUtc, CancellationToken cancellationToken);

    /// <summary>Quantas notificações do usuário ainda não foram lidas.</summary>
    Task<int> CountUnreadByUserAsync(Guid userId, CancellationToken cancellationToken);
}
