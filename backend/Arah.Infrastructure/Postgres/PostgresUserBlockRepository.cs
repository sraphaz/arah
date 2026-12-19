using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed class PostgresUserBlockRepository : IUserBlockRepository
{
    private readonly ArahDbContext _dbContext;

    public PostgresUserBlockRepository(ArahDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> ExistsAsync(Guid blockerUserId, Guid blockedUserId, CancellationToken cancellationToken)
    {
        return await _dbContext.UserBlocks
            .AsNoTracking()
            .AnyAsync(block =>
                block.BlockerUserId == blockerUserId &&
                block.BlockedUserId == blockedUserId,
                cancellationToken);
    }

    public Task AddAsync(UserBlock block, CancellationToken cancellationToken)
    {
        _dbContext.UserBlocks.Add(new UserBlockRecord
        {
            BlockerUserId = block.BlockerUserId,
            BlockedUserId = block.BlockedUserId,
            CreatedAtUtc = block.CreatedAtUtc
        });

        return Task.CompletedTask;
    }

    public async Task RemoveAsync(Guid blockerUserId, Guid blockedUserId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.UserBlocks
            .FirstOrDefaultAsync(block =>
                block.BlockerUserId == blockerUserId &&
                block.BlockedUserId == blockedUserId,
                cancellationToken);

        if (record is null)
        {
            return;
        }

        _dbContext.UserBlocks.Remove(record);
    }

    public async Task<IReadOnlyCollection<Guid>> GetBlockedUserIdsAsync(
        Guid blockerUserId,
        CancellationToken cancellationToken)
    {
        var blocked = await _dbContext.UserBlocks
            .AsNoTracking()
            .Where(block => block.BlockerUserId == blockerUserId)
            .Select(block => block.BlockedUserId)
            .ToListAsync(cancellationToken);

        return blocked.AsReadOnly();
    }

    public async Task<IReadOnlyCollection<Guid>> GetBlockerUserIdsAsync(Guid blockedUserId, CancellationToken cancellationToken)
    {
        var blockers = await _dbContext.UserBlocks
            .AsNoTracking()
            .Where(block => block.BlockedUserId == blockedUserId)
            .Select(block => block.BlockerUserId)
            .ToListAsync(cancellationToken);
        return blockers.AsReadOnly();
    }

    public async Task<IReadOnlyList<UserBlock>> ListByBlockerAsync(Guid blockerUserId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.UserBlocks
            .AsNoTracking()
            .Where(block => block.BlockerUserId == blockerUserId)
            .OrderByDescending(block => block.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(r => new UserBlock(r.BlockerUserId, r.BlockedUserId, r.CreatedAtUtc)).ToList();
    }
}
