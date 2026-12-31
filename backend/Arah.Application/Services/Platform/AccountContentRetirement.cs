using Arah.Application.Interfaces;
using Arah.Domain.Deliveries;
using Arah.Domain.Demands;
using Arah.Domain.Events;
using Arah.Domain.GroupBuys;
using Arah.Domain.Stays;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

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
    Arah.Application.Services.Wellness.WellnessRetirementSummary? Wellness = null,
    int StoresPaused = 0,
    int StoreItemsArchived = 0,
    int OrdersCanceled = 0,
    int EventsCanceled = 0,
    ProjectRetirementSummary? Projects = null)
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
    private readonly IStoreRepository? _stores;
    private readonly IStoreItemRepository? _storeItems;
    private readonly ICheckoutRepository? _checkouts;
    private readonly ITerritoryEventRepository? _events;
    private readonly EventsService? _eventsService;
    private readonly IEventParticipationRepository? _eventParticipations;
    private readonly ProjectService? _projects;
    private readonly IStayFavoriteRepository? _stayFavorites;
    private readonly IStayReviewRepository? _stayReviews;
    private readonly IInsightPreferenceStore? _insightPreferences;
    private readonly IDemandOfferTermsStore? _offerTerms;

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
        Arah.Application.Services.Wellness.WellnessService? wellness = null,
        IStoreRepository? stores = null,
        IStoreItemRepository? storeItems = null,
        ICheckoutRepository? checkouts = null,
        ITerritoryEventRepository? events = null,
        EventsService? eventsService = null,
        ProjectService? projects = null,
        IInsightPreferenceStore? insightPreferences = null,
        IDemandOfferTermsStore? offerTerms = null,
        IStayFavoriteRepository? stayFavorites = null,
        IStayReviewRepository? stayReviews = null,
        IEventParticipationRepository? eventParticipations = null)
    {
        _stayFavorites = stayFavorites;
        _stayReviews = stayReviews;
        _projects = projects;
        _insightPreferences = insightPreferences;
        _offerTerms = offerTerms;
        _stores = stores;
        _storeItems = storeItems;
        _checkouts = checkouts;
        _events = events;
        _eventsService = eventsService;
        _eventParticipations = eventParticipations;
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

            // Os períodos bloqueados dizem quando a pessoa estava fora, e o ponto no mapa pode ser a casa dela: saem junto.
            foreach (var listing in listings)
            {
                await _stayRepository.ClearBlocksAsync(listing.Id, ct);
                await _stayRepository.ClearLocationAsync(listing.Id, DateTime.UtcNow, ct);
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

        // A corrida já retirada continua, mas sem mostrar onde a pessoa estava.
        await _deliveryRepository.ClearCourierLocationsAsync(userId, ct);
        // O que a pessoa votou para as próximas compras sai de todas as rodadas, também das que já fecharam.
        await _groupBuyRepository.ClearNextItemVotesAsync(userId, ct);
        // O local de retirada pode ser a casa de quem organizou.
        await _groupBuyRepository.ClearPickupsByOrganizerAsync(userId, ct);

        // Ofertas que a pessoa fez nos pedidos dos outros e ainda esperam resposta.
        var offers = await AllAsync((skip, take) => _demandRepository.ListOffersByUserAsync(userId, skip, take, ct));
        foreach (var offer in offers.Where(o => o.Status == DemandOfferStatus.Pending))
        {
            if ((await _demands.WithdrawOfferAsync(userId, offer.DemandId, offer.Id, ct)).IsSuccess) offersWithdrawn++;
        }

        // Bem-estar: espaços e serviços saem do ar, horários futuros e vagas futuras são cancelados pelas regras
        // normais (com reembolso e aviso), e as avaliações que a pessoa escreveu são apagadas.
        var wellness = _wellness is null ? null : await _wellness.RetireUserAsync(userId, territories, ct);

        // Mercado: as lojas saem do ar (sem receber pagamento), os produtos são arquivados e os pedidos ainda
        // não pagos (feitos pela pessoa ou para as lojas dela) são cancelados. Pedido pago fica como está: a
        // exclusão só chega aqui sem vendas esperando repasse (AccountDeletionService.CanDeleteUserAsync).
        var (storesPaused, itemsArchived, ordersCanceled) = await RetireMarketplaceAsync(userId, ct);

        // Eventos futuros que a pessoa organiza são cancelados (a mesma regra de quem cancela pelo app).
        var eventsCanceled = await CancelFutureEventsAsync(userId, ct);
        if (_eventParticipations is not null)
        {
            await _eventParticipations.ClearBringingByUserAsync(userId, ct);
        }

        // Projetos (FASE63): retira as ofertas de ajuda, deixa de seguir e sai; a organização passa adiante
        // ou, sem mais ninguém, o projeto é encerrado.
        var projects = _projects is null ? null : await _projects.RetireAccountAsync(userId, ct);

        // Sugestões dispensadas (Insights) saem com a conta.
        if (_insightPreferences is not null) await _insightPreferences.DeleteByUserAsync(userId, ct);

        // Hospedagens favoritas e avaliações de estadias também.
        if (_stayFavorites is not null) await _stayFavorites.ClearAsync(userId, ct);
        if (_stayReviews is not null) await _stayReviews.ClearAsync(userId, ct);

        // De novo no fim: um cadastro fiscal enviado enquanto a exclusão rodava também não pode sobrar.
        if (_fiscalProfiles is not null) await _fiscalProfiles.DeleteByOwnerAsync(userId, ct);

        // Condições das ofertas (modo e uso) saem com a conta.
        if (_offerTerms is not null) await _offerTerms.DeleteByOwnerAsync(userId, ct);

        return new AccountContentRetirementSummary(
            hadAccount, demandsCancelled, offersWithdrawn, groupBuysCancelled, groupBuysLeft,
            listingsPaused, stayRequestsCancelled, deliveriesCancelled, deliveriesReleased, couriersPaused, wellness,
            storesPaused, itemsArchived, ordersCanceled, eventsCanceled, projects);
    }

    private async Task<(int StoresPaused, int ItemsArchived, int OrdersCanceled)> RetireMarketplaceAsync(Guid userId, CancellationToken ct)
    {
        int storesPaused = 0, itemsArchived = 0;
        var now = DateTime.UtcNow;
        // Pedidos das lojas dela e os que ela fez, juntos e sem repetir (um pedido dela na própria loja aparece
        // nas duas listas): cada pedido é atualizado uma vez só.
        var orders = new Dictionary<Guid, Checkout>();
        var stores = _stores is null ? Array.Empty<Store>() : (IReadOnlyList<Store>)await _stores.ListByOwnerAsync(userId, ct);
        foreach (var store in stores)
        {
            if (store.Status == StoreStatus.Active || store.PaymentsEnabled)
            {
                store.SetStatus(StoreStatus.Paused, now);
                store.SetPaymentsEnabled(false, now);
                await _stores!.UpdateAsync(store, ct);
                storesPaused++;
            }

            if (_storeItems is not null)
            {
                foreach (var item in (await _storeItems.ListByStoreAsync(store.Id, ct)).Where(i => i.Status != ItemStatus.Archived))
                {
                    item.Archive(now);
                    await _storeItems.UpdateAsync(item, ct);
                    itemsArchived++;
                }
            }

            if (_checkouts is not null)
            {
                foreach (var order in await _checkouts.ListByStoreAsync(store.Id, ct)) orders.TryAdd(order.Id, order);
            }
        }

        if (_checkouts is not null)
        {
            foreach (var order in await _checkouts.ListByUserAsync(userId, ct)) orders.TryAdd(order.Id, order);
        }

        // Cobrança ainda aberta no provedor que for paga depois disso é devolvida a quem pagou
        // (PaymentService.ConfirmPaymentAsync com pedido cancelado).
        var ordersCanceled = await CancelUnpaidAsync(orders.Values.ToList(), now, ct);

        await _unitOfWork.CommitAsync(ct);
        return (storesPaused, itemsArchived, ordersCanceled);
    }

    private async Task<int> CancelUnpaidAsync(IReadOnlyList<Checkout> orders, DateTime now, CancellationToken ct)
    {
        var canceled = 0;
        foreach (var listed in orders.Where(o => o.Status is CheckoutStatus.Created or CheckoutStatus.AwaitingPayment))
        {
            // Transição condicional: um pagamento confirmado nesse meio-tempo não é sobrescrito; se ele chegar
            // depois do cancelamento, o PaymentService devolve o dinheiro.
            if (await _checkouts!.TryTransitionAsync(listed.Id, new[] { CheckoutStatus.Created, CheckoutStatus.AwaitingPayment },
                    CheckoutStatus.Canceled, null, now, ct))
            {
                canceled++;
            }
        }

        return canceled;
    }

    private async Task<int> CancelFutureEventsAsync(Guid userId, CancellationToken ct)
    {
        if (_events is null || _eventsService is null) return 0;
        var now = DateTime.UtcNow;
        var mine = await AllAsync((skip, take) => _events.ListByAuthorPagedAsync(userId, skip, take, ct));
        var canceled = 0;
        foreach (var territoryEvent in mine.Where(e => e.Status == EventStatus.Scheduled && e.StartsAtUtc > now))
        {
            if ((await _eventsService.CancelEventAsync(territoryEvent.Id, userId, ct)).IsSuccess) canceled++;
        }

        return canceled;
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
