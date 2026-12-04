using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Implementação Postgres de ISavedPostRepository usando SharedDbContext.</summary>
public sealed class PostgresSavedPostRepository : ISavedPostRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresSavedPostRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public async Task AddAsync(SavedPost savedPost, CancellationToken cancellationToken)
    {
        var exists = await _dbContext.SavedPosts
            .AnyAsync(s => s.UserId == savedPost.UserId && s.PostId == savedPost.PostId, cancellationToken);
        if (!exists)
        {
            _dbContext.SavedPosts.Add(savedPost.ToRecord());
        }
    }

    public async Task RemoveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.SavedPosts
            .FirstOrDefaultAsync(s => s.UserId == userId && s.PostId == postId, cancellationToken);
        if (record is not null)
        {
            _dbContext.SavedPosts.Remove(record);
        }
    }

    public Task<bool> ExistsAsync(Guid userId, Guid postId, CancellationToken cancellationToken) =>
        _dbContext.SavedPosts.AsNoTracking().AnyAsync(s => s.UserId == userId && s.PostId == postId, cancellationToken);

    public async Task<IReadOnlyList<SavedPost>> ListByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.SavedPosts
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SavedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }
}
