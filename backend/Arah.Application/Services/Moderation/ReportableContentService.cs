using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Stays;
using Arah.Modules.Moderation.Domain.Moderation;

namespace Arah.Application.Services;

/// <summary>Conteúdo denunciável das funções da comunidade: território, quem publicou e um título curto.</summary>
public sealed record ReportableContent(Guid TerritoryId, Guid OwnerUserId, string Label);

/// <summary>
/// Liga as denúncias às funções da comunidade (demandas, hospedagem, compra coletiva e entregas):
/// acha o conteúdo denunciado e, quando a curadoria aprova a denúncia, tira o conteúdo do ar
/// (pedido cancelado, anúncio pausado, rodada cancelada, entrega cancelada).
/// </summary>
public sealed class ReportableContentService
{
    private readonly IDemandRepository _demands;
    private readonly IStayRepository _stays;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IDeliveryRepository _deliveries;

    public ReportableContentService(
        IDemandRepository demands,
        IStayRepository stays,
        IGroupBuyRepository groupBuys,
        IDeliveryRepository deliveries)
    {
        _demands = demands;
        _stays = stays;
        _groupBuys = groupBuys;
        _deliveries = deliveries;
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

    /// <summary>Tira do ar. Devolve se mudou algo (já encerrado ou retirado não muda).</summary>
    public async Task<bool> TakeDownAsync(ReportTargetType type, Guid id, DateTime nowUtc, CancellationToken ct)
    {
        switch (type)
        {
            case ReportTargetType.Demand:
                return await _demands.TryChangeStatusAsync(
                    id, new[] { DemandStatus.Active, DemandStatus.Accepted }, DemandStatus.Cancelled, null, nowUtc, ct);
            case ReportTargetType.StayListing:
                var listing = await _stays.GetListingAsync(id, ct);
                return listing is { Status: StayListingStatus.Active } &&
                       await _stays.SetListingStatusAsync(id, StayListingStatus.Paused, nowUtc, ct);
            case ReportTargetType.GroupBuy:
                var closing = await _groupBuys.TryCloseAsync(id, GroupBuyStatus.Cancelled, false, nowUtc, _ => null, ct);
                return closing.Outcome == GroupBuyCloseOutcome.Closed;
            case ReportTargetType.Delivery:
                // Já retirada, fica com quem está levando: a curadoria resolve com as pessoas.
                return await _deliveries.TryMoveAsync(
                    id, new[] { DeliveryStatus.Open, DeliveryStatus.Accepted }, DeliveryStatus.Cancelled, null, nowUtc, ct);
            default:
                return false;
        }
    }
}
