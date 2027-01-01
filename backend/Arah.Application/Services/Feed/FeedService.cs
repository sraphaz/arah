using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Connections;
using Arah.Domain.Feed;

namespace Arah.Application.Services;

/// <summary>
/// Service for managing feed operations. Delegates to specialized services for creation, interactions, and filtering.
/// </summary>
public sealed class FeedService
{
    private readonly IFeedRepository _feedRepository;
    private readonly PostCreationService _postCreationService;
    private readonly PostInteractionService _postInteractionService;
    private readonly PostFilterService _postFilterService;
    private readonly InterestFilterService? _interestFilterService;
    private readonly IAcceptedConnectionsProvider? _acceptedConnectionsProvider;

    public FeedService(
        IFeedRepository feedRepository,
        PostCreationService postCreationService,
        PostInteractionService postInteractionService,
        PostFilterService postFilterService,
        InterestFilterService? interestFilterService = null,
        IAcceptedConnectionsProvider? acceptedConnectionsProvider = null)
    {
        _feedRepository = feedRepository;
        _postCreationService = postCreationService;
        _postInteractionService = postInteractionService;
        _postFilterService = postFilterService;
        _interestFilterService = interestFilterService;
        _acceptedConnectionsProvider = acceptedConnectionsProvider;
    }

    public async Task<IReadOnlyList<CommunityPost>> ListForTerritoryAsync(
        Guid territoryId,
        Guid? userId,
        Guid? mapEntityId,
        Guid? assetId,
        bool filterByInterests = false,
        bool prioritizeConnections = false,
        CancellationToken cancellationToken = default)
    {
        var posts = await _feedRepository.ListByTerritoryAsync(territoryId, cancellationToken);
        var filtered = await _postFilterService.FilterPostsAsync(posts, territoryId, userId, mapEntityId, assetId, cancellationToken);

        // Aplicar filtro de interesses se solicitado e se serviço disponível
        if (filterByInterests && _interestFilterService is not null && userId.HasValue)
        {
            filtered = await _interestFilterService.FilterFeedByInterestsAsync(
                filtered,
                userId.Value,
                territoryId,
                cancellationToken);
        }

        if (prioritizeConnections && _acceptedConnectionsProvider is not null && userId.HasValue)
        {
            filtered = await PrioritizeByConnectionsAsync(filtered, userId.Value, cancellationToken);
        }

        return filtered;
    }

    public async Task<Common.PagedResult<CommunityPost>> ListForTerritoryPagedAsync(
        Guid territoryId,
        Guid? userId,
        Guid? mapEntityId,
        Guid? assetId,
        Common.PaginationParameters pagination,
        bool filterByInterests = false,
        bool prioritizeConnections = false,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await _feedRepository.CountByTerritoryAsync(territoryId, cancellationToken);
        var posts = await _feedRepository.ListByTerritoryPagedAsync(territoryId, pagination.Skip, pagination.Take, cancellationToken);
        var filtered = await _postFilterService.FilterPostsAsync(posts, territoryId, userId, mapEntityId, assetId, cancellationToken);

        // Aplicar filtro de interesses se solicitado e se serviço disponível
        if (filterByInterests && _interestFilterService is not null && userId.HasValue)
        {
            filtered = await _interestFilterService.FilterFeedByInterestsAsync(
                filtered,
                userId.Value,
                territoryId,
                cancellationToken);
        }

        if (prioritizeConnections && _acceptedConnectionsProvider is not null && userId.HasValue)
        {
            filtered = await PrioritizeByConnectionsAsync(filtered, userId.Value, cancellationToken);
        }

        return new Common.PagedResult<CommunityPost>(filtered, pagination.PageNumber, pagination.PageSize, totalCount);
    }

    private async Task<IReadOnlyList<CommunityPost>> PrioritizeByConnectionsAsync(
        IReadOnlyList<CommunityPost> posts,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (_acceptedConnectionsProvider is null) return posts;

        var connectionIds = await _acceptedConnectionsProvider.GetAcceptedConnectionUserIdsAsync(userId, cancellationToken);
        var connectionSet = connectionIds.ToHashSet();

        var fromConnections = posts.Where(p => connectionSet.Contains(p.AuthorUserId)).OrderByDescending(p => p.CreatedAtUtc).ToList();
        var fromOthers = posts.Where(p => !connectionSet.Contains(p.AuthorUserId)).OrderByDescending(p => p.CreatedAtUtc).ToList();

        return fromConnections.Concat(fromOthers).ToList();
    }

    public Task<IReadOnlyList<CommunityPost>> ListForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _feedRepository.ListByAuthorAsync(userId, cancellationToken);
    }

    public async Task<Common.PagedResult<CommunityPost>> ListForUserPagedAsync(
        Guid userId,
        Common.PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var totalCount = await _feedRepository.CountByAuthorAsync(userId, cancellationToken);
        var posts = await _feedRepository.ListByAuthorPagedAsync(userId, pagination.Skip, pagination.Take, cancellationToken);

        return new Common.PagedResult<CommunityPost>(posts, pagination.PageNumber, pagination.PageSize, totalCount);
    }

    public Task<Result<CommunityPost>> CreatePostAsync(
        Guid territoryId,
        Guid userId,
        string title,
        string content,
        PostType type,
        PostVisibility visibility,
        PostStatus status,
        Guid? mapEntityId,
        IReadOnlyCollection<Models.GeoAnchorInput>? geoAnchors,
        IReadOnlyCollection<Guid>? assetIds,
        IReadOnlyCollection<Guid>? mediaIds,
        CancellationToken cancellationToken,
        IReadOnlyCollection<string>? tags = null)
    {
        return _postCreationService.CreatePostAsync(
            territoryId, userId, title, content, type, visibility, status,
            mapEntityId, geoAnchors, assetIds, mediaIds, cancellationToken, tags);
    }

    public Task<bool> LikeAsync(
        Guid territoryId,
        Guid postId,
        string actorId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        return _postInteractionService.LikeAsync(territoryId, postId, actorId, userId, cancellationToken);
    }

    public Task<OperationResult> CommentAsync(
        Guid territoryId,
        Guid postId,
        Guid userId,
        string content,
        CancellationToken cancellationToken)
    {
        return _postInteractionService.CommentAsync(territoryId, postId, userId, content, cancellationToken);
    }

    public Task<OperationResult> ShareAsync(
        Guid territoryId,
        Guid postId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _postInteractionService.ShareAsync(territoryId, postId, userId, cancellationToken);
    }

    public Task<int> GetLikeCountAsync(Guid postId, CancellationToken cancellationToken)
    {
        return _feedRepository.GetLikeCountAsync(postId, cancellationToken);
    }

    public Task<int> GetShareCountAsync(Guid postId, CancellationToken cancellationToken)
    {
        return _feedRepository.GetShareCountAsync(postId, cancellationToken);
    }

    public Task<IReadOnlyDictionary<Guid, PostCounts>> GetCountsByPostIdsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken)
    {
        return _feedRepository.GetCountsByPostIdsAsync(postIds, cancellationToken);
    }

    public async Task<Common.PagedResult<PostComment>> ListCommentsForPostPagedAsync(
        Guid territoryId,
        Guid postId,
        Common.PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var post = await _feedRepository.GetPostAsync(postId, cancellationToken);
        if (post is null || post.TerritoryId != territoryId)
        {
            return new Common.PagedResult<PostComment>(Array.Empty<PostComment>(), pagination.PageNumber, pagination.PageSize, 0);
        }

        var totalCount = await _feedRepository.CountCommentsByPostIdAsync(postId, cancellationToken);
        var comments = await _feedRepository.ListCommentsByPostIdPagedAsync(
            postId,
            pagination.Skip,
            pagination.Take,
            cancellationToken);

        return new Common.PagedResult<PostComment>(comments, pagination.PageNumber, pagination.PageSize, totalCount);
    }

    /// <summary>O post, se existe e a pessoa pode vê-lo no feed (ou é dela); senão null, como se não existisse.</summary>
    public async Task<CommunityPost?> GetVisiblePostAsync(Guid postId, Guid? userId, CancellationToken cancellationToken)
    {
        var post = await _feedRepository.GetPostAsync(postId, cancellationToken);
        return post is not null && await _postFilterService.CanViewAsync(post, userId, cancellationToken) ? post : null;
    }

    public Task<CommunityPost?> GetPostAsync(Guid postId, CancellationToken cancellationToken)
    {
        return _feedRepository.GetPostAsync(postId, cancellationToken);
    }

    public Task DeletePostAsync(Guid postId, CancellationToken cancellationToken)
    {
        return _feedRepository.DeletePostAsync(postId, cancellationToken);
    }
}
