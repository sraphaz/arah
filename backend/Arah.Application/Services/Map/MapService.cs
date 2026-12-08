using Arah.Domain.Membership;
using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Domain.Geo;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;

namespace Arah.Application.Services;

public sealed class MapService
{
    private readonly MapEntityCacheService? _mapEntityCache;
    private readonly IMapRepository _mapRepository;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IAuditLogger _auditLogger;
    private readonly UserBlockCacheService? _userBlockCache;
    private readonly IUserBlockRepository _userBlockRepository;
    private readonly IMapEntityRelationRepository _relationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CacheInvalidationService? _cacheInvalidation;
    private readonly DataSources.TerritoryDataSourceService? _dataSources;

    public MapService(
        IMapRepository mapRepository,
        AccessEvaluator accessEvaluator,
        IAuditLogger auditLogger,
        IUserBlockRepository userBlockRepository,
        IMapEntityRelationRepository relationRepository,
        IUnitOfWork unitOfWork,
        MapEntityCacheService? mapEntityCache = null,
        UserBlockCacheService? userBlockCache = null,
        CacheInvalidationService? cacheInvalidation = null,
        DataSources.TerritoryDataSourceService? dataSources = null)
    {
        _mapRepository = mapRepository;
        _dataSources = dataSources;
        _accessEvaluator = accessEvaluator;
        _auditLogger = auditLogger;
        _userBlockRepository = userBlockRepository;
        _relationRepository = relationRepository;
        _unitOfWork = unitOfWork;
        _mapEntityCache = mapEntityCache;
        _userBlockCache = userBlockCache;
        _cacheInvalidation = cacheInvalidation;
    }

    public async Task<IReadOnlyList<MapEntity>> ListEntitiesAsync(
        Guid territoryId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var entities = _mapEntityCache is not null
            ? await _mapEntityCache.GetEntitiesByTerritoryAsync(territoryId, cancellationToken)
            : await _mapRepository.ListByTerritoryAsync(territoryId, cancellationToken);
        var blockedUserIds = userId is null
            ? Array.Empty<Guid>()
            : _userBlockCache is not null
                ? await _userBlockCache.GetBlockedUserIdsAsync(userId.Value, cancellationToken)
                : await _userBlockRepository.GetBlockedUserIdsAsync(userId.Value, cancellationToken);

        var visibleEntities = blockedUserIds.Count == 0
            ? entities
            : entities.Where(entity => !blockedUserIds.Contains(entity.CreatedByUserId)).ToList();
        visibleEntities = await WithoutDisabledSourcesAsync(territoryId, visibleEntities, cancellationToken);

        if (userId is null)
        {
            return visibleEntities
                .Where(entity => entity.Visibility == MapEntityVisibility.Public)
                .ToList();
        }

        // A curadoria precisa ver as sugestões dos outros para validá-las, mesmo sem ser moradora
        // (curador visitante ou administrador do sistema).
        var seesAll = await _accessEvaluator.IsResidentAsync(userId.Value, territoryId, cancellationToken)
            || await _accessEvaluator.HasCapabilityAsync(userId.Value, territoryId, MembershipCapabilityType.Curator, cancellationToken);

        return seesAll
            ? visibleEntities.ToList()
            : visibleEntities.Where(entity => IsVisibleToVisitor(entity, userId.Value)).ToList();
    }

    /// <summary>
    /// Sugestões importadas de uma fonte que a curadoria desligou somem do mapa (continuam no banco
    /// e voltam se a fonte for religada). O que já foi validado fica (passou a ser da comunidade), e o que
    /// uma pessoa sugeriu e a fonte também tinha continua aparecendo.
    /// </summary>
    private async Task<IReadOnlyList<MapEntity>> WithoutDisabledSourcesAsync(
        Guid territoryId,
        IReadOnlyList<MapEntity> entities,
        CancellationToken cancellationToken)
    {
        if (entities.Count == 0)
        {
            return entities;
        }

        var hidden = await HiddenSeededIdsAsync(territoryId, cancellationToken);
        return hidden.Count == 0
            ? entities
            : entities.Where(entity => !IsHiddenSeeded(entity, hidden)).ToList();
    }

    private async Task<IReadOnlySet<Guid>> HiddenSeededIdsAsync(Guid territoryId, CancellationToken cancellationToken) =>
        _dataSources is null
            ? new HashSet<Guid>()
            : await _dataSources.GetHiddenMapEntityIdsAsync(territoryId, cancellationToken);

    private static bool IsHiddenSeeded(MapEntity entity, IReadOnlySet<Guid> hidden) =>
        hidden.Count > 0
        && entity.Status == MapEntityStatus.Suggested
        && entity.CreatedByUserId == DataSources.TerritoryDataSourceService.SeedingUserId
        && hidden.Contains(entity.Id);

    /// <summary>
    /// Visitante vê o que é público e o que ele mesmo sugeriu: a sugestão nasce só para moradores e,
    /// sem isso, quem sugeriu via "cadastrado" e o ponto sumia do mapa.
    /// </summary>
    private static bool IsVisibleToVisitor(MapEntity entity, Guid userId) =>
        entity.Visibility == MapEntityVisibility.Public || entity.CreatedByUserId == userId;

    public async Task<PagedResult<MapEntity>> ListEntitiesPagedAsync(
        Guid territoryId,
        Guid? userId,
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        // Cache não é usado em métodos paginados pois a paginação no repositório é mais eficiente
        // Primeiro buscamos a página do repositório, depois aplicamos filtros
        // Sugestões de fonte desligada saem antes de paginar e de contar (senão a página vem curta e o total, errado).
        var hidden = await HiddenSeededIdsAsync(territoryId, cancellationToken);
        var entitiesPaged = hidden.Count == 0
            ? await _mapRepository.ListByTerritoryPagedAsync(territoryId, pagination.Skip, pagination.Take, cancellationToken)
            : (await _mapRepository.ListByTerritoryAsync(territoryId, cancellationToken))
                .Where(entity => !IsHiddenSeeded(entity, hidden))
                .OrderByDescending(entity => entity.CreatedAtUtc)
                .Skip(pagination.Skip)
                .Take(pagination.Take)
                .ToList();

        var blockedUserIds = userId is null
            ? Array.Empty<Guid>()
            : _userBlockCache is not null
                ? await _userBlockCache.GetBlockedUserIdsAsync(userId.Value, cancellationToken)
                : await _userBlockRepository.GetBlockedUserIdsAsync(userId.Value, cancellationToken);

        var visibleEntities = blockedUserIds.Count == 0
            ? entitiesPaged
            : entitiesPaged.Where(entity => !blockedUserIds.Contains(entity.CreatedByUserId)).ToList();

        IReadOnlyList<MapEntity> filtered;
        if (userId is null)
        {
            filtered = visibleEntities
                .Where(entity => entity.Visibility == MapEntityVisibility.Public)
                .ToList();
        }
        else
        {
            var isResident = await _accessEvaluator.IsResidentAsync(userId.Value, territoryId, cancellationToken);
            filtered = isResident
                ? visibleEntities.ToList()
                : visibleEntities.Where(entity => IsVisibleToVisitor(entity, userId.Value)).ToList();
        }

        // Para contagem total, precisamos buscar todos (mas apenas a contagem)
        // Nota: Isso pode ser otimizado no futuro com um método de contagem que aplica os mesmos filtros
        var allEntities = await _mapRepository.ListByTerritoryAsync(territoryId, cancellationToken);
        var allVisible = allEntities
            .Where(entity => !blockedUserIds.Contains(entity.CreatedByUserId) && !IsHiddenSeeded(entity, hidden))
            .ToList();

        var allFiltered = userId is null
            ? allVisible.Where(entity => entity.Visibility == MapEntityVisibility.Public).ToList()
            : await _accessEvaluator.IsResidentAsync(userId.Value, territoryId, cancellationToken)
                ? allVisible.ToList()
                : allVisible.Where(entity => IsVisibleToVisitor(entity, userId.Value)).ToList();

        const int maxInt32 = int.MaxValue;
        var count = allFiltered.Count;
        var totalCount = count > maxInt32 ? maxInt32 : count;

        return new PagedResult<MapEntity>(filtered, pagination.PageNumber, pagination.PageSize, totalCount);
    }

    public async Task<Result<MapEntity>> SuggestAsync(
        Guid territoryId,
        Guid userId,
        string name,
        string category,
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
        {
            return Result<MapEntity>.Failure("Name and category are required.");
        }

        if (!GeoCoordinate.IsValid(latitude, longitude))
        {
            return Result<MapEntity>.Failure("Invalid latitude/longitude.");
        }

        var entity = new MapEntity(
            Guid.NewGuid(),
            territoryId,
            userId,
            name,
            category,
            latitude,
            longitude,
            MapEntityStatus.Suggested,
            MapEntityVisibility.ResidentsOnly,
            0,
            DateTime.UtcNow);

        await _mapRepository.AddAsync(entity, cancellationToken);

        await _auditLogger.LogAsync(
            new Models.AuditEntry("map.suggested", userId, territoryId, entity.Id, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        // Invalidate cache when map entity is created
        _mapEntityCache?.InvalidateTerritoryEntities(territoryId);
        _cacheInvalidation?.InvalidateMapEntityCache(territoryId);

        return Result<MapEntity>.Success(entity);
    }

    public async Task<Result<MapEntityRelation>> RelateAsync(
        Guid territoryId,
        Guid entityId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var entity = await _mapRepository.GetByIdAsync(entityId, cancellationToken);
        if (entity is null || entity.TerritoryId != territoryId)
        {
            return Result<MapEntityRelation>.Failure("Entity not found.");
        }

        var isResident = await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        if (!isResident)
        {
            return Result<MapEntityRelation>.Failure("Only residents can relate to entities.");
        }

        var exists = await _relationRepository.ExistsAsync(userId, entityId, cancellationToken);
        if (exists)
        {
            return Result<MapEntityRelation>.Failure("Relation already exists.");
        }

        var relation = new MapEntityRelation(userId, entityId, DateTime.UtcNow);
        await _relationRepository.AddAsync(relation, cancellationToken);

        await _auditLogger.LogAsync(
            new Models.AuditEntry("map.related", userId, territoryId, entityId, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<MapEntityRelation>.Success(relation);
    }

    public async Task<bool> ValidateAsync(
        Guid territoryId,
        Guid entityId,
        Guid curatorId,
        MapEntityStatus status,
        CancellationToken cancellationToken)
    {
        var entity = await _mapRepository.GetByIdAsync(entityId, cancellationToken);
        if (entity is null || entity.TerritoryId != territoryId)
        {
            return false;
        }

        await _mapRepository.UpdateStatusAsync(entityId, status, cancellationToken);

        await _auditLogger.LogAsync(
            new Models.AuditEntry($"map.{status.ToString().ToLowerInvariant()}", curatorId, territoryId, entityId, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        // Invalidate cache when map entity status changes
        _mapEntityCache?.InvalidateTerritoryEntities(territoryId);
        _cacheInvalidation?.InvalidateMapEntityCache(territoryId);

        return true;
    }

    public async Task<OperationResult> ConfirmAsync(
        Guid territoryId,
        Guid entityId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var entity = await _mapRepository.GetByIdAsync(entityId, cancellationToken);
        if (entity is null || entity.TerritoryId != territoryId)
        {
            return OperationResult.Failure("Entity not found.");
        }

        var isResident = await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        if (!isResident)
        {
            return OperationResult.Failure("Only residents can confirm entities.");
        }

        await _mapRepository.IncrementConfirmationAsync(entityId, cancellationToken);

        await _auditLogger.LogAsync(
            new Models.AuditEntry("map.confirmed", userId, territoryId, entityId, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }
}
