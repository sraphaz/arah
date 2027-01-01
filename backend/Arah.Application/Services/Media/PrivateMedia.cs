using Arah.Domain.Feed;
using Arah.Domain.Media;

namespace Arah.Application.Services;

/// <summary>
/// Mídia que só abre com login: chat, posts só para moradores e ofertas num pedido (#720). As respostas trazem o
/// endereço da API, que confere quem pede (<see cref="MediaAccessService"/>), em vez do link do armazenamento,
/// que abre para quem o tiver.
/// </summary>
public static class PrivateMedia
{
    /// <summary>Endereço da API que entrega a mídia. O app o reconhece e busca a foto com o login.</summary>
    public static string LinkFor(Guid mediaAssetId) => $"/api/v1/media/{mediaAssetId}";

    /// <summary>Donos cuja mídia é sempre privada. A de um post depende da visibilidade dele.</summary>
    public static bool IsPrivate(MediaOwnerType ownerType) =>
        ownerType is MediaOwnerType.ChatMessage or MediaOwnerType.DemandOffer;

    public static bool IsPrivate(PostVisibility visibility) => visibility == PostVisibility.ResidentsOnly;
}
