using Arah.Application.Interfaces;
using Arah.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Chat.Infrastructure.Postgres;

public sealed class PostgresChatMessageRepository : IChatMessageRepository
{
    private readonly ChatDbContext _dbContext;

    public PostgresChatMessageRepository(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ChatMessage?> GetByIdAsync(Guid messageId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.ChatMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);

        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<ChatMessage>> ListByConversationAsync(
        Guid conversationId,
        DateTime? beforeCreatedAtUtc,
        Guid? beforeMessageId,
        int limit,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId);

        if (beforeCreatedAtUtc.HasValue && beforeMessageId.HasValue)
        {
            query = query.Where(m =>
                m.CreatedAtUtc < beforeCreatedAtUtc.Value ||
                (m.CreatedAtUtc == beforeCreatedAtUtc.Value && m.Id.CompareTo(beforeMessageId.Value) < 0));
        }

        var records = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task AddAsync(ChatMessage message, CancellationToken cancellationToken)
    {
        _dbContext.ChatMessages.Add(message.ToRecord());
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ChatMessage>> ListBySenderAsync(Guid senderUserId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.ChatMessages.AsNoTracking()
            .Where(m => m.SenderUserId == senderUserId)
            .OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }
}
