namespace Arah.Domain.Users;

/// <summary>
/// Post que a pessoa guardou para ler depois (marcador do card), igual em qualquer aparelho.
/// </summary>
public sealed class SavedPost
{
    public SavedPost(Guid userId, Guid postId, Guid territoryId, DateTime savedAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (postId == Guid.Empty)
        {
            throw new ArgumentException("Post ID is required.", nameof(postId));
        }

        UserId = userId;
        PostId = postId;
        TerritoryId = territoryId;
        SavedAtUtc = savedAtUtc;
    }

    public Guid UserId { get; }
    public Guid PostId { get; }
    public Guid TerritoryId { get; }
    public DateTime SavedAtUtc { get; }
}
