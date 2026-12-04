using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Domain.Demands;
using Arah.Domain.GroupBuys;
using Arah.Domain.Stays;

namespace Arah.Application.Services;

/// <summary>O que foi encerrado ao excluir a conta (para log e testes).</summary>
public sealed record AccountContentRetirementSummary(
    bool ReceivingAccountDeleted,
    int DemandsCancelled,
    int OffersWithdrawn,
    int GroupBuysCancelled,
    int GroupBuysLeft,
    int StayListingsPaused,
    int StayRequestsCancelled,
    int DeliveriesCancelled,
    int DeliveriesReleased,
    int CourierProfilesPaused);

/// <summary>
/// Exclusão de conta (LGPD): apaga a conta de recebimento (CPF/CNPJ, nome e chave Pix) e encerra o
/// que a pessoa deixou em andamento nas funções da comunidade, para os vizinhos não ficarem
/// esperando por uma conta que não existe mais. Cada passo usa a regra da própria função, agindo
/// como a pessoa: quem estava do outro lado recebe o mesmo aviso de um cancelamento normal.
/// Estadias que já começaram e entregas já retiradas ficam como estão (há alguém no meio delas).
/// </summary>
public sealed class AccountContentRetirement
{
    private const int PageSize = 50;
    private const int MaxPages = 40;

    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IReceivingAccountRepository _receivingAccounts;
    private readonly IDemandRepository _demandRepository;
    private readonly IDeliveryRepository _deliveryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DemandService _demands;
    private readonly GroupBuyService _groupBuys;
    private readonly StayService _stays;
    private readonly DeliveryService _deliveries;

    public AccountContentRetirement(
        ITerritoryMembershipRepository memberships,
        IReceivingAccountRepository receivingAccounts,
        IDemandRepository demandRepository,
        IDeliveryRepository deliveryRepository,
        IUnitOfWork unitOfWork,
        DemandService demands,
        GroupBuyService groupBuys,
        StayService stays,
        DeliveryService deliveries)
    {
        _memberships = memberships;
        _receivingAccounts = receivingAccounts;
        _demandRepository = demandRepository;
        _deliveryRepository = deliveryRepository;
        _unitOfWork = unitOfWork;
        _demands = demands;
        _groupBuys = groupBuys;
        _stays = stays;
        _deliveries = deliveries;
    }

    public async Task<AccountContentRetirementSummary> RetireAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Primeiro o dado mais sensível: documento e chave Pix não podem sobrar se algo depois falhar.
        var hadAccount = await _receivingAccounts.GetByUserAsync(userId, cancellationToken) is not null;
        await _receivingAccounts.DeleteByUserAsync(userId, cancellationToken);

        int demandsCancelled = 0, offersWithdrawn = 0, groupBuysCancelled = 0, groupBuysLeft = 0;
        int listingsPaused = 0, stayRequestsCancelled = 0, deliveriesCancelled = 0, deliveriesReleased = 0, couriersPaused = 0;

        var territories = (await _memberships.ListByUserAsync(userId, cancellationToken))
            .Select(m => m.TerritoryId)
            .Distinct()
            .ToList();

        foreach (var territoryId in territories)
        {
            // Pedidos, ofertas ("ofereço") e trocas que a pessoa publicou e ainda estão abertos.
            foreach (var direction in new[] { DemandDirection.Need, DemandDirection.Offer, DemandDirection.Trade })
            {
                var mine = await CollectAsync(
                    page => _demands.ListAsync(userId, territoryId, true, null, page, PageSize, cancellationToken, direction),
                    p => (p.Items, p.HasMore));
                foreach (var item in mine.Where(d => d.Demand.Status is DemandStatus.Active or DemandStatus.Accepted))
                {
                    if ((await _demands.CancelAsync(userId, item.Demand.Id, cancellationToken)).IsSuccess) demandsCancelled++;
                }
            }

            // Compras coletivas: quem organizou cancela (todos avisados); quem entrou sai.
            var groupBuys = await CollectAsync(
                page => _groupBuys.ListAsync(userId, territoryId, true, page, PageSize, cancellationToken),
                p => (p.Items, p.HasMore));
            foreach (var item in groupBuys.Where(g => g.GroupBuy.Status == GroupBuyStatus.Open))
            {
                if (item.IsOrganizer)
                {
                    if ((await _groupBuys.CancelAsync(userId, item.GroupBuy.Id, cancellationToken)).IsSuccess) groupBuysCancelled++;
                }
                else if (item.MyQuantity is not null)
                {
                    if ((await _groupBuys.LeaveAsync(userId, item.GroupBuy.Id, cancellationToken)).IsSuccess) groupBuysLeft++;
                }
            }

            // Hospedagem: anúncios saem do ar; pedidos esperando resposta ou estadias futuras são canceladas.
            var listings = await CollectAsync(
                page => _stays.ListListingsAsync(userId, territoryId, true, page, PageSize, cancellationToken),
                p => (p.Items, p.HasMore));
            foreach (var view in listings.Where(l => l.Listing.Status == StayListingStatus.Active))
            {
                if ((await _stays.SetListingStatusAsync(userId, view.Listing.Id, StayListingStatus.Paused, cancellationToken)).IsSuccess) listingsPaused++;
            }

            foreach (var asHost in new[] { false, true })
            {
                var requests = await CollectAsync(
                    page => _stays.ListRequestsAsync(userId, territoryId, asHost, page, PageSize, cancellationToken),
                    p => (p.Items, p.HasMore));
                foreach (var view in requests.Where(r => r.Request.Status is StayRequestStatus.Pending or StayRequestStatus.Accepted))
                {
                    if ((await _stays.CancelAsync(userId, view.Request.Id, cancellationToken)).IsSuccess) stayRequestsCancelled++;
                }
            }

            // Entregas: pedidos ainda não retirados são cancelados; corridas aceitas voltam a ficar abertas.
            var requested = await CollectAsync(
                page => _deliveries.ListAsync(userId, territoryId, DeliveryScope.Mine, page, PageSize, cancellationToken),
                p => (p.Items, p.HasMore));
            foreach (var view in requested.Where(d => d.Request.Status is DeliveryStatus.Open or DeliveryStatus.Accepted))
            {
                if ((await _deliveries.CancelAsync(userId, view.Request.Id, cancellationToken)).IsSuccess) deliveriesCancelled++;
            }

            var runs = await CollectAsync(
                page => _deliveries.ListAsync(userId, territoryId, DeliveryScope.Courier, page, PageSize, cancellationToken),
                p => (p.Items, p.HasMore));
            foreach (var view in runs.Where(d => d.Request.Status == DeliveryStatus.Accepted))
            {
                if ((await _deliveries.ReleaseAsync(userId, view.Request.Id, cancellationToken)).IsSuccess) deliveriesReleased++;
            }

            var courier = await _deliveryRepository.GetCourierAsync(territoryId, userId, cancellationToken);
            if (courier is { IsAvailable: true })
            {
                courier.Update(courier.Vehicle, false, DateTime.UtcNow);
                await _deliveryRepository.UpdateCourierAsync(courier, cancellationToken);
                await _unitOfWork.CommitAsync(cancellationToken);
                couriersPaused++;
            }
        }

        // Ofertas que a pessoa fez nos pedidos dos outros e ainda esperam resposta.
        var offers = await CollectAsync(
            async page =>
            {
                var list = await _demandRepository.ListOffersByUserAsync(userId, (page - 1) * PageSize, PageSize + 1, cancellationToken);
                return (list.Take(PageSize).ToList(), list.Count > PageSize);
            },
            p => ((IReadOnlyList<DemandOffer>)p.Item1, p.Item2));
        foreach (var offer in offers.Where(o => o.Status == DemandOfferStatus.Pending))
        {
            if ((await _demands.WithdrawOfferAsync(userId, offer.DemandId, offer.Id, cancellationToken)).IsSuccess) offersWithdrawn++;
        }

        return new AccountContentRetirementSummary(
            hadAccount, demandsCancelled, offersWithdrawn, groupBuysCancelled, groupBuysLeft,
            listingsPaused, stayRequestsCancelled, deliveriesCancelled, deliveriesReleased, couriersPaused);
    }

    /// <summary>Lê todas as páginas antes de mudar algo, para a paginação não pular itens.</summary>
    private static async Task<List<T>> CollectAsync<TPage, T>(
        Func<int, Task<TPage>> load,
        Func<TPage, (IReadOnlyList<T> Items, bool HasMore)> unpack)
    {
        var all = new List<T>();
        for (var page = 1; page <= MaxPages; page++)
        {
            var (items, hasMore) = unpack(await load(page));
            all.AddRange(items);
            if (!hasMore) break;
        }

        return all;
    }
}
