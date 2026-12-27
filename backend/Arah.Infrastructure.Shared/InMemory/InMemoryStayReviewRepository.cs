using Arah.Application.Interfaces;
using Arah.Domain.Stays;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de IStayReviewRepository.</summary>
public sealed class InMemoryStayReviewRepository : IStayReviewRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryStayReviewRepository(InMemorySharedStore store) => _store = store;

    private object Gate => _store.StayReviews;

    public Task<bool> TryAddAsync(StayReview review, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            if (_store.StayReviews.Any(r => r.RequestId == review.RequestId)) return Task.FromResult(false);
            _store.StayReviews.Add(review);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<StayReview>> ListAsync(
        Guid listingId, IReadOnlyCollection<Guid> excludedAuthorIds, int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(
            reviews => reviews
                .Where(r => r.ListingId == listingId && !excludedAuthorIds.Contains(r.AuthorUserId))
                .OrderByDescending(r => r.CreatedAtUtc)
                .ThenBy(r => r.Id),
            skip, take);

    public Task<IReadOnlyDictionary<Guid, StayRating>> RatingsAsync(
        IReadOnlyCollection<Guid> listingIds, IReadOnlyCollection<Guid> excludedAuthorIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlyDictionary<Guid, StayRating> ratings = _store.StayReviews
                .Where(r => listingIds.Contains(r.ListingId) && !excludedAuthorIds.Contains(r.AuthorUserId))
                .GroupBy(r => r.ListingId)
                .ToDictionary(g => g.Key, g => new StayRating(g.Average(r => r.Rating), g.Count()));
            return Task.FromResult(ratings);
        }
    }

    public Task<IReadOnlySet<Guid>> ReviewedAsync(IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            IReadOnlySet<Guid> reviewed = _store.StayReviews.Select(r => r.RequestId).Where(requestIds.Contains).ToHashSet();
            return Task.FromResult(reviewed);
        }
    }

    public Task<IReadOnlyList<StayReview>> ListByAuthorAsync(Guid authorUserId, int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(
            reviews => reviews.Where(r => r.AuthorUserId == authorUserId).OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id), skip, take);

    public Task ClearAsync(Guid authorUserId, CancellationToken cancellationToken)
    {
        lock (Gate)
        {
            _store.StayReviews.RemoveAll(r => r.AuthorUserId == authorUserId);
        }

        return Task.CompletedTask;
    }

    private Task<IReadOnlyList<StayReview>> PageAsync(
        Func<IEnumerable<StayReview>, IOrderedEnumerable<StayReview>> wanted, int skip, int take)
    {
        lock (Gate)
        {
            IReadOnlyList<StayReview> page = wanted(_store.StayReviews).Skip(skip).Take(take).ToList();
            return Task.FromResult(page);
        }
    }
}
