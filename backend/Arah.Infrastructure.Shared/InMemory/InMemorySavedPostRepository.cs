using Arah.Application.Interfaces;
using Arah.Domain.Users;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Implementação InMemory de ISavedPostRepository usando InMemorySharedStore.</summary>
public sealed class InMemorySavedPostRepository : ISavedPostRepository
{
    private readonly InMemorySharedStore _store;

    public InMemorySavedPostRepository(InMemorySharedStore store) => _store = store;

    public Task AddAsync(SavedPost savedPost, CancellationToken cancellationToken)
    {
        lock (_store.SavedPosts)
        {
            if (!_store.SavedPosts.Any(s => s.UserId == savedPost.UserId && s.PostId == savedPost.PostId))
            {
                _store.SavedPosts.Add(savedPost);
            }
        }

        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        lock (_store.SavedPosts)
        {
            _store.SavedPosts.RemoveAll(s => s.UserId == userId && s.PostId == postId);
        }

        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Guid userId, Guid postId, CancellationToken cancellationToken)
    {
        lock (_store.SavedPosts)
        {
            return Task.FromResult(_store.SavedPosts.Any(s => s.UserId == userId && s.PostId == postId));
        }
    }

    public Task<IReadOnlyList<SavedPost>> ListByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (_store.SavedPosts)
        {
            IReadOnlyList<SavedPost> list = _store.SavedPosts
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.SavedAtUtc)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }
}
