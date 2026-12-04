using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Arah.Domain.Feed;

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

/// <summary>
/// Salvos no servidor: o marcador do card vale em qualquer aparelho da pessoa.
/// </summary>
public sealed class SavedPostService
{
    public const int MaxPageSize = 100;

    private readonly ISavedPostRepository _savedPostRepository;
    private readonly IFeedRepository _feedRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SavedPostService(
        ISavedPostRepository savedPostRepository,
        IFeedRepository feedRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _savedPostRepository = savedPostRepository;
        _feedRepository = feedRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<SavePostOutcome> SaveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        var post = await _feedRepository.GetPostAsync(postId, cancellationToken);
        if (post is null || post.Status != PostStatus.Published)
        {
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
    /// Mais recentes primeiro. Posts que saíram do ar (apagados ou ocultos) não aparecem.
    /// </summary>
    public async Task<IReadOnlyList<SavedPostSummary>> ListAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Max(pageNumber, 1) - 1) * size;
        var saved = await _savedPostRepository.ListByUserAsync(userId, skip, size, cancellationToken);

        var result = new List<SavedPostSummary>(saved.Count);
        var authors = new Dictionary<Guid, string?>();
        foreach (var item in saved)
        {
            var post = await _feedRepository.GetPostAsync(item.PostId, cancellationToken);
            if (post is null || post.Status != PostStatus.Published)
            {
                continue;
            }

            if (!authors.TryGetValue(post.AuthorUserId, out var authorName))
            {
                authorName = (await _userRepository.GetByIdAsync(post.AuthorUserId, cancellationToken))?.DisplayName;
                authors[post.AuthorUserId] = authorName;
            }

            result.Add(new SavedPostSummary(item.PostId, item.TerritoryId, post.Title, authorName, item.SavedAtUtc));
        }

        return result;
    }
}
