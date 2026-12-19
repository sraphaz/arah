using System.Collections.Concurrent;
using Arah.Application.Interfaces;

namespace Arah.Application.Services.Users;

/// <summary>Itens salvos em memória (testes e ambiente sem Postgres).</summary>
public sealed class SavedStoreItemMemory : ISavedStoreItemStore
{
    private readonly ConcurrentDictionary<(Guid UserId, Guid ItemId), SavedStoreItemEntry> _items = new();

    public Task SaveAsync(Guid userId, Guid itemId, Guid territoryId, DateTime savedAtUtc, CancellationToken cancellationToken)
    {
        _items.TryAdd((userId, itemId), new SavedStoreItemEntry(itemId, territoryId, savedAtUtc));
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        _items.TryRemove((userId, itemId), out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SavedStoreItemEntry>> ListAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        IReadOnlyList<SavedStoreItemEntry> list = _items
            .Where(kv => kv.Key.UserId == userId)
            .Select(kv => kv.Value)
            .OrderByDescending(e => e.SavedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToList();
        return Task.FromResult(list);
    }
}
