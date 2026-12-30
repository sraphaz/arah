using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Stays;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Uma avaliação com o nome de quem escreveu.</summary>
public sealed record StayReviewView(StayReview Review, string AuthorDisplayName);

public sealed record StayReviewPage(IReadOnlyList<StayReviewView> Items, bool HasMore);

/// <summary>
/// Avaliações da hospedagem (FASE18): escreve quem teve a estadia aceita, depois da saída; lê quem vê a hospedagem.
/// O que veio de quem a pessoa bloqueou não aparece para ela, nem entra na nota que ela vê.
/// </summary>
public sealed class StayReviewService
{
    private readonly IStayReviewRepository _reviews;
    private readonly IStayRepository _requests;
    private readonly StayService _stays;
    private readonly IUserBlockRepository _blocks;
    private readonly IUserRepository _users;

    public StayReviewService(
        IStayReviewRepository reviews,
        IStayRepository requests,
        StayService stays,
        IUserBlockRepository blocks,
        IUserRepository users)
    {
        _reviews = reviews;
        _requests = requests;
        _stays = stays;
        _blocks = blocks;
        _users = users;
    }

    /// <summary>O hóspede avalia a estadia, uma vez. Vale mesmo com a hospedagem já pausada.</summary>
    public async Task<CommunityResult<StayReviewView>> AddAsync(
        Guid userId, Guid requestId, int rating, string? comment, CancellationToken cancellationToken)
    {
        var request = await _requests.GetRequestAsync(requestId, cancellationToken);
        if (request is null || (request.GuestUserId != userId && request.HostUserId != userId))
        {
            return CommunityResult<StayReviewView>.Fail(CommunityError.NotFound, "Stay request not found.");
        }

        if (request.GuestUserId != userId)
        {
            return CommunityResult<StayReviewView>.Fail(CommunityError.Forbidden, "Only the guest reviews the stay.");
        }

        var now = DateTime.UtcNow;
        if (!request.CanReview(DateOnly.FromDateTime(now)))
        {
            return CommunityResult<StayReviewView>.Fail(CommunityError.Conflict, "This stay cannot be reviewed now.");
        }

        StayReview review;
        try
        {
            review = new StayReview(Guid.NewGuid(), request.Id, request.ListingId, userId, rating, comment, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<StayReviewView>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (!await _reviews.TryAddAsync(review, cancellationToken))
        {
            return CommunityResult<StayReviewView>.Fail(CommunityError.Conflict, "You already reviewed this stay.");
        }

        var author = await _users.GetByIdAsync(userId, cancellationToken);
        return CommunityResult<StayReviewView>.Ok(new StayReviewView(review, author?.DisplayName ?? string.Empty));
    }

    /// <summary>As avaliações de uma hospedagem que a pessoa consegue ver, mais recentes primeiro.</summary>
    public async Task<CommunityResult<StayReviewPage>> ListAsync(
        Guid userId, Guid listingId, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var seen = await _stays.GetListingAsync(userId, listingId, cancellationToken);
        if (!seen.IsSuccess)
        {
            return CommunityResult<StayReviewPage>.Fail(seen.Error!.Value, seen.Message ?? "Stay not found.");
        }

        var (skip, size) = StayService.Page(pageNumber, pageSize);
        if (skip is null)
        {
            return CommunityResult<StayReviewPage>.Ok(new StayReviewPage(Array.Empty<StayReviewView>(), false));
        }

        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        var rows = await _reviews.ListAsync(listingId, blocked.ToList(), skip.Value, size + 1, cancellationToken);
        var page = rows.Take(size).ToList();
        var names = (await _users.ListByIdsAsync(page.Select(r => r.AuthorUserId).Distinct().ToList(), cancellationToken))
            .ToDictionary(u => u.Id, u => u.DisplayName);
        var views = page.Select(r => new StayReviewView(r, names.GetValueOrDefault(r.AuthorUserId) ?? string.Empty)).ToList();
        return CommunityResult<StayReviewPage>.Ok(new StayReviewPage(views, rows.Count > size));
    }

    /// <summary>A nota de cada hospedagem, como a pessoa a vê. Sem avaliação, não vem.</summary>
    public async Task<IReadOnlyDictionary<Guid, StayRating>> RatingsAsync(
        Guid userId, IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken)
    {
        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        return await _reviews.RatingsAsync(listingIds, blocked.ToList(), cancellationToken);
    }

    /// <summary>Quais destes pedidos a pessoa pode avaliar agora.</summary>
    public async Task<IReadOnlySet<Guid>> ReviewableAsync(
        Guid userId, IEnumerable<StayRequest> requests, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var open = requests.Where(r => r.GuestUserId == userId && r.CanReview(today)).Select(r => r.Id).ToHashSet();
        if (open.Count > 0)
        {
            open.ExceptWith(await _reviews.ReviewedAsync(open, cancellationToken));
        }

        return open;
    }
}
