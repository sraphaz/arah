using Arah.Application.Services;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Media;
using Arah.Domain.Media;

namespace Arah.Application.Services.Media;

/// <summary>Uma foto ou vídeo de um pedido, oferta, hospedagem ou compra coletiva.</summary>
public sealed record EntityMediaItem(Guid Id, string Url, MediaType Type, string MimeType);

/// <summary>
/// Quem pode trocar as fotos de um dono e em que território ele vive. Com <paramref name="MaxPhotos"/>, o dono
/// aceita só fotos, até esse número (sem passar do limite do território).
/// </summary>
public sealed record MediaOwnerAccess(Guid TerritoryId, bool CanEdit, int? MaxPhotos = null);

/// <summary>
/// Cada funcionalidade diz quem é dono das suas fotos (quem pediu, quem hospeda, quem organiza).
/// Assim o serviço de mídia não conhece Demandas, Hospedagem nem Compra coletiva.
/// </summary>
public interface IMediaOwnerResolver
{
    MediaOwnerType OwnerType { get; }

    /// <summary>null quando o dono não existe.</summary>
    Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken);
}

/// <summary>
/// Fotos e vídeos ligados a pedidos, ofertas, hospedagens e compras coletivas (FASE10).
/// Reaproveita o upload de <c>api/v1/media/upload</c> e os limites de mídia do território
/// (os mesmos do marketplace: até 10 itens, 1 vídeo de até 50 MB por padrão).
/// </summary>
public sealed class EntityMediaService
{
    private readonly IMediaAssetRepository _assets;
    private readonly IMediaAttachmentRepository _attachments;
    private readonly IMediaStorageService _storage;
    private readonly TerritoryMediaConfigService _config;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediaOwnerLock _ownerLock;
    private readonly IReadOnlyDictionary<MediaOwnerType, IMediaOwnerResolver> _resolvers;

    public EntityMediaService(
        IMediaAssetRepository assets,
        IMediaAttachmentRepository attachments,
        IMediaStorageService storage,
        TerritoryMediaConfigService config,
        IUnitOfWork unitOfWork,
        IMediaOwnerLock ownerLock,
        IEnumerable<IMediaOwnerResolver> resolvers)
    {
        _assets = assets;
        _attachments = attachments;
        _storage = storage;
        _config = config;
        _unitOfWork = unitOfWork;
        _ownerLock = ownerLock;
        _resolvers = resolvers.ToDictionary(r => r.OwnerType);
    }

    /// <summary>Os tipos de dono que aceitam fotos por aqui (os que têm um resolvedor registrado).</summary>
    public bool Supports(MediaOwnerType ownerType) => _resolvers.ContainsKey(ownerType);

    /// <summary>
    /// Troca as fotos do dono pela lista, nesta ordem (a primeira é a capa). Lista vazia tira todas.
    /// Só quem é dono edita; fotos novas precisam ter sido enviadas pela própria pessoa,
    /// as que já estavam ligadas podem ficar. Duas trocas do mesmo dono nunca se somam: vale a última.
    /// </summary>
    public async Task<CommunityResult<IReadOnlyList<EntityMediaItem>>> ReplaceAsync(
        MediaOwnerType ownerType,
        Guid ownerId,
        Guid userId,
        IReadOnlyCollection<Guid> mediaIds,
        CancellationToken cancellationToken)
    {
        if (!_resolvers.TryGetValue(ownerType, out var resolver))
            return CommunityResult<IReadOnlyList<EntityMediaItem>>.Fail(CommunityError.NotFound, "Media owner not supported.");

        return await _ownerLock.WhileLockedAsync(
            ownerType, ownerId, () => ReplaceLockedAsync(resolver, ownerId, userId, mediaIds, cancellationToken), cancellationToken);
    }

    /// <summary>Com o dono travado: confere a permissão e os arquivos, grava e devolve a lista gravada.</summary>
    private async Task<CommunityResult<IReadOnlyList<EntityMediaItem>>> ReplaceLockedAsync(
        IMediaOwnerResolver resolver,
        Guid ownerId,
        Guid userId,
        IReadOnlyCollection<Guid> mediaIds,
        CancellationToken cancellationToken)
    {
        var ownerType = resolver.OwnerType;
        var access = await resolver.ResolveAsync(ownerId, userId, cancellationToken);
        if (access is null)
            return CommunityResult<IReadOnlyList<EntityMediaItem>>.Fail(CommunityError.NotFound, "Owner not found.");
        if (!access.CanEdit)
            return CommunityResult<IReadOnlyList<EntityMediaItem>>.Fail(CommunityError.Forbidden, "Only the owner can change the photos.");

        var ids = mediaIds.Where(id => id != Guid.Empty).Distinct().ToList();
        var current = await _attachments.ListByOwnerAsync(ownerType, ownerId, cancellationToken);
        var attached = current.Select(a => a.MediaAssetId).ToHashSet();

        var check = await ValidateAsync(access, userId, ids, attached, cancellationToken);
        if (check is not null)
            return CommunityResult<IReadOnlyList<EntityMediaItem>>.Fail(CommunityError.Invalid, check);

        await _attachments.DeleteByOwnerAsync(ownerType, ownerId, cancellationToken);
        var now = DateTime.UtcNow;
        for (var i = 0; i < ids.Count; i++)
        {
            await _attachments.AddAsync(new MediaAttachment(Guid.NewGuid(), ids[i], ownerType, ownerId, i, now), cancellationToken);
        }
        await _unitOfWork.CommitAsync(cancellationToken);

        var listed = await ListAsync(ownerType, new[] { ownerId }, cancellationToken);
        return CommunityResult<IReadOnlyList<EntityMediaItem>>.Ok(
            listed.TryGetValue(ownerId, out var items) ? items : Array.Empty<EntityMediaItem>());
    }

    /// <summary>As fotos de vários donos de uma vez (para listas), em ordem; quem não tem fotos fica de fora.</summary>
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>>> ListAsync(
        MediaOwnerType ownerType,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, IReadOnlyList<EntityMediaItem>>();
        var distinctOwners = ownerIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinctOwners.Count == 0) return result;

        var attachments = await _attachments.ListByOwnersAsync(ownerType, distinctOwners, cancellationToken);
        if (attachments.Count == 0) return result;

        var assets = (await _assets.ListByIdsAsync(attachments.Select(a => a.MediaAssetId).Distinct().ToList(), cancellationToken))
            .Where(a => !a.IsDeleted)
            .ToDictionary(a => a.Id);

        var urls = new Dictionary<Guid, string>();
        foreach (var asset in assets.Values)
        {
            urls[asset.Id] = await _storage.GetUrlAsync(asset.StorageKey, null, cancellationToken);
        }

        foreach (var group in attachments.GroupBy(a => a.OwnerId))
        {
            var items = group
                .OrderBy(a => a.DisplayOrder)
                .Where(a => assets.ContainsKey(a.MediaAssetId))
                .Select(a =>
                {
                    var asset = assets[a.MediaAssetId];
                    return new EntityMediaItem(asset.Id, urls[asset.Id], asset.MediaType, asset.MimeType);
                })
                .ToList();
            if (items.Count > 0) result[group.Key] = items;
        }

        return result;
    }

    /// <summary>Mensagem do problema, ou null quando está tudo certo.</summary>
    private async Task<string?> ValidateAsync(
        MediaOwnerAccess access,
        Guid userId,
        IReadOnlyList<Guid> ids,
        IReadOnlySet<Guid> alreadyAttached,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return null;

        var limits = await _config.GetEffectiveContentLimitsAsync(access.TerritoryId, MediaContentType.Marketplace, cancellationToken);
        if (access.MaxPhotos is { } maxPhotos && ids.Count > maxPhotos)
            return $"Maximum {maxPhotos} photos.";
        if (ids.Count > limits.MaxMediaCount)
            return $"Maximum {limits.MaxMediaCount} photos or videos.";

        var assets = await _assets.ListByIdsAsync(ids, cancellationToken);
        if (assets.Count != ids.Count || assets.Any(a => a.IsDeleted))
            return "One or more photos were not found.";
        if (assets.Any(a => a.UploadedByUserId != userId && !alreadyAttached.Contains(a.Id)))
            return "One or more photos do not belong to you.";

        var images = assets.Where(a => a.MediaType == MediaType.Image).ToList();
        var videos = assets.Where(a => a.MediaType == MediaType.Video).ToList();
        if (assets.Any(a => a.MediaType is not (MediaType.Image or MediaType.Video)))
            return "Only photos and videos are allowed here.";
        if (access.MaxPhotos is not null && videos.Count > 0)
            return "Only photos are allowed here.";
        if (images.Count > 0 && !limits.ImagesEnabled)
            return "Photos are not enabled in this territory.";
        if (videos.Count > 0 && !limits.VideosEnabled)
            return "Videos are not enabled in this territory.";
        if (videos.Count > limits.MaxVideoCount)
            return $"Maximum {limits.MaxVideoCount} video(s).";
        if (images.Any(i => i.SizeBytes > limits.MaxImageSizeBytes))
            return $"Photo size exceeds {limits.MaxImageSizeBytes / (1024 * 1024)}MB.";
        if (videos.Any(v => v.SizeBytes > limits.MaxVideoSizeBytes))
            return $"Video size exceeds {limits.MaxVideoSizeBytes / (1024 * 1024)}MB.";
        if (limits.AllowedVideoMimeTypes is { Count: > 0 } allowed &&
            videos.Any(v => !allowed.Contains(v.MimeType, StringComparer.OrdinalIgnoreCase)))
            return "This video format is not allowed.";

        return null;
    }
}
