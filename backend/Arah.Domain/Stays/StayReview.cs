namespace Arah.Domain.Stays;

/// <summary>
/// Avaliação de quem se hospedou (FASE18): nota de 1 a 5 e um comentário opcional, uma por estadia.
/// <see cref="StayRequest.CanReview"/> diz quando.
/// </summary>
public sealed class StayReview
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MaxCommentLength = 1000;

    public StayReview(Guid id, Guid requestId, Guid listingId, Guid authorUserId, int rating, string? comment, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (requestId == Guid.Empty) throw new ArgumentException("Stay request is required.", nameof(requestId));
        if (listingId == Guid.Empty) throw new ArgumentException("Listing is required.", nameof(listingId));
        if (authorUserId == Guid.Empty) throw new ArgumentException("Author is required.", nameof(authorUserId));
        if (rating is < MinRating or > MaxRating)
            throw new ArgumentException($"Rating must be between {MinRating} and {MaxRating}.", nameof(rating));
        comment = comment?.Trim();
        if (comment is { Length: > MaxCommentLength })
            throw new ArgumentException($"Comment must have at most {MaxCommentLength} characters.", nameof(comment));

        Id = id;
        RequestId = requestId;
        ListingId = listingId;
        AuthorUserId = authorUserId;
        Rating = rating;
        Comment = string.IsNullOrEmpty(comment) ? null : comment;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    /// <summary>A estadia avaliada.</summary>
    public Guid RequestId { get; }

    public Guid ListingId { get; }
    public Guid AuthorUserId { get; }
    public int Rating { get; }
    public string? Comment { get; }
    public DateTime CreatedAtUtc { get; }
}
