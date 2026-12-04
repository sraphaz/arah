using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Implementação Postgres de ISavedPostRepository usando SharedDbContext.</summary>
public sealed class PostgresSavedPostRepository : ISavedPostRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresSavedPostRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    /// <summary>
    /// Guarda direto no banco, sem ler antes: dois PUT ao mesmo tempo não
    /// colidem na chave (o segundo não faz nada).
    /// </summary>
    public async Task AddAsync(SavedPost savedPost, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO saved_posts ("UserId", "PostId", "TerritoryId", "SavedAtUtc")
            VALUES ({savedPost.UserId}, {savedPost.PostId}, {savedPost.TerritoryId}, {savedPost.SavedAtUtc})
            ON CONFLICT ("UserId", "PostId") DO NOTHING
            """,
            cancellationToken);
    }

    /// <summary>
    /// Apaga direto no banco: tirar o que já não está lá (ou que outro DELETE
    /// acabou de tirar) não é erro.
    /// </summary>
    public async Task RemoveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        await _dbContext.SavedPosts
            .Where(s => s.UserId == userId && s.PostId == postId)
            .ExecuteDeleteAsync(cancellationToken);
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
