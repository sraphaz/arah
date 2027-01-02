using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Modules.Notifications.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Notifications.Infrastructure.Postgres;

public sealed class PostgresNotificationInboxRepository : INotificationInboxRepository
{
    private readonly NotificationsDbContext _dbContext;

    public PostgresNotificationInboxRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(UserNotification notification, CancellationToken cancellationToken)
    {
        _dbContext.UserNotifications.Add(new UserNotificationRecord
        {
            Id = notification.Id,
            UserId = notification.UserId,
            Title = notification.Title,
            Body = notification.Body,
            Kind = notification.Kind,
            DataJson = notification.DataJson,
            CreatedAtUtc = notification.CreatedAtUtc,
            ReadAtUtc = notification.ReadAtUtc,
            SourceOutboxId = notification.SourceOutboxId
        });

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<UserNotification>> ListByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var records = await _dbContext.UserNotifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return records.Select(ToModel).ToList();
    }

    public async Task<IReadOnlyList<UserNotification>> ListUnreadOrSinceAsync(
        Guid userId, IReadOnlyCollection<string> kinds, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var records = await _dbContext.UserNotifications
            .AsNoTracking()
            .Where(n => n.UserId == userId && kinds.Contains(n.Kind) && (n.ReadAtUtc == null || n.CreatedAtUtc > sinceUtc))
            .ToListAsync(cancellationToken);

        return records.Select(ToModel).ToList();
    }

    private static UserNotification ToModel(UserNotificationRecord record) => new(
        record.Id,
        record.UserId,
        record.Title,
        record.Body,
        record.Kind,
        record.DataJson,
        record.CreatedAtUtc,
        record.ReadAtUtc,
        record.SourceOutboxId);

    public async Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        const int maxInt32 = int.MaxValue;
        var count = await _dbContext.UserNotifications
            .Where(notification => notification.UserId == userId)
            .CountAsync(cancellationToken);
        return count > maxInt32 ? maxInt32 : (int)count;
    }

    public async Task<bool> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        DateTime readAtUtc,
        CancellationToken cancellationToken)
    {
        var record = await _dbContext.UserNotifications
            .FirstOrDefaultAsync(
                notification => notification.Id == notificationId && notification.UserId == userId,
                cancellationToken);

        if (record is null)
        {
            return false;
        }

        if (record.ReadAtUtc is null)
        {
            record.ReadAtUtc = readAtUtc;
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTime readAtUtc,
        CancellationToken cancellationToken)
    {
        // Rastreado: a gravação acontece no CommitAsync da unidade de trabalho.
        var unread = await _dbContext.UserNotifications
            .Where(notification => notification.UserId == userId && notification.ReadAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var record in unread)
        {
            record.ReadAtUtc = readAtUtc;
        }

        return unread.Count;
    }

    public Task<int> CountUnreadByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _dbContext.UserNotifications
            .Where(notification => notification.UserId == userId && notification.ReadAtUtc == null)
            .CountAsync(cancellationToken);
    }
}
