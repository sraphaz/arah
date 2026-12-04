using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Arah.Domain.Feed;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Post guardado com o que a lista de Salvos mostra.</summary>
public sealed record SavedPostSummary(
    Guid PostId,
    Guid TerritoryId,
    string Title,
    string? AuthorDisplayName,
    DateTime SavedAtUtc);

/// <summary>Resultado de guardar um post.</summary>
public enum SavePostOutcome
{
    Saved,
    PostNotFound
}

/// <summary>Uma página de Salvos e se ainda há mais depois dela.</summary>
public sealed record SavedPostPage(IReadOnlyList<SavedPostSummary> Items, bool HasMore);

/// <summary>
/// Salvos no servidor: o marcador do card vale em qualquer aparelho da pessoa.
/// Só entra (e só aparece) o post que a pessoa poderia ver no feed: publicado,
/// público ou de território onde ela mora, e de autor que ela não bloqueou.
/// </summary>
public sealed class SavedPostService
{
    public const int MaxPageSize = 100;

    /// <summary>Até onde a lista vai (100 páginas cheias); além disso, página vazia.</summary>
    public const int MaxOffset = 10_000;

    private const int ScanBatchSize = 200;

    private readonly ISavedPostRepository _savedPostRepository;
    private readonly IFeedRepository _feedRepository;
    private readonly IUserRepository _userRepository;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserBlockRepository _userBlockRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SavedPostService(
        ISavedPostRepository savedPostRepository,
        IFeedRepository feedRepository,
        IUserRepository userRepository,
        AccessEvaluator accessEvaluator,
        IUserBlockRepository userBlockRepository,
        IUnitOfWork unitOfWork)
    {
        _savedPostRepository = savedPostRepository;
        _feedRepository = feedRepository;
        _userRepository = userRepository;
        _accessEvaluator = accessEvaluator;
        _userBlockRepository = userBlockRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<SavePostOutcome> SaveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        var post = await _feedRepository.GetPostAsync(postId, cancellationToken);
        var blocked = await _userBlockRepository.GetBlockedUserIdsAsync(userId, cancellationToken);
        var residency = new Dictionary<Guid, bool>();
        if (post is null || !await CanSeeAsync(userId, post, blocked, residency, cancellationToken))
        {
            // Quem não pode ver o post não descobre que ele existe.
            return SavePostOutcome.PostNotFound;
        }

        await _savedPostRepository.AddAsync(
            new SavedPost(userId, postId, post.TerritoryId, DateTime.UtcNow),
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return SavePostOutcome.Saved;
    }

    public async Task RemoveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        await _savedPostRepository.RemoveAsync(userId, postId, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Mais recentes primeiro. A página conta só o que a pessoa pode ver: post
    /// apagado, oculto, de quem ela bloqueou ou só para moradores de onde ela
    /// não mora (mais) fica de fora e não ocupa lugar na página.
    /// </summary>
    public async Task<SavedPostPage> ListAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        if (skip > MaxOffset)
        {
            return new SavedPostPage(Array.Empty<SavedPostSummary>(), false);
        }

        // Uma a mais que o fim da página diz se há próxima.
        var needed = (int)skip + size + 1;
        var blocked = await _userBlockRepository.GetBlockedUserIdsAsync(userId, cancellationToken);
        var residency = new Dictionary<Guid, bool>();
        var authors = new Dictionary<Guid, string?>();
        var visible = new List<SavedPostSummary>();
        var rawOffset = 0;
        while (visible.Count < needed)
        {
            var batch = await _savedPostRepository.ListByUserAsync(userId, rawOffset, ScanBatchSize, cancellationToken);
            rawOffset += batch.Count;
            foreach (var item in batch)
            {
                var post = await _feedRepository.GetPostAsync(item.PostId, cancellationToken);
                if (post is null || !await CanSeeAsync(userId, post, blocked, residency, cancellationToken))
                {
                    continue;
                }

                if (!authors.TryGetValue(post.AuthorUserId, out var authorName))
                {
                    authorName = (await _userRepository.GetByIdAsync(post.AuthorUserId, cancellationToken))?.DisplayName;
                    authors[post.AuthorUserId] = authorName;
                }

                visible.Add(new SavedPostSummary(item.PostId, item.TerritoryId, post.Title, authorName, item.SavedAtUtc));
                if (visible.Count >= needed)
                {
                    break;
                }
            }

            if (batch.Count < ScanBatchSize)
            {
                break;
            }
        }

        var items = visible.Skip((int)skip).Take(size).ToList();
        return new SavedPostPage(items, visible.Count > skip + size);
    }

    /// <summary>A mesma regra do feed para um post publicado.</summary>
    private async Task<bool> CanSeeAsync(
        Guid userId,
        CommunityPost post,
        IReadOnlyCollection<Guid> blockedAuthors,
        Dictionary<Guid, bool> residency,
        CancellationToken cancellationToken)
    {
        if (post.Status != PostStatus.Published || blockedAuthors.Contains(post.AuthorUserId))
        {
            return false;
        }

        if (post.Visibility == PostVisibility.Public)
        {
            return true;
        }

        if (!residency.TryGetValue(post.TerritoryId, out var isResident))
        {
            isResident = await _accessEvaluator.IsResidentAsync(userId, post.TerritoryId, cancellationToken);
            residency[post.TerritoryId] = isResident;
        }

        return isResident;
    }
}
