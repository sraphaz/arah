using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryMapRepository : IMapRepository
{
    private readonly InMemoryDataStore _dataStore;

    public InMemoryMapRepository(InMemoryDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public Task<IReadOnlyList<MapEntity>> ListByTerritoryAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var entities = _dataStore.MapEntities
            .Where(entity => entity.TerritoryId == territoryId)
            .ToList();

        return Task.FromResult<IReadOnlyList<MapEntity>>(entities);
    }

    public Task<MapEntity?> GetByIdAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var entity = _dataStore.MapEntities.FirstOrDefault(e => e.Id == entityId);
        return Task.FromResult(entity);
    }

    public Task AddAsync(MapEntity entity, CancellationToken cancellationToken)
    {
        _dataStore.MapEntities.Add(entity);
        return Task.CompletedTask;
    }

    public Task UpdateStatusAsync(Guid entityId, MapEntityStatus status, CancellationToken cancellationToken)
    {
        var entity = _dataStore.MapEntities.FirstOrDefault(e => e.Id == entityId);
        if (entity is null)
        {
            return Task.CompletedTask;
        }

        _dataStore.MapEntities.Remove(entity);
        var updated = new MapEntity(
            entity.Id,
            entity.TerritoryId,
            entity.CreatedByUserId,
            entity.Name,
            entity.Category,
            entity.Latitude,
            entity.Longitude,
            status,
            // Lugar validado pela curadoria vira lugar oficial: aparece para todos; recusado volta a ser só de moradores.
            status switch
            {
                MapEntityStatus.Validated => MapEntityVisibility.Public,
                MapEntityStatus.Rejected => MapEntityVisibility.ResidentsOnly,
                _ => entity.Visibility,
            },
            entity.ConfirmationCount,
            entity.CreatedAtUtc,
            entity.Kind);
        _dataStore.MapEntities.Add(updated);
        return Task.CompletedTask;
    }

    public Task IncrementConfirmationAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var entity = _dataStore.MapEntities.FirstOrDefault(e => e.Id == entityId);
        if (entity is null)
        {
            return Task.CompletedTask;
        }

        _dataStore.MapEntities.Remove(entity);
        var updated = new MapEntity(
            entity.Id,
            entity.TerritoryId,
            entity.CreatedByUserId,
            entity.Name,
            entity.Category,
            entity.Latitude,
            entity.Longitude,
            entity.Status,
            entity.Visibility,
            entity.ConfirmationCount + 1,
            entity.CreatedAtUtc,
            entity.Kind);
        _dataStore.MapEntities.Add(updated);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MapEntity>> ListByTerritoryPagedAsync(
        Guid territoryId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var entities = _dataStore.MapEntities
            .Where(entity => entity.TerritoryId == territoryId)
            .OrderByDescending(entity => entity.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToList();

        return Task.FromResult<IReadOnlyList<MapEntity>>(entities);
    }

    public Task<int> CountByTerritoryAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        const int maxInt32 = int.MaxValue;
        var count = _dataStore.MapEntities.Count(entity => entity.TerritoryId == territoryId);
        return Task.FromResult(count > maxInt32 ? maxInt32 : count);
    }

    public Task<IReadOnlyList<MapEntity>> ListByCreatorAsync(Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MapEntity>>(_dataStore.MapEntities.Where(e => e.CreatedByUserId == userId)
            .OrderBy(e => e.CreatedAtUtc).ThenBy(e => e.Id).Skip(skip).Take(take).ToList());
}
