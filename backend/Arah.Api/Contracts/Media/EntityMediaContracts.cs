using Arah.Application.Services.Media;

namespace Arah.Api.Contracts.Media;

/// <summary>Uma foto ou vídeo de um pedido, oferta, hospedagem ou compra coletiva (FASE10).</summary>
/// <param name="Type">Image ou Video.</param>
public sealed record MediaItemResponse(Guid Id, string Url, string Type, string MimeType)
{
    public static MediaItemResponse From(EntityMediaItem item) => new(item.Id, item.Url, item.Type.ToString(), item.MimeType);

    /// <summary>As fotos do dono na resposta (lista vazia quando não há).</summary>
    public static IReadOnlyList<MediaItemResponse> For(
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>>? media,
        Guid ownerId) =>
        media is not null && media.TryGetValue(ownerId, out var items)
            ? items.Select(From).ToList()
            : Array.Empty<MediaItemResponse>();
}

/// <summary>A nova lista de fotos, em ordem (a primeira é a capa); vazia tira todas.</summary>
public sealed record ReplaceEntityMediaRequest(IReadOnlyList<Guid>? MediaIds);

/// <summary>As fotos depois da troca.</summary>
public sealed record EntityMediaResponse(IReadOnlyList<MediaItemResponse> Items);
