using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Media;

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
