using Arah.Application.Interfaces;
using Arah.Domain.Stays;
using Arah.Modules.Moderation.Domain.Moderation;

namespace Arah.Application.Services;

/// <summary>Conteúdo denunciável das funções da comunidade: território, quem publicou e um título curto.</summary>
public sealed record ReportableContent(Guid TerritoryId, Guid OwnerUserId, string Label);

/// <summary>
/// Liga as denúncias às funções da comunidade (demandas, hospedagem, compra coletiva e entregas):
/// acha o conteúdo denunciado e, quando a curadoria aprova a denúncia, tira o conteúdo do ar
/// (pedido cancelado, anúncio pausado, rodada cancelada, entrega cancelada). Tirar do ar usa a regra
/// de cada função agindo como quem publicou, então quem estava do outro lado (ofertas, participantes,
/// entregador) recebe o mesmo aviso de um cancelamento normal.
/// </summary>
public sealed class ReportableContentService
{
    private readonly IDemandRepository _demands;
    private readonly IStayRepository _stays;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IDeliveryRepository _deliveries;
    private readonly DemandService _demandService;
    private readonly StayService _stayService;
    private readonly GroupBuyService _groupBuyService;
    private readonly DeliveryService _deliveryService;

    public ReportableContentService(
        IDemandRepository demands,
        IStayRepository stays,
        IGroupBuyRepository groupBuys,
        IDeliveryRepository deliveries,
        DemandService demandService,
        StayService stayService,
        GroupBuyService groupBuyService,
        DeliveryService deliveryService)
    {
        _demands = demands;
        _stays = stays;
        _groupBuys = groupBuys;
        _deliveries = deliveries;
        _demandService = demandService;
        _stayService = stayService;
        _groupBuyService = groupBuyService;
        _deliveryService = deliveryService;
    }

    public static bool IsContent(ReportTargetType type) =>
        type is ReportTargetType.Demand or ReportTargetType.StayListing or ReportTargetType.GroupBuy or ReportTargetType.Delivery;

    public async Task<ReportableContent?> FindAsync(ReportTargetType type, Guid id, CancellationToken ct)
    {
        switch (type)
        {
            case ReportTargetType.Demand:
                var demand = await _demands.GetByIdAsync(id, ct);
                return demand is null ? null : new ReportableContent(demand.TerritoryId, demand.CreatedByUserId, demand.Title);
            case ReportTargetType.StayListing:
                var listing = await _stays.GetListingAsync(id, ct);
                return listing is null ? null : new ReportableContent(listing.TerritoryId, listing.HostUserId, listing.Title);
            case ReportTargetType.GroupBuy:
                var groupBuy = await _groupBuys.GetByIdAsync(id, ct);
                return groupBuy is null ? null : new ReportableContent(groupBuy.TerritoryId, groupBuy.OrganizerUserId, groupBuy.Title);
            case ReportTargetType.Delivery:
                var delivery = await _deliveries.GetRequestAsync(id, ct);
                return delivery is null
                    ? null
                    : new ReportableContent(delivery.TerritoryId, delivery.RequesterUserId, $"{delivery.Pickup} → {delivery.Dropoff}");
            default:
                return null;
        }
    }

    /// <summary>Tira do ar. Devolve se mudou algo (já encerrado, retirado ou começado não muda).</summary>
    public async Task<bool> TakeDownAsync(ReportTargetType type, Guid id, CancellationToken ct)
    {
        var content = await FindAsync(type, id, ct);
        if (content is null) return false;
        var owner = content.OwnerUserId;
        return type switch
        {
            ReportTargetType.Demand => (await _demandService.CancelAsync(owner, id, ct)).IsSuccess,
            ReportTargetType.StayListing => await PauseListingAsync(owner, id, ct),
            ReportTargetType.GroupBuy => (await _groupBuyService.CancelAsync(owner, id, ct)).IsSuccess,
            // Já retirada, fica com quem está levando: a curadoria resolve com as pessoas.
            ReportTargetType.Delivery => (await _deliveryService.CancelAsync(owner, id, ct)).IsSuccess,
            _ => false
        };
    }

    private async Task<bool> PauseListingAsync(Guid hostId, Guid listingId, CancellationToken ct)
    {
        var listing = await _stays.GetListingAsync(listingId, ct);
        return listing is { Status: StayListingStatus.Active } &&
               (await _stayService.SetListingStatusAsync(hostId, listingId, StayListingStatus.Paused, ct)).IsSuccess;
    }
}
