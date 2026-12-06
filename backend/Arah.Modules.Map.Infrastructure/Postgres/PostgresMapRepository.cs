using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arah.Modules.Map.Infrastructure.Postgres;

public sealed class PostgresMapRepository : IMapRepository
{
    private readonly MapDbContext _dbContext;

    public PostgresMapRepository(MapDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MapEntity>> ListByTerritoryAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.MapEntities
            .AsNoTracking()
            .Where(entity => entity.TerritoryId == territoryId)
            .ToListAsync(cancellationToken);
        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<MapEntity?> GetByIdAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.MapEntities
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == entityId, cancellationToken);
        return record?.ToDomain();
    }

    public Task AddAsync(MapEntity entity, CancellationToken cancellationToken)
    {
        _dbContext.MapEntities.Add(entity.ToRecord());
        return Task.CompletedTask;
    }

    public async Task UpdateStatusAsync(Guid entityId, MapEntityStatus status, CancellationToken cancellationToken)
    {
        var record = await _dbContext.MapEntities
            .FirstOrDefaultAsync(e => e.Id == entityId, cancellationToken);

        if (record is null)
        {
            return;
        }

        record.Status = status;
        // Lugar validado pela curadoria vira lugar oficial: aparece para todos (a sugestão nasce só para
        // moradores). Sem isso, o visitante nunca via nem os lugares aprovados.
        if (status == MapEntityStatus.Validated)
        {
            record.Visibility = MapEntityVisibility.Public;
        }
        else if (status == MapEntityStatus.Rejected)
        {
            // Recusado depois de validado não pode continuar público.
            record.Visibility = MapEntityVisibility.ResidentsOnly;
        }
    }

    public async Task IncrementConfirmationAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.MapEntities
            .FirstOrDefaultAsync(e => e.Id == entityId, cancellationToken);

        if (record is null)
        {
            return;
        }

        const int maxInt32 = int.MaxValue;
        if (record.ConfirmationCount < maxInt32)
        {
            record.ConfirmationCount += 1;
        }
    }

    public async Task<IReadOnlyList<MapEntity>> ListByTerritoryPagedAsync(
        Guid territoryId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var records = await _dbContext.MapEntities
            .AsNoTracking()
            .Where(entity => entity.TerritoryId == territoryId)
            .OrderByDescending(entity => entity.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<int> CountByTerritoryAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        const int maxInt32 = int.MaxValue;
        var count = await _dbContext.MapEntities
            .Where(entity => entity.TerritoryId == territoryId)
            .CountAsync(cancellationToken);
        return count > maxInt32 ? maxInt32 : (int)count;
    }

    public async Task<IReadOnlyList<MapEntity>> ListByCreatorAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.MapEntities.AsNoTracking()
            .Where(e => e.CreatedByUserId == userId)
            .OrderBy(e => e.CreatedAtUtc).ThenBy(e => e.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }
}
