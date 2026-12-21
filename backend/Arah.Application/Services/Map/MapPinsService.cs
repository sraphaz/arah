using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Modules.Assets.Application.Interfaces;
using Arah.Modules.Assets.Domain;
using Arah.Domain.Feed;
using Arah.Domain.Projects;
using Arah.Modules.Map.Domain;

namespace Arah.Application.Services;

/// <summary>
/// Orquestra a montagem dos pins do mapa (entidades, assets, posts, mídia, alertas, eventos)
/// de um território. Mantém a lógica fora dos controllers (Clean Architecture).
/// </summary>
public sealed class MapPinsService
{
    private readonly MapService _mapService;
    private readonly FeedService _feedService;
    private readonly EventsService _eventsService;
    private readonly TerritoryAssetService _assetService;
    private readonly ITerritoryAssetRepository _assetRepository;
    private readonly IAssetGeoAnchorRepository _assetGeoAnchorRepository;
    private readonly IPostGeoAnchorRepository _postGeoAnchorRepository;
    private readonly IProjectRepository? _projects;
    private readonly ITerritoryMembershipRepository? _memberships;

    public MapPinsService(
        MapService mapService,
        FeedService feedService,
        EventsService eventsService,
        TerritoryAssetService assetService,
        ITerritoryAssetRepository assetRepository,
        IAssetGeoAnchorRepository assetGeoAnchorRepository,
        IPostGeoAnchorRepository postGeoAnchorRepository,
        IProjectRepository? projects = null,
        ITerritoryMembershipRepository? memberships = null)
    {
        _projects = projects;
        _memberships = memberships;
        _mapService = mapService;
        _feedService = feedService;
        _eventsService = eventsService;
        _assetService = assetService;
        _assetRepository = assetRepository;
        _assetGeoAnchorRepository = assetGeoAnchorRepository;
        _postGeoAnchorRepository = postGeoAnchorRepository;
    }

    public async Task<IReadOnlyList<MapPin>> ListPinsAsync(
        Guid territoryId,
        Guid? userId,
        MapPinFilters filters,
        Guid? assetId,
        IReadOnlyList<string>? assetTypes,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? assetSubtypes = null)
    {
        var pins = new List<MapPin>();

        if (filters.Entities)
        {
            var entities = await _mapService.ListEntitiesAsync(
                territoryId,
                userId,
                cancellationToken);

            pins.AddRange(BuildEntityPins(entities));
        }

        if (filters.Assets)
        {
            var assetTypeList = assetId is null ? assetTypes : null;
            var assetSubtypeList = assetId is null ? assetSubtypes : null;
            var assets = await _assetRepository.ListAsync(
                territoryId,
                assetId,
                types: null,
                AssetStatus.Active,
                null,
                cancellationToken,
                subtypes: assetSubtypeList,
                typesOrSubtypes: assetTypeList);

            pins.AddRange(await BuildAssetPinsAsync(assets, cancellationToken));
        }

        if (filters.Posts || filters.Alerts || filters.Media)
        {
            var posts = await _feedService.ListForTerritoryAsync(
                territoryId,
                userId,
                null,
                null,
                filterByInterests: false,
                prioritizeConnections: false,
                cancellationToken);

            pins.AddRange(await BuildPostPinsAsync(posts, filters, cancellationToken));
        }

        if (filters.Events)
        {
            var events = await _eventsService.ListEventsAsync(
                territoryId,
                null,
                null,
                null,
                cancellationToken);

            pins.AddRange(BuildEventPins(events));
        }

        if (filters.Projects)
        {
            pins.AddRange(await BuildProjectPinsAsync(territoryId, userId, cancellationToken));
        }

        return pins;
    }

    public async Task<PagedResult<MapPin>> ListPinsPagedAsync(
        Guid territoryId,
        Guid? userId,
        MapPinFilters filters,
        Guid? assetId,
        IReadOnlyList<string>? assetTypes,
        PaginationParameters pagination,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? assetSubtypes = null)
    {
        // Cada tipo usa query paged com a mesma paginação da request (contrato pré-refactor).
        // Depois: merge → order by PinType → Skip/Take final. Total = tamanho do merge, não dump completo.
        var pins = new List<MapPin>();

        if (filters.Entities)
        {
            var entitiesPaged = await _mapService.ListEntitiesPagedAsync(
                territoryId,
                userId,
                pagination,
                cancellationToken);

            pins.AddRange(BuildEntityPins(entitiesPaged.Items));
        }

        if (filters.Assets)
        {
            var assetTypeList = assetId is null ? assetTypes : null;
            var assetSubtypeList = assetId is null ? assetSubtypes : null;
            var assets = await _assetRepository.ListPagedAsync(
                territoryId,
                assetId,
                types: null,
                AssetStatus.Active,
                null,
                pagination.Skip,
                pagination.Take,
                cancellationToken,
                subtypes: assetSubtypeList,
                typesOrSubtypes: assetTypeList);

            pins.AddRange(await BuildAssetPinsAsync(assets, cancellationToken));
        }

        if (filters.Posts || filters.Alerts || filters.Media)
        {
            var postsPaged = await _feedService.ListForTerritoryPagedAsync(
                territoryId,
                userId,
                null,
                null,
                pagination,
                filterByInterests: false,
                prioritizeConnections: false,
                cancellationToken);

            pins.AddRange(await BuildPostPinsAsync(postsPaged.Items, filters, cancellationToken));
        }

        if (filters.Events)
        {
            var eventsPaged = await _eventsService.ListEventsPagedAsync(
                territoryId,
                null,
                null,
                null,
                pagination,
                cancellationToken);

            pins.AddRange(BuildEventPins(eventsPaged.Items));
        }

        if (filters.Projects)
        {
            pins.AddRange(await BuildProjectPinsAsync(territoryId, userId, cancellationToken));
        }

        var ordered = pins.OrderBy(p => p.PinType).ToList();
        var pagedPins = ordered.Skip(pagination.Skip).Take(pagination.Take).ToList();

        return new PagedResult<MapPin>(pagedPins, pagination.PageNumber, pagination.PageSize, ordered.Count);
    }

    private static List<MapPin> BuildEntityPins(IEnumerable<MapEntity> entities)
    {
        return entities.Select(entity => new MapPin(
            "entity",
            entity.Latitude,
            entity.Longitude,
            entity.Name,
            null,
            null,
            null,
            null,
            entity.Id,
            entity.Status.ToString().ToUpperInvariant(),
            Kind: entity.Kind)).ToList();
    }

    private async Task<List<MapPin>> BuildAssetPinsAsync(
        IReadOnlyList<TerritoryAsset> assets,
        CancellationToken cancellationToken)
    {
        if (assets.Count == 0)
        {
            return new List<MapPin>();
        }

        var assetIds = assets.Select(asset => asset.Id).ToList();
        var anchors = await _assetGeoAnchorRepository.ListByAssetIdsAsync(assetIds, cancellationToken);
        var assetLookup = assets.ToDictionary(asset => asset.Id, asset => asset);

        return anchors.Select(anchor =>
        {
            var asset = assetLookup[anchor.AssetId];
            return new MapPin(
                "asset",
                anchor.Latitude,
                anchor.Longitude,
                asset.Name,
                asset.Id,
                null,
                null,
                null,
                null,
                asset.Status.ToString().ToUpperInvariant(),
                asset.Type,
                asset.Subtype);
        }).ToList();
    }

    private async Task<List<MapPin>> BuildPostPinsAsync(
        IReadOnlyList<CommunityPost> posts,
        MapPinFilters filters,
        CancellationToken cancellationToken)
    {
        var pins = new List<MapPin>();
        var postIds = posts.Select(post => post.Id).ToList();
        var anchors = await _postGeoAnchorRepository.ListByPostIdsAsync(postIds, cancellationToken);
        var postLookup = posts.ToDictionary(post => post.Id, post => post);

        foreach (var anchor in anchors.Where(anchor => postLookup.ContainsKey(anchor.PostId)))
        {
            var post = postLookup[anchor.PostId];
            var pinType = ResolvePostPinType(post, anchor.Type, filters.Media);

            if (pinType == "alert" && !filters.Alerts)
            {
                continue;
            }

            if (pinType == "post" && !filters.Posts)
            {
                continue;
            }

            if (pinType == "media" && !filters.Media)
            {
                continue;
            }

            pins.Add(new MapPin(
                pinType,
                anchor.Latitude,
                anchor.Longitude,
                post.Title,
                null,
                pinType is "post" or "alert" ? post.Id : null,
                pinType == "media" ? post.Id : null,
                null,
                null,
                post.Status.ToString().ToUpperInvariant()));
        }

        return pins;
    }

    /// <summary>Projetos abertos com local, só para quem é do território (a mesma regra do projeto).</summary>
    private async Task<List<MapPin>> BuildProjectPinsAsync(Guid territoryId, Guid? userId, CancellationToken cancellationToken)
    {
        if (_projects is null || _memberships is null || userId is null) return new List<MapPin>();
        if (await _memberships.GetByUserAndTerritoryAsync(userId.Value, territoryId, cancellationToken) is null)
            return new List<MapPin>();

        // O limite vale para os projetos que entram no mapa, não para a página lida:
        // percorre o território em páginas até juntar o limite (ou ler o teto de páginas).
        var eligible = new List<Project>();
        for (var page = 0; page < ProjectPinsMaxPages && eligible.Count < ProjectPinsLimit; page++)
        {
            var batch = await _projects.ListByTerritoryAsync(territoryId, page * ProjectPinsLimit, ProjectPinsLimit, cancellationToken);
            eligible.AddRange(batch.Where(p => p.IsOpen && !p.HiddenByModeration && p.Location is not null));
            if (batch.Count < ProjectPinsLimit) break;
        }

        return eligible
            .Take(ProjectPinsLimit)
            .Select(p => new MapPin(
                "project",
                p.Location!.Latitude,
                p.Location.Longitude,
                p.Title,
                null,
                null,
                null,
                null,
                null,
                p.Status.ToString().ToUpperInvariant(),
                ProjectId: p.Id))
            .ToList();
    }

    /// <summary>Até quantos projetos do território entram no mapa.</summary>
    public const int ProjectPinsLimit = 200;

    /// <summary>Teto de páginas lidas para achar projetos com local (protege territórios muito grandes).</summary>
    public const int ProjectPinsMaxPages = 10;

    private static List<MapPin> BuildEventPins(IEnumerable<EventSummary> events)
    {
        return events.Select(summary => new MapPin(
            "event",
            summary.Event.Latitude,
            summary.Event.Longitude,
            summary.Event.Title,
            null,
            null,
            null,
            summary.Event.Id,
            null,
            summary.Event.Status.ToString().ToUpperInvariant())).ToList();
    }

    private static string ResolvePostPinType(CommunityPost post, string anchorType, bool includeMedia)
    {
        if (includeMedia && anchorType.Equals("MEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return "media";
        }

        return post.Type == PostType.Alert ? "alert" : "post";
    }
}
