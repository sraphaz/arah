using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Media;
using Arah.Domain.Projects;

namespace Arah.Application.Services.Media;

/// <summary>Quem pediu (ou ofereceu) troca as fotos enquanto o pedido está aberto.</summary>
public sealed class DemandMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IDemandRepository _demands;

    public DemandMediaOwnerResolver(IDemandRepository demands) => _demands = demands;

    public MediaOwnerType OwnerType => MediaOwnerType.Demand;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(ownerId, cancellationToken);
        return demand is null
            ? null
            : new MediaOwnerAccess(demand.TerritoryId, demand.CreatedByUserId == userId && demand.Status == DemandStatus.Active);
    }
}

/// <summary>
/// Quem ofereceu mostra até 3 fotos na oferta enquanto ela espera resposta. Para os outros a oferta
/// não existe (404): só quem pediu e quem ofereceu sabem dela.
/// </summary>
public sealed class DemandOfferMediaOwnerResolver : IMediaOwnerResolver
{
    public const int MaxPhotos = 3;

    private readonly IDemandRepository _demands;

    public DemandOfferMediaOwnerResolver(IDemandRepository demands) => _demands = demands;

    public MediaOwnerType OwnerType => MediaOwnerType.DemandOffer;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var offer = await _demands.GetOfferAsync(ownerId, cancellationToken);
        var demand = offer is null ? null : await _demands.GetByIdAsync(offer.DemandId, cancellationToken);
        if (offer is null || demand is null || (offer.OfferedByUserId != userId && demand.CreatedByUserId != userId))
        {
            return null;
        }

        var canEdit = offer.OfferedByUserId == userId &&
                      offer.Status == DemandOfferStatus.Pending &&
                      demand.Status == DemandStatus.Active;
        return new MediaOwnerAccess(demand.TerritoryId, canEdit, MaxPhotos);
    }
}

/// <summary>Quem organiza troca as fotos enquanto o projeto está em formação ou em andamento.</summary>
public sealed class ProjectMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IProjectRepository _projects;

    public ProjectMediaOwnerResolver(IProjectRepository projects) => _projects = projects;

    public MediaOwnerType OwnerType => MediaOwnerType.Project;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var project = await _projects.GetByIdAsync(ownerId, cancellationToken);
        if (project is null || project.HiddenByModeration) return null;
        if (!project.IsOpen) return new MediaOwnerAccess(project.TerritoryId, false);
        var participants = await _projects.ListParticipantsAsync(project.Id, cancellationToken);
        var isOrganizer = participants.Any(p => p.UserId == userId && p.Role == ProjectRole.Organizer);
        return new MediaOwnerAccess(project.TerritoryId, isOrganizer);
    }
}

/// <summary>Quem hospeda troca as fotos do anúncio (ativo ou pausado).</summary>
public sealed class StayListingMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IStayRepository _stays;

    public StayListingMediaOwnerResolver(IStayRepository stays) => _stays = stays;

    public MediaOwnerType OwnerType => MediaOwnerType.StayListing;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var listing = await _stays.GetListingAsync(ownerId, cancellationToken);
        return listing is null ? null : new MediaOwnerAccess(listing.TerritoryId, listing.HostUserId == userId);
    }
}

/// <summary>Quem organiza troca as fotos enquanto a compra coletiva está aberta.</summary>
public sealed class GroupBuyMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IGroupBuyRepository _groupBuys;

    public GroupBuyMediaOwnerResolver(IGroupBuyRepository groupBuys) => _groupBuys = groupBuys;

    public MediaOwnerType OwnerType => MediaOwnerType.GroupBuy;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(ownerId, cancellationToken);
        return groupBuy is null
            ? null
            : new MediaOwnerAccess(groupBuy.TerritoryId, groupBuy.OrganizerUserId == userId && groupBuy.Status == GroupBuyStatus.Open);
    }
}

/// <summary>Quem cuida do espaço de bem-estar troca as fotos dele (ativo ou pausado).</summary>
public sealed class WellnessSpaceMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IWellnessRepository _wellness;

    public WellnessSpaceMediaOwnerResolver(IWellnessRepository wellness) => _wellness = wellness;

    public MediaOwnerType OwnerType => MediaOwnerType.WellnessSpace;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var space = await _wellness.GetSpaceAsync(ownerId, cancellationToken);
        return space is null ? null : new MediaOwnerAccess(space.TerritoryId, space.OwnerUserId == userId);
    }
}

/// <summary>O profissional troca as fotos do serviço de bem-estar (ativo ou pausado).</summary>
public sealed class WellnessOfferingMediaOwnerResolver : IMediaOwnerResolver
{
    private readonly IWellnessRepository _wellness;

    public WellnessOfferingMediaOwnerResolver(IWellnessRepository wellness) => _wellness = wellness;

    public MediaOwnerType OwnerType => MediaOwnerType.WellnessOffering;

    public async Task<MediaOwnerAccess?> ResolveAsync(Guid ownerId, Guid userId, CancellationToken cancellationToken)
    {
        var offering = await _wellness.GetOfferingAsync(ownerId, cancellationToken);
        return offering is null ? null : new MediaOwnerAccess(offering.TerritoryId, offering.ProviderUserId == userId);
    }
}
