using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Media;
using Arah.Domain.Feed;
using Arah.Domain.Media;

namespace Arah.Application.Services;

/// <summary>
/// Quem pode abrir uma mídia pelo id (auditoria 08/12, M5): quem enviou; participante ativo da conversa
/// (mídia de chat); quem pode ver o post (publicado, ou o autor; "só moradores" exige ser morador do
/// território); demais donos (foto de perfil, evento, anúncio, demanda, hospedagem, compra coletiva,
/// bem-estar) são conteúdo listado para quem está logado; foto de projeto, para quem é do território do projeto
/// (a mesma regra do projeto); foto de oferta num pedido, só para quem pediu e quem ofereceu. Mídia sem dono (rascunho) só para quem enviou.
/// </summary>
public sealed class MediaAccessService
{
    /// <summary>Validade do link assinado entregue pelo download direto.</summary>
    public static readonly TimeSpan DirectLinkTtl = TimeSpan.FromMinutes(15);

    private readonly IMediaAttachmentRepository _attachments;
    private readonly IFeedRepository _feed;
    private readonly IChatMessageRepository _messages;
    private readonly IChatConversationParticipantRepository _participants;
    private readonly AccessEvaluator _access;
    private readonly IUserRepository? _users;
    private readonly IProjectRepository? _projects;
    private readonly IDemandRepository? _demands;

    public MediaAccessService(
        IMediaAttachmentRepository attachments,
        IFeedRepository feed,
        IChatMessageRepository messages,
        IChatConversationParticipantRepository participants,
        AccessEvaluator access,
        IUserRepository? users = null,
        IProjectRepository? projects = null,
        IDemandRepository? demands = null)
    {
        _demands = demands;
        _users = users;
        _projects = projects;
        _attachments = attachments;
        _feed = feed;
        _messages = messages;
        _participants = participants;
        _access = access;
    }

    public async Task<bool> CanViewAsync(MediaAsset asset, Guid userId, CancellationToken cancellationToken)
    {
        if (asset.IsDeleted) return false;
        if (asset.UploadedByUserId == userId) return true;

        foreach (var attachment in await _attachments.ListByMediaAssetIdAsync(asset.Id, cancellationToken))
        {
            if (await CanViewOwnerAsync(attachment, userId, cancellationToken)) return true;
        }

        // Foto de perfil: guardada no próprio cadastro de quem enviou (sem anexo).
        return _users is not null &&
               await _users.GetByIdAsync(asset.UploadedByUserId, cancellationToken) is { IsDeleted: false } uploader &&
               uploader.AvatarMediaAssetId == asset.Id;
    }

    private async Task<bool> CanViewOwnerAsync(MediaAttachment attachment, Guid userId, CancellationToken cancellationToken)
    {
        switch (attachment.OwnerType)
        {
            case MediaOwnerType.ChatMessage:
            {
                var message = await _messages.GetByIdAsync(attachment.OwnerId, cancellationToken);
                if (message is null || message.DeletedAtUtc is not null) return false;
                var participant = await _participants.GetAsync(message.ConversationId, userId, cancellationToken);
                return participant is { IsActive: true };
            }

            case MediaOwnerType.Post:
            {
                var post = await _feed.GetPostAsync(attachment.OwnerId, cancellationToken);
                if (post is null) return false;
                if (post.AuthorUserId == userId) return true;
                if (post.Status != PostStatus.Published) return false;
                // Mesma regra do feed: "só moradores" exige residência verificada.
                return post.Visibility != PostVisibility.ResidentsOnly ||
                       await _access.IsResidentAsync(userId, post.TerritoryId, cancellationToken);
            }

            case MediaOwnerType.Project:
            {
                // Mesma regra do projeto: quem é do território vê, enquanto não está oculto pela moderação.
                if (_projects is null) return false;
                var project = await _projects.GetByIdAsync(attachment.OwnerId, cancellationToken);
                if (project is null || project.HiddenByModeration) return false;
                return await _access.GetRoleAsync(userId, project.TerritoryId, cancellationToken) is not null;
            }

            case MediaOwnerType.DemandOffer:
            {
                // Mesma regra da oferta: só quem pediu e quem ofereceu.
                if (_demands is null) return false;
                var offer = await _demands.GetOfferAsync(attachment.OwnerId, cancellationToken);
                if (offer is null) return false;
                if (offer.OfferedByUserId == userId) return true;
                var demand = await _demands.GetByIdAsync(offer.DemandId, cancellationToken);
                return demand?.CreatedByUserId == userId;
            }

            case MediaOwnerType.User:
            case MediaOwnerType.Event:
            case MediaOwnerType.StoreItem:
            case MediaOwnerType.Demand:
            case MediaOwnerType.StayListing:
            case MediaOwnerType.GroupBuy:
            case MediaOwnerType.WellnessSpace:
            case MediaOwnerType.WellnessOffering:
                return true;

            default:
                return false;
        }
    }
}
