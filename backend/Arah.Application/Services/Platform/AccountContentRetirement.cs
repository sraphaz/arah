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
    int CourierProfilesPaused,
    Arah.Application.Services.Wellness.WellnessRetirementSummary? Wellness = null)
{
    /// <summary>Algo ficou aberto (ex.: um horário que não pôde ser cancelado agora): a exclusão deve tentar de novo.</summary>
    public bool HasUnfinished => (Wellness?.Unfinished ?? 0) > 0;
}

/// <summary>
/// Exclusão de conta (LGPD): apaga a conta de recebimento (CPF/CNPJ, nome e chave Pix) e encerra o
/// que a pessoa deixou em andamento nas funções da comunidade, para os vizinhos não ficarem
/// esperando por uma conta que não existe mais. Cada passo usa a regra da própria função, agindo
/// como a pessoa: quem estava do outro lado recebe o mesmo aviso de um cancelamento normal.
/// Estadias que já começaram e entregas já retiradas ficam como estão (há alguém no meio delas).
/// No bem-estar, espaços e serviços saem do ar, horários e vagas futuras são cancelados e as avaliações apagadas.
/// </summary>
public sealed class AccountContentRetirement
{
    private const int Batch = 200;

    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IReceivingAccountRepository _receivingAccounts;
    private readonly IDemandRepository _demandRepository;
    private readonly IGroupBuyRepository _groupBuyRepository;
    private readonly IStayRepository _stayRepository;
    private readonly IDeliveryRepository _deliveryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DemandService _demands;
    private readonly GroupBuyService _groupBuys;
    private readonly StayService _stays;
    private readonly DeliveryService _deliveries;
    private readonly IMerchantFiscalProfileRepository? _fiscalProfiles;
    private readonly Arah.Application.Services.Wellness.WellnessService? _wellness;

    public AccountContentRetirement(
        ITerritoryMembershipRepository memberships,
        IReceivingAccountRepository receivingAccounts,
        IDemandRepository demandRepository,
        IGroupBuyRepository groupBuyRepository,
        IStayRepository stayRepository,
        IDeliveryRepository deliveryRepository,
        IUnitOfWork unitOfWork,
        DemandService demands,
        GroupBuyService groupBuys,
        StayService stays,
        DeliveryService deliveries,
        IMerchantFiscalProfileRepository? fiscalProfiles = null,
        Arah.Application.Services.Wellness.WellnessService? wellness = null)
    {
        _wellness = wellness;
        _fiscalProfiles = fiscalProfiles;
        _memberships = memberships;
        _receivingAccounts = receivingAccounts;
        _demandRepository = demandRepository;
        _groupBuyRepository = groupBuyRepository;
        _stayRepository = stayRepository;
        _deliveryRepository = deliveryRepository;
        _unitOfWork = unitOfWork;
        _demands = demands;
        _groupBuys = groupBuys;
        _stays = stays;
        _deliveries = deliveries;
    }

    public async Task<AccountContentRetirementSummary> RetireAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ct = cancellationToken;

        // Primeiro o dado mais sensível: documento e chave Pix não podem sobrar se algo depois falhar.
        var hadAccount = await _receivingAccounts.GetByUserAsync(userId, ct) is not null;
        await _receivingAccounts.DeleteByUserAsync(userId, ct);
        // Cadastro fiscal das lojas (CPF/CNPJ e razão social) sai junto. A guarda fiscal de
        // documentos de venda é a FASE62.c.
        if (_fiscalProfiles is not null) await _fiscalProfiles.DeleteByOwnerAsync(userId, ct);

        int demandsCancelled = 0, offersWithdrawn = 0, groupBuysCancelled = 0, groupBuysLeft = 0;
        int listingsPaused = 0, stayRequestsCancelled = 0, deliveriesCancelled = 0, deliveriesReleased = 0, couriersPaused = 0;

        var territories = (await _memberships.ListByUserAsync(userId, ct))
            .Select(m => m.TerritoryId)
            .Distinct()
            .ToList();

        // A lista de cada coisa vem direto dos repositórios, lida até o fim (sem o teto de páginas das
        // telas): um item antigo ainda aberto não pode escapar. A mudança usa a regra de cada função.
        foreach (var territoryId in territories)
        {
            // Pedidos, ofertas ("ofereço") e trocas que a pessoa publicou e ainda estão abertos.
            foreach (var direction in new[] { DemandDirection.Need, DemandDirection.Offer, DemandDirection.Trade })
            {
                var mine = await AllAsync((skip, take) => _demandRepository.ListByCreatorAsync(territoryId, userId, null, skip, take, ct, direction));
                foreach (var demand in mine.Where(d => d.Status is DemandStatus.Active or DemandStatus.Accepted))
                {
                    if ((await _demands.CancelAsync(userId, demand.Id, ct)).IsSuccess) demandsCancelled++;
                }
            }

            // Compras coletivas: quem organizou cancela (todos avisados); de quem entrou, a adesão sai
            // mesmo com o prazo vencido, para não entrar no total de uma conta que não existe mais.
            var groupBuys = await AllAsync((skip, take) => _groupBuyRepository.ListMineAsync(territoryId, userId, skip, take, ct));
            foreach (var groupBuy in groupBuys.Where(g => g.Status == GroupBuyStatus.Open))
            {
                if (groupBuy.OrganizerUserId == userId)
                {
                    if ((await _groupBuys.CancelAsync(userId, groupBuy.Id, ct)).IsSuccess) groupBuysCancelled++;
                }
                else if (await _groupBuyRepository.TryRemoveParticipantAsync(groupBuy.Id, userId, DateTime.UtcNow, ct, ignoreDeadline: true))
                {
                    groupBuysLeft++;
                }
            }

            // Hospedagem: anúncios saem do ar; pedidos esperando resposta ou estadias futuras são canceladas.
            var listings = await AllAsync((skip, take) => _stayRepository.ListByHostAsync(territoryId, userId, skip, take, ct));
            foreach (var listing in listings.Where(l => l.Status == StayListingStatus.Active))
            {
                if ((await _stays.SetListingStatusAsync(userId, listing.Id, StayListingStatus.Paused, ct)).IsSuccess) listingsPaused++;
            }

            foreach (var asHost in new[] { false, true })
            {
                var requests = await AllAsync((skip, take) => _stayRepository.ListRequestsAsync(territoryId, userId, asHost, skip, take, ct));
                foreach (var request in requests.Where(r => r.Status is StayRequestStatus.Pending or StayRequestStatus.Accepted))
                {
                    if ((await _stays.CancelAsync(userId, request.Id, ct)).IsSuccess) stayRequestsCancelled++;
                }
            }

            // Entregas: pedidos ainda não retirados são cancelados; corridas aceitas voltam a ficar abertas.
            var requested = await AllAsync((skip, take) => _deliveryRepository.ListByRequesterAsync(territoryId, userId, skip, take, ct));
            foreach (var delivery in requested.Where(d => d.Status is DeliveryStatus.Open or DeliveryStatus.Accepted))
            {
                if ((await _deliveries.CancelAsync(userId, delivery.Id, ct)).IsSuccess) deliveriesCancelled++;
            }

            var runs = await AllAsync((skip, take) => _deliveryRepository.ListByCourierAsync(territoryId, userId, skip, take, ct));
            foreach (var run in runs.Where(d => d.Status == DeliveryStatus.Accepted))
            {
                if ((await _deliveries.ReleaseAsync(userId, run.Id, ct)).IsSuccess) deliveriesReleased++;
            }

            var courier = await _deliveryRepository.GetCourierAsync(territoryId, userId, ct);
            if (courier is { IsAvailable: true })
            {
                courier.Update(courier.Vehicle, false, DateTime.UtcNow);
                await _deliveryRepository.UpdateCourierAsync(courier, ct);
                await _unitOfWork.CommitAsync(ct);
                couriersPaused++;
            }
        }

        // Ofertas que a pessoa fez nos pedidos dos outros e ainda esperam resposta.
        var offers = await AllAsync((skip, take) => _demandRepository.ListOffersByUserAsync(userId, skip, take, ct));
        foreach (var offer in offers.Where(o => o.Status == DemandOfferStatus.Pending))
        {
            if ((await _demands.WithdrawOfferAsync(userId, offer.DemandId, offer.Id, ct)).IsSuccess) offersWithdrawn++;
        }

        // Bem-estar: espaços e serviços saem do ar, horários futuros e vagas futuras são cancelados pelas regras
        // normais (com reembolso e aviso), e as avaliações que a pessoa escreveu são apagadas.
        var wellness = _wellness is null ? null : await _wellness.RetireUserAsync(userId, territories, ct);

        // De novo no fim: um cadastro fiscal enviado enquanto a exclusão rodava também não pode sobrar.
        if (_fiscalProfiles is not null) await _fiscalProfiles.DeleteByOwnerAsync(userId, ct);

        return new AccountContentRetirementSummary(
            hadAccount, demandsCancelled, offersWithdrawn, groupBuysCancelled, groupBuysLeft,
            listingsPaused, stayRequestsCancelled, deliveriesCancelled, deliveriesReleased, couriersPaused, wellness);
    }

    /// <summary>Lê tudo, em lotes, antes de mudar algo (a mudança não desloca a paginação).</summary>
    private static async Task<List<T>> AllAsync<T>(Func<int, int, Task<IReadOnlyList<T>>> load)
    {
        var all = new List<T>();
        while (true)
        {
            var batch = await load(all.Count, Batch);
            all.AddRange(batch);
            if (batch.Count < Batch) return all;
        }
    }
}
