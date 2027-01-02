using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryNotificationInboxRepository : INotificationInboxRepository
{
    private readonly InMemoryDataStore _dataStore;

    public InMemoryNotificationInboxRepository(InMemoryDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public Task AddAsync(UserNotification notification, CancellationToken cancellationToken)
    {
        _dataStore.UserNotifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<UserNotification>> ListByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var notifications = _dataStore.UserNotifications
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToList();

        return Task.FromResult<IReadOnlyList<UserNotification>>(notifications);
    }

    public Task<IReadOnlyList<UserNotification>> ListUnreadOrSinceAsync(
        Guid userId, IReadOnlyCollection<string> kinds, DateTime sinceUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UserNotification>>(_dataStore.UserNotifications
            .Where(n => n.UserId == userId && kinds.Contains(n.Kind) && (n.ReadAtUtc is null || n.CreatedAtUtc > sinceUtc))
            .ToList());

    public Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        const int maxInt32 = int.MaxValue;
        var count = _dataStore.UserNotifications
            .Count(notification => notification.UserId == userId);
        return Task.FromResult(count > maxInt32 ? maxInt32 : count);
    }

    public Task<bool> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        DateTime readAtUtc,
        CancellationToken cancellationToken)
    {
        var notification = _dataStore.UserNotifications
            .FirstOrDefault(item => item.Id == notificationId && item.UserId == userId);

        if (notification is null)
        {
            return Task.FromResult(false);
        }

        if (notification.ReadAtUtc is null)
        {
            var updated = notification with { ReadAtUtc = readAtUtc };
            var index = _dataStore.UserNotifications.IndexOf(notification);
            if (index >= 0)
            {
                _dataStore.UserNotifications[index] = updated;
            }
        }

        return Task.FromResult(true);
    }

    public Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTime readAtUtc,
        CancellationToken cancellationToken)
    {
        var updated = 0;
        for (var index = 0; index < _dataStore.UserNotifications.Count; index++)
        {
            var notification = _dataStore.UserNotifications[index];
            if (notification.UserId != userId || notification.ReadAtUtc is not null)
            {
                continue;
            }

            _dataStore.UserNotifications[index] = notification with { ReadAtUtc = readAtUtc };
            updated++;
        }

        return Task.FromResult(updated);
    }

    public Task<int> CountUnreadByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var count = _dataStore.UserNotifications
            .Count(notification => notification.UserId == userId && notification.ReadAtUtc is null);
        return Task.FromResult(count);
    }
}
