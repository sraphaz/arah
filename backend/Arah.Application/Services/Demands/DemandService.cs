using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Demands;
using Arah.Domain.Membership;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Dados para abrir um pedido.</summary>
public sealed record CreateDemandInput(
    Guid TerritoryId,
    DemandKind Kind,
    string Title,
    string? Description,
    string? Category,
    long? BudgetCents,
    DateTime? NeededByUtc,
    DemandVisibility Visibility,
    DemandDirection Direction = DemandDirection.Need,
    string? Wants = null);

/// <summary>Dados para responder a um pedido.</summary>
public sealed record CreateOfferInput(string Message, long? PriceCents, string? Availability);

/// <summary>Contraproposta de quem pediu; o que vier null continua como está na oferta.</summary>
public sealed record CounterOfferInput(long? PriceCents, string? Availability);

/// <summary>Um pedido como a pessoa vê: quem pediu, quantas ofertas e a oferta dela, se houver.</summary>
public sealed record DemandSummary(
    Demand Demand,
    string CreatorDisplayName,
    int OpenOfferCount,
    bool IsMine,
    DemandOfferStatus? MyOfferStatus);

/// <summary>Uma oferta com o nome de quem ofereceu.</summary>
public sealed record DemandOfferView(DemandOffer Offer, string OffererDisplayName, bool IsMine);

/// <summary>Detalhe do pedido: as ofertas que a pessoa pode ver (todas para quem pediu; a sua para os outros).</summary>
public sealed record DemandDetail(DemandSummary Summary, IReadOnlyList<DemandOfferView> Offers);

/// <summary>Uma troca de outra pessoa que combina com a minha, e por quê.</summary>
public sealed record TradeMatch(DemandSummary Trade, TradeFit Fit);

/// <summary>Uma página de pedidos e se ainda há mais.</summary>
public sealed record DemandPage(IReadOnlyList<DemandSummary> Items, bool HasMore);

/// <summary>
/// Demandas e ofertas (FASE19): o morador pede o que precisa e os vizinhos oferecem.
/// Quem pediu escolhe uma oferta; as outras são recusadas na hora. A conversa entre
/// as duas pessoas acontece nas mensagens diretas; o pagamento ainda é combinado entre elas.
/// </summary>
public sealed class DemandService
{
    public const int MaxPageSize = 50;

    /// <summary>Quantas trocas que combinam a pessoa vê.</summary>
    public const int MaxTradeMatches = 5;

    /// <summary>Quantas trocas abertas, das mais recentes, são comparadas.</summary>
    private const int TradesToCompare = 200;

    /// <summary>Avisos de "alguém precisa do que você oferece" por pessoa em 24 horas.</summary>
    public const int MaxMatchNoticesPerDay = 3;

    /// <summary>Quantas pessoas um pedido avisa.</summary>
    private const int MaxMatchRecipients = 20;

    private const int RecentNoticesToScan = 100;

    private const int ScanBatchSize = 100;
    private const int MaxOffset = 5_000;

    private readonly IDemandRepository _demands;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly INotificationInboxRepository? _inbox;

    public DemandService(
        IDemandRepository demands,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        INotificationInboxRepository? inbox = null)
    {
        _demands = demands;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _inbox = inbox;
    }

    /// <summary>Abre um pedido. Só morador do território pede.</summary>
    public async Task<CommunityResult<Demand>> CreateAsync(Guid userId, CreateDemandInput input, CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, input.TerritoryId, cancellationToken))
        {
            return CommunityResult<Demand>.Fail(CommunityError.Forbidden, "Only residents can create demands.");
        }

        Demand demand;
        try
        {
            var now = DateTime.UtcNow;
            demand = new Demand(
                Guid.NewGuid(), input.TerritoryId, userId, input.Kind, input.Title, input.Description ?? string.Empty,
                input.Category, input.BudgetCents, input.NeededByUtc, input.Visibility, DemandStatus.Active, null, now, now,
                input.Direction, input.Wants);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<Demand>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _demands.AddAsync(demand, cancellationToken);
        await NotifyMatchingOffersAsync(demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<Demand>.Ok(demand);
    }

    /// <summary>
    /// Pedidos abertos do território (ou os meus, com <paramref name="mineOnly"/>), mais recentes primeiro.
    /// Só membros do território veem pedidos dele. Pedido só para moradores, de quem a pessoa bloqueou
    /// ou cancelado (de outra pessoa) não aparece e não ocupa lugar na página.
    /// </summary>
    public async Task<DemandPage> ListAsync(
        Guid userId,
        Guid territoryId,
        bool mineOnly,
        DemandKind? kind,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken,
        DemandDirection? direction = null,
        DemandSearch? search = null)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        if (skip > MaxOffset)
        {
            return new DemandPage(Array.Empty<DemandSummary>(), false);
        }

        if (mineOnly)
        {
            // Uma a mais diz se há próxima página.
            var mine = await _demands.ListByCreatorAsync(territoryId, userId, kind, (int)skip, size + 1, cancellationToken, direction, search);
            var minePage = mine.Take(size).ToList();
            return new DemandPage(await SummarizeAsync(userId, minePage, cancellationToken), mine.Count > size);
        }

        var viewer = await ViewerAsync(userId, territoryId, cancellationToken);
        if (!viewer.IsMember)
        {
            return new DemandPage(Array.Empty<DemandSummary>(), false);
        }

        var needed = (int)skip + size + 1;
        var visible = new List<Demand>();
        var statuses = new[] { DemandStatus.Active };
        var rawOffset = 0;
        while (visible.Count < needed)
        {
            // Tipo, direção e busca filtram no banco; só a visibilidade (moradores, bloqueios) fica aqui.
            var batch = await _demands.ListByTerritoryAsync(
                territoryId, statuses, rawOffset, ScanBatchSize, cancellationToken, kind, direction, search);
            rawOffset += batch.Count;
            visible.AddRange(batch.Where(viewer.CanSee));
            if (batch.Count < ScanBatchSize)
            {
                break;
            }
        }

        var page = visible.Skip((int)skip).Take(size).ToList();
        var summaries = await SummarizeAsync(userId, page, cancellationToken);
        return new DemandPage(summaries, visible.Count > skip + size);
    }

    /// <summary>Detalhe do pedido com as ofertas que a pessoa pode ver.</summary>
    public async Task<CommunityResult<DemandDetail>> GetAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.NotFound, "Demand not found.");
        }

        return CommunityResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    /// <summary>
    /// Trocas abertas dos vizinhos que combinam com uma troca minha, as melhores primeiro (FASE20). Só o que a pessoa
    /// pode ver e responder: sem bloqueio entre as duas e sem as que têm proposta dela (a não ser que tenha desistido). Troca fechada não tem sugestão.
    /// </summary>
    public async Task<CommunityResult<IReadOnlyList<TradeMatch>>> ListTradeMatchesAsync(
        Guid userId,
        Guid demandId,
        CancellationToken cancellationToken)
    {
        var (mine, error) = await LoadOwnDemandAsync(userId, demandId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<IReadOnlyList<TradeMatch>>.Fail(error.Value.Error, error.Value.Message);
        }

        if (mine!.Direction != DemandDirection.Trade)
        {
            return CommunityResult<IReadOnlyList<TradeMatch>>.Fail(CommunityError.Invalid, "Only trades have matches.");
        }

        var matches = new List<TradeMatch>();
        if (mine.Status != DemandStatus.Active)
        {
            return CommunityResult<IReadOnlyList<TradeMatch>>.Ok(matches);
        }

        var viewer = await ViewerAsync(userId, mine.TerritoryId, cancellationToken);
        var open = await _demands.ListByTerritoryAsync(
            mine.TerritoryId, new[] { DemandStatus.Active }, 0, TradesToCompare, cancellationToken, direction: DemandDirection.Trade);
        var candidates = open.Where(t => t.CreatedByUserId != userId && viewer.CanSee(t));
        foreach (var (trade, fit) in TradeMatching.Rank(mine, candidates))
        {
            if (await AreBlockedAsync(userId, trade.CreatedByUserId, cancellationToken)) continue;
            var summary = (await SummarizeAsync(userId, new[] { trade }, cancellationToken))[0];
            // Quem desistiu da proposta pode propor de novo; quem já ouviu um não, não é convidado a insistir.
            if (summary.MyOfferStatus is not (null or DemandOfferStatus.Withdrawn)) continue;
            matches.Add(new TradeMatch(summary, fit));
            if (matches.Count == MaxTradeMatches) break;
        }

        return CommunityResult<IReadOnlyList<TradeMatch>>.Ok(matches);
    }

    /// <summary>
    /// Responde a um pedido aberto. Precisa ser membro do território, não pode ser quem pediu nem
    /// alguém que quem pediu bloqueou; uma oferta em aberto por pessoa (garantido no banco).
    /// </summary>
    public async Task<CommunityResult<DemandOffer>> OfferAsync(
        Guid userId,
        Guid demandId,
        CreateOfferInput input,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.NotFound, "Demand not found.");
        }

        if (demand.CreatedByUserId == userId)
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Forbidden, "You cannot offer on your own demand.");
        }

        if (await _memberships.GetByUserAndTerritoryAsync(userId, demand.TerritoryId, cancellationToken) is null)
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Forbidden, "Join the territory to make an offer.");
        }

        // Quem pediu bloqueou esta pessoa: a oferta não chega (como em conexões e mensagens).
        if (await _blocks.ExistsAsync(demand.CreatedByUserId, userId, cancellationToken))
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Forbidden, "You cannot make an offer on this demand.");
        }

        if (demand.Status != DemandStatus.Active)
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Conflict, "This demand is no longer open.");
        }

        DemandOffer offer;
        try
        {
            var now = DateTime.UtcNow;
            // Troca é sem dinheiro: a proposta não leva preço.
            var price = demand.Direction == DemandDirection.Trade ? null : input.PriceCents;
            offer = new DemandOffer(Guid.NewGuid(), demandId, userId, input.Message, price, input.Availability,
                DemandOfferStatus.Pending, now, now);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (!await _demands.TryAddOfferAsync(offer, cancellationToken))
        {
            return CommunityResult<DemandOffer>.Fail(CommunityError.Conflict, "You already have an open offer on this demand.");
        }

        // Aviso antes do commit: a entrada do outbox vai na mesma gravação.
        await NotifyAsync(demand.CreatedByUserId, DemandNotificationKind.OfferReceived, demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<DemandOffer>.Ok(offer);
    }

    /// <summary>
    /// Quem pediu escolhe a oferta; as outras ofertas em aberto são recusadas. A oferta só vira
    /// escolhida se ainda estiver pendente e o pedido ainda estiver aberto, numa gravação só:
    /// de duas ações simultâneas (dois aceites, aceite e desistência, aceite e cancelamento), uma perde com 409.
    /// </summary>
    public async Task<CommunityResult<DemandDetail>> AcceptOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var (demand, offer, error) = await LoadForCreatorAsync(userId, demandId, offerId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var now = DateTime.UtcNow;
        if (!await _demands.TrySelectOfferAsync(demandId, offer!.Id, null, now, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "This offer can no longer be accepted.");
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferAccepted, demand!, cancellationToken);
        await DeclineOtherOffersAsync(demand!, offer.Id, now, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>
    /// Quem pediu propõe outro valor ou outro "quando" numa oferta em aberto. Uma contraproposta por vez:
    /// enquanto ela espera resposta não muda, e a resposta diz a qual se refere, então quem ofereceu aceita o que leu.
    /// </summary>
    public async Task<CommunityResult<DemandDetail>> ProposeCounterAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CounterOfferInput input,
        CancellationToken cancellationToken)
    {
        var (demand, offer, error) = await LoadForCreatorAsync(userId, demandId, offerId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (await AreBlockedAsync(userId, offer!.OfferedByUserId, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Forbidden, "You cannot negotiate with this person.");
        }

        // Em "ofereço" a resposta é interesse, e troca é sem dinheiro: só o pedido negocia valor.
        if (input.PriceCents is not null && demand!.Direction != DemandDirection.Need)
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Invalid, "Only needs can negotiate a price.");
        }

        var now = DateTime.UtcNow;
        DemandCounterProposal counter;
        try
        {
            counter = new DemandCounterProposal(Guid.NewGuid(), input.PriceCents, input.Availability);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Invalid, ex.Message);
        }

        if (!counter.Changes(offer))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Invalid, "The counter-proposal must change the offer.");
        }

        if (demand!.Status != DemandStatus.Active ||
            !await _demands.TryProposeCounterAsync(offer.Id, counter, now, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(
                CommunityError.Conflict, "This offer is no longer pending or already has a counter-proposal waiting.");
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.CounterProposed, demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>
    /// Quem ofereceu aceita a contraproposta: a oferta passa a valer com os novos termos, fica escolhida e
    /// as outras em aberto são recusadas, como se quem pediu a tivesse escolhido.
    /// </summary>
    public async Task<CommunityResult<DemandDetail>> AcceptCounterAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        Guid counterId,
        CancellationToken cancellationToken)
    {
        var (demand, offer) = await LoadOwnOfferAsync(userId, demandId, offerId, cancellationToken);
        if (demand is null || offer is null)
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.NotFound, "Offer not found.");
        }

        if (await AreBlockedAsync(userId, demand.CreatedByUserId, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Forbidden, "You cannot negotiate with this person.");
        }

        var now = DateTime.UtcNow;
        if (!await _demands.TrySelectOfferAsync(demandId, offer.Id, counterId, now, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "This counter-proposal can no longer be accepted.");
        }

        await NotifyAsync(demand.CreatedByUserId, DemandNotificationKind.CounterAccepted, demand, cancellationToken);
        await DeclineOtherOffersAsync(demand, offer.Id, now, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>Quem ofereceu recusa a contraproposta; a oferta continua em aberto com os termos de antes.</summary>
    public async Task<CommunityResult<DemandDetail>> DeclineCounterAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        Guid counterId,
        CancellationToken cancellationToken)
    {
        var (demand, offer) = await LoadOwnOfferAsync(userId, demandId, offerId, cancellationToken);
        if (demand is null || offer is null)
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.NotFound, "Offer not found.");
        }

        if (demand.Status != DemandStatus.Active ||
            !await _demands.TryDeclineCounterAsync(offer.Id, counterId, DateTime.UtcNow, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "This counter-proposal is no longer waiting.");
        }

        await NotifyAsync(demand.CreatedByUserId, DemandNotificationKind.CounterDeclined, demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>Quem pediu recusa uma oferta em aberto.</summary>
    public async Task<CommunityResult<DemandDetail>> DeclineOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var (demand, offer, error) = await LoadForCreatorAsync(userId, demandId, offerId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (!await _demands.TryChangeOfferStatusAsync(offer!.Id, DemandOfferStatus.Pending, DemandOfferStatus.Declined, DateTime.UtcNow, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "This offer is no longer pending.");
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand!, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>Quem ofereceu desiste de uma oferta em aberto.</summary>
    public async Task<CommunityResult<DemandDetail>> WithdrawOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var (demand, offer) = await LoadOwnOfferAsync(userId, demandId, offerId, cancellationToken);
        if (demand is null || offer is null)
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.NotFound, "Offer not found.");
        }

        if (!await _demands.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Withdrawn, DateTime.UtcNow, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "This offer is no longer pending.");
        }

        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>
    /// Quem pediu cancela (aberto ou combinado). Ofertas em aberto são recusadas; quem tinha oferta
    /// em aberto e quem tinha sido escolhido são avisados.
    /// </summary>
    public async Task<CommunityResult<DemandDetail>> CancelAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var (demand, error) = await LoadOwnDemandAsync(userId, demandId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var now = DateTime.UtcNow;
        if (!await _demands.TryChangeStatusAsync(
                demandId, new[] { DemandStatus.Active, DemandStatus.Accepted }, DemandStatus.Cancelled, null, now, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "Only an open or accepted demand can be cancelled.");
        }

        foreach (var offer in await _demands.ListOffersAsync(demandId, cancellationToken))
        {
            var notify = offer.Status == DemandOfferStatus.Accepted ||
                         await _demands.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Declined, now, cancellationToken);
            if (notify)
            {
                await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.DemandCancelled, demand!, cancellationToken);
            }
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>Quem pediu confirma que foi atendido (depois de aceitar uma oferta).</summary>
    public async Task<CommunityResult<DemandDetail>> FulfillAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnDemandAsync(userId, demandId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (!await _demands.TryChangeStatusAsync(
                demandId, new[] { DemandStatus.Accepted }, DemandStatus.Fulfilled, null, DateTime.UtcNow, cancellationToken))
        {
            return CommunityResult<DemandDetail>.Fail(CommunityError.Conflict, "Only an accepted demand can be fulfilled.");
        }

        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    private async Task<(Demand? Demand, (CommunityError Error, string Message)? Error)> LoadOwnDemandAsync(
        Guid userId,
        Guid demandId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return (null, (CommunityError.NotFound, "Demand not found."));
        }

        return demand.CreatedByUserId != userId
            ? (null, (CommunityError.Forbidden, "Only who asked can change this demand."))
            : (demand, null);
    }

    /// <summary>O pedido e a oferta que a pessoa fez nele; sem os dois, null.</summary>
    private async Task<(Demand? Demand, DemandOffer? Offer)> LoadOwnOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        var offer = await _demands.GetOfferAsync(offerId, cancellationToken);
        return offer is not null && offer.DemandId == demandId && offer.OfferedByUserId == userId ? (demand, offer) : (null, null);
    }

    /// <summary>Uma oferta foi escolhida: recusa e avisa as outras que estavam em aberto.</summary>
    private async Task DeclineOtherOffersAsync(Demand demand, Guid chosenOfferId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        foreach (var other in await _demands.ListOffersAsync(demand.Id, cancellationToken))
        {
            if (other.Id != chosenOfferId &&
                await _demands.TryChangeOfferStatusAsync(other.Id, DemandOfferStatus.Pending, DemandOfferStatus.Declined, nowUtc, cancellationToken))
            {
                await NotifyAsync(other.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand, cancellationToken);
            }
        }
    }

    private async Task<bool> AreBlockedAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken) =>
        await _blocks.ExistsAsync(userId, otherUserId, cancellationToken) ||
        await _blocks.ExistsAsync(otherUserId, userId, cancellationToken);

    /// <summary>Lê de novo depois de uma mudança (as trocas atômicas gravam direto no banco).</summary>
    private async Task<CommunityResult<DemandDetail>> FreshDetailAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        return demand is null
            ? CommunityResult<DemandDetail>.Fail(CommunityError.NotFound, "Demand not found.")
            : CommunityResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    private async Task<(Demand? Demand, DemandOffer? Offer, (CommunityError Error, string Message)? Error)> LoadForCreatorAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return (null, null, (CommunityError.NotFound, "Demand not found."));
        }

        if (demand.CreatedByUserId != userId)
        {
            return (null, null, (CommunityError.Forbidden, "Only who asked can choose offers."));
        }

        var offer = await _demands.GetOfferAsync(offerId, cancellationToken);
        if (offer is null || offer.DemandId != demandId)
        {
            return (null, null, (CommunityError.NotFound, "Offer not found."));
        }

        return (demand, offer, null);
    }

    private async Task<DemandDetail> DetailAsync(Guid userId, Demand demand, CancellationToken cancellationToken)
    {
        var summary = (await SummarizeAsync(userId, new[] { demand }, cancellationToken))[0];
        var isCreator = demand.CreatedByUserId == userId;
        var blocked = isCreator
            ? await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken)
            : (IReadOnlyCollection<Guid>)Array.Empty<Guid>();
        // Quem pediu não vê ofertas de quem bloqueou (inclusive as feitas antes do bloqueio).
        var offers = (await _demands.ListOffersAsync(demand.Id, cancellationToken))
            .Where(o => demand.IsOfferVisibleTo(o, userId) && !blocked.Contains(o.OfferedByUserId))
            .ToList();
        var names = await NamesAsync(offers.Select(o => o.OfferedByUserId), cancellationToken);
        return new DemandDetail(
            summary,
            offers.Select(o => new DemandOfferView(o, names.GetValueOrDefault(o.OfferedByUserId) ?? string.Empty, o.OfferedByUserId == userId))
                .ToList());
    }

    private async Task<IReadOnlyList<DemandSummary>> SummarizeAsync(
        Guid userId,
        IReadOnlyList<Demand> demands,
        CancellationToken cancellationToken)
    {
        if (demands.Count == 0)
        {
            return Array.Empty<DemandSummary>();
        }

        var counts = await _demands.CountOpenOffersAsync(demands.Select(d => d.Id).ToList(), cancellationToken);
        var names = await NamesAsync(demands.Select(d => d.CreatedByUserId), cancellationToken);
        var result = new List<DemandSummary>(demands.Count);
        foreach (var demand in demands)
        {
            DemandOfferStatus? myOffer = null;
            if (demand.CreatedByUserId != userId)
            {
                var offers = await _demands.ListOffersAsync(demand.Id, cancellationToken);
                myOffer = offers
                    .Where(o => o.OfferedByUserId == userId)
                    .OrderByDescending(o => o.CreatedAtUtc)
                    .Select(o => (DemandOfferStatus?)o.Status)
                    .FirstOrDefault();
            }

            result.Add(new DemandSummary(
                demand,
                names.GetValueOrDefault(demand.CreatedByUserId) ?? string.Empty,
                counts.GetValueOrDefault(demand.Id),
                demand.CreatedByUserId == userId,
                myOffer));
        }

        return result;
    }

    private async Task<Dictionary<Guid, string?>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string?>();
        foreach (var id in userIds.Distinct())
        {
            names[id] = (await _users.GetByIdAsync(id, cancellationToken))?.DisplayName;
        }

        return names;
    }

    private async Task<bool> CanSeeAsync(Guid userId, Demand demand, CancellationToken cancellationToken)
    {
        if (demand.CreatedByUserId == userId)
        {
            return true;
        }

        var viewer = await ViewerAsync(userId, demand.TerritoryId, cancellationToken);
        return viewer.CanSee(demand) || await HasOfferAsync(userId, demand.Id, cancellationToken);
    }

    /// <summary>Quem já ofereceu continua vendo o pedido (para acompanhar a oferta).</summary>
    private async Task<bool> HasOfferAsync(Guid userId, Guid demandId, CancellationToken cancellationToken) =>
        (await _demands.ListOffersAsync(demandId, cancellationToken)).Any(o => o.OfferedByUserId == userId);

    /// <summary>
    /// Um pedido novo avisa quem já oferece algo parecido (FASE67). Só quem pode ver o pedido, sem bloqueio entre as
    /// duas pessoas, uma vez por pedido e até <see cref="MaxMatchNoticesPerDay"/> por dia para cada uma.
    /// </summary>
    private async Task NotifyMatchingOffersAsync(Demand need, CancellationToken cancellationToken)
    {
        if (need.Direction != DemandDirection.Need) return;

        var offers = await _demands.ListByTerritoryAsync(
            need.TerritoryId, new[] { DemandStatus.Active }, 0, TradesToCompare, cancellationToken, null, DemandDirection.Offer);
        var people = offers
            .Where(o => o.CreatedByUserId != need.CreatedByUserId && TradeMatching.Answers(o, need))
            .Select(o => o.CreatedByUserId)
            .Distinct()
            .Take(MaxMatchRecipients)
            .ToList();
        if (people.Count == 0) return;

        var blockedByCreator = await _blocks.GetBlockedUserIdsAsync(need.CreatedByUserId, cancellationToken);
        foreach (var person in people)
        {
            if (blockedByCreator.Contains(person)) continue;
            var viewer = await ViewerAsync(person, need.TerritoryId, cancellationToken);
            if (!viewer.CanSee(need) || await ReachedMatchLimitAsync(person, cancellationToken)) continue;
            await NotifyAsync(person, DemandNotificationKind.NeedMatchesOffer, need, cancellationToken);
        }
    }

    private async Task<bool> ReachedMatchLimitAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (_inbox is null) return false;
        var since = DateTime.UtcNow.AddDays(-1);
        var recent = await _inbox.ListByUserAsync(userId, 0, RecentNoticesToScan, cancellationToken);
        return recent.Count(n => n.Kind == DemandNotificationHandler.NeedMatchKind && n.CreatedAtUtc >= since) >= MaxMatchNoticesPerDay;
    }

    private async Task<Viewer> ViewerAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        var isMember = await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is not null;
        var isResident = isMember && await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        return new Viewer(userId, isMember, isResident, blocked);
    }

    private Task NotifyAsync(Guid recipient, DemandNotificationKind kind, Demand demand, CancellationToken cancellationToken) =>
        _eventBus.PublishAsync(
            new DemandNotificationEvent(recipient, kind, demand.Id, demand.TerritoryId, demand.Title, DateTime.UtcNow,
                demand.Direction == DemandDirection.Offer, demand.Direction == DemandDirection.Trade),
            cancellationToken);

    /// <summary>Quem está olhando: é membro? mora no território? bloqueou quem?</summary>
    private sealed record Viewer(Guid UserId, bool IsMember, bool IsResident, IReadOnlyCollection<Guid> Blocked)
    {
        public bool CanSee(Demand demand)
        {
            if (demand.CreatedByUserId == UserId)
            {
                return true;
            }

            // Pedido é do território: quem não é membro não vê, nem os públicos.
            if (!IsMember || demand.Status == DemandStatus.Cancelled || Blocked.Contains(demand.CreatedByUserId))
            {
                return false;
            }

            return demand.Visibility == DemandVisibility.Public || IsResident;
        }
    }
}
