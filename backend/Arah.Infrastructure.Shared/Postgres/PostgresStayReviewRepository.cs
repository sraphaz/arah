using Arah.Application.Interfaces;
using Arah.Domain.Stays;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Implementação Postgres de IStayReviewRepository. Cada mudança é uma instrução só.</summary>
public sealed class PostgresStayReviewRepository : IStayReviewRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresStayReviewRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public async Task<bool> TryAddAsync(StayReview review, CancellationToken cancellationToken)
    {
        // Índice único em RequestId: a segunda avaliação da mesma estadia não entra, nem com dois toques ao mesmo tempo.
        // FOR SHARE na linha da pessoa: a exclusão da conta espera esta gravação (e a apaga depois) ou vem antes, e aí
        // nada é gravado.
        var added = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO stay_reviews ("Id", "RequestId", "ListingId", "AuthorUserId", "Rating", "Comment", "CreatedAtUtc")
            SELECT {review.Id}, {review.RequestId}, {review.ListingId}, u."Id", {review.Rating}, {review.Comment}::text, {review.CreatedAtUtc}
            FROM users u
            WHERE u."Id" = {review.AuthorUserId} AND NOT starts_with(u."ExternalId", {User.DeletedExternalIdPrefix})
            FOR SHARE
            ON CONFLICT ("RequestId") DO NOTHING
            """,
            cancellationToken);
        return added == 1;
    }

    public Task<IReadOnlyList<StayReview>> ListAsync(
        Guid listingId, IReadOnlyCollection<Guid> excludedAuthorIds, int skip, int take, CancellationToken cancellationToken)
    {
        var excluded = excludedAuthorIds.ToList();
        return PageAsync(
            _dbContext.StayReviews
                .Where(r => r.ListingId == listingId && !excluded.Contains(r.AuthorUserId))
                .OrderByDescending(r => r.CreatedAtUtc)
                .ThenBy(r => r.Id),
            skip, take, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, StayRating>> RatingsAsync(
        IReadOnlyCollection<Guid> listingIds, IReadOnlyCollection<Guid> excludedAuthorIds, CancellationToken cancellationToken)
    {
        var (ids, excluded) = (listingIds.ToList(), excludedAuthorIds.ToList());
        var rows = await _dbContext.StayReviews
            .Where(r => ids.Contains(r.ListingId) && !excluded.Contains(r.AuthorUserId))
            .GroupBy(r => r.ListingId)
            .Select(g => new { ListingId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.ListingId, r => new StayRating(r.Average, r.Count));
    }

    public async Task<IReadOnlySet<Guid>> ReviewedAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken)
    {
        var ids = requestIds.ToList();
        var reviewed = await _dbContext.StayReviews
            .Where(r => ids.Contains(r.RequestId))
            .Select(r => r.RequestId)
            .ToListAsync(cancellationToken);
        return reviewed.ToHashSet();
    }

    public Task<IReadOnlyList<StayReview>> ListByAuthorAsync(Guid authorUserId, int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(
            _dbContext.StayReviews.Where(r => r.AuthorUserId == authorUserId).OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id),
            skip, take, cancellationToken);

    public Task ClearAsync(Guid authorUserId, CancellationToken cancellationToken) =>
        _dbContext.StayReviews.Where(r => r.AuthorUserId == authorUserId).ExecuteDeleteAsync(cancellationToken);

    private static async Task<IReadOnlyList<StayReview>> PageAsync(
        IOrderedQueryable<StayReviewRecord> wanted, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await wanted.Skip(skip).Take(take).AsNoTracking().ToListAsync(cancellationToken);
        return records
            .Select(r => new StayReview(r.Id, r.RequestId, r.ListingId, r.AuthorUserId, r.Rating, r.Comment, r.CreatedAtUtc))
            .ToList();
    }
}
