using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.Membership;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Por que uma ação sobre pedidos não deu certo (o controller traduz em HTTP).</summary>
public enum DemandError
{
    /// <summary>Pedido ou oferta não existe ou a pessoa não pode vê-lo.</summary>
    NotFound,

    /// <summary>A pessoa vê, mas não pode fazer isso (ex.: só quem pediu aceita).</summary>
    Forbidden,

    /// <summary>O estado atual não permite (ex.: pedido já atendido, oferta repetida).</summary>
    Conflict,

    /// <summary>Dados inválidos.</summary>
    Invalid
}

/// <summary>Resultado de uma ação sobre pedidos.</summary>
public sealed record DemandResult<T>(T? Value, DemandError? Error, string? Message)
{
    public bool IsSuccess => Error is null;

    public static DemandResult<T> Ok(T value) => new(value, null, null);

    public static DemandResult<T> Fail(DemandError error, string message) => new(default, error, message);
}

/// <summary>Dados para abrir um pedido.</summary>
public sealed record CreateDemandInput(
    Guid TerritoryId,
    DemandKind Kind,
    string Title,
    string? Description,
    string? Category,
    long? BudgetCents,
    DateTime? NeededByUtc,
    DemandVisibility Visibility);

/// <summary>Dados para responder a um pedido.</summary>
public sealed record CreateOfferInput(string Message, long? PriceCents, string? Availability);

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
    private const int ScanBatchSize = 100;
    private const int MaxOffset = 5_000;

    private readonly IDemandRepository _demands;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public DemandService(
        IDemandRepository demands,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IEventBus eventBus)
    {
        _demands = demands;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    /// <summary>Abre um pedido. Só morador do território pede.</summary>
    public async Task<DemandResult<Demand>> CreateAsync(Guid userId, CreateDemandInput input, CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, input.TerritoryId, cancellationToken))
        {
            return DemandResult<Demand>.Fail(DemandError.Forbidden, "Only residents can create demands.");
        }

        Demand demand;
        try
        {
            var now = DateTime.UtcNow;
            demand = new Demand(
                Guid.NewGuid(), input.TerritoryId, userId, input.Kind, input.Title, input.Description ?? string.Empty,
                input.Category, input.BudgetCents, input.NeededByUtc, input.Visibility, DemandStatus.Active, null, now, now);
        }
        catch (ArgumentException ex)
        {
            return DemandResult<Demand>.Fail(DemandError.Invalid, ex.Message);
        }

        await _demands.AddAsync(demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<Demand>.Ok(demand);
    }

    /// <summary>
    /// Pedidos abertos do território (ou os meus, com <paramref name="mineOnly"/>), mais recentes primeiro.
    /// Pedido só para moradores, de quem a pessoa bloqueou ou cancelado (de outra pessoa) não aparece
    /// e não ocupa lugar na página.
    /// </summary>
    public async Task<DemandPage> ListAsync(
        Guid userId,
        Guid territoryId,
        bool mineOnly,
        DemandKind? kind,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        if (skip > MaxOffset)
        {
            return new DemandPage(Array.Empty<DemandSummary>(), false);
        }

        var viewer = await ViewerAsync(userId, territoryId, cancellationToken);
        var needed = (int)skip + size + 1;
        var visible = new List<Demand>();
        if (mineOnly)
        {
            var mine = await _demands.ListByCreatorAsync(territoryId, userId, cancellationToken);
            visible.AddRange(mine.Where(d => kind is null || d.Kind == kind));
        }
        else
        {
            var statuses = new[] { DemandStatus.Active };
            var rawOffset = 0;
            while (visible.Count < needed)
            {
                var batch = await _demands.ListByTerritoryAsync(territoryId, statuses, rawOffset, ScanBatchSize, cancellationToken);
                rawOffset += batch.Count;
                visible.AddRange(batch.Where(d => (kind is null || d.Kind == kind) && viewer.CanSee(d)));
                if (batch.Count < ScanBatchSize)
                {
                    break;
                }
            }
        }

        var page = visible.Skip((int)skip).Take(size).ToList();
        var summaries = await SummarizeAsync(userId, page, cancellationToken);
        return new DemandPage(summaries, visible.Count > skip + size);
    }

    /// <summary>Detalhe do pedido com as ofertas que a pessoa pode ver.</summary>
    public async Task<DemandResult<DemandDetail>> GetAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.NotFound, "Demand not found.");
        }

        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    /// <summary>Responde a um pedido aberto. Quem pediu não oferece; uma oferta em aberto por pessoa.</summary>
    public async Task<DemandResult<DemandOffer>> OfferAsync(
        Guid userId,
        Guid demandId,
        CreateOfferInput input,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return DemandResult<DemandOffer>.Fail(DemandError.NotFound, "Demand not found.");
        }

        if (demand.CreatedByUserId == userId)
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Forbidden, "You cannot offer on your own demand.");
        }

        if (await _memberships.GetByUserAndTerritoryAsync(userId, demand.TerritoryId, cancellationToken) is null)
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Forbidden, "Join the territory to make an offer.");
        }

        if (demand.Status != DemandStatus.Active)
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Conflict, "This demand is no longer open.");
        }

        var existing = await _demands.ListOffersAsync(demandId, cancellationToken);
        if (existing.Any(o => o.OfferedByUserId == userId && o.Status is DemandOfferStatus.Pending or DemandOfferStatus.Accepted))
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Conflict, "You already have an open offer on this demand.");
        }

        DemandOffer offer;
        try
        {
            var now = DateTime.UtcNow;
            offer = new DemandOffer(Guid.NewGuid(), demandId, userId, input.Message, input.PriceCents, input.Availability,
                DemandOfferStatus.Pending, now, now);
        }
        catch (ArgumentException ex)
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Invalid, ex.Message);
        }

        await _demands.AddOfferAsync(offer, cancellationToken);
        // Aviso antes do commit: a entrada do outbox vai na mesma gravação.
        await NotifyAsync(demand.CreatedByUserId, DemandNotificationKind.OfferReceived, demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<DemandOffer>.Ok(offer);
    }

    /// <summary>Quem pediu escolhe a oferta; as outras ofertas em aberto são recusadas na hora.</summary>
    public async Task<DemandResult<DemandDetail>> AcceptOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var (demand, offer, error) = await LoadForCreatorAsync(userId, demandId, offerId, cancellationToken);
        if (error is not null)
        {
            return DemandResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (demand!.Status != DemandStatus.Active || offer!.Status != DemandOfferStatus.Pending)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer can no longer be accepted.");
        }

        var now = DateTime.UtcNow;
        // A troca aberto → combinado é atômica: em dois aceites ao mesmo tempo, o segundo perde.
        if (!await _demands.TryAcceptAsync(demandId, offer.Id, now, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer can no longer be accepted.");
        }

        if (demand.Status == DemandStatus.Active)
        {
            demand.AcceptOffer(offer.Id, now);
        }

        offer.Accept(now);
        await _demands.UpdateOfferAsync(offer, cancellationToken);

        var others = (await _demands.ListOffersAsync(demandId, cancellationToken))
            .Where(o => o.Id != offer.Id && o.Status == DemandOfferStatus.Pending)
            .ToList();
        foreach (var other in others)
        {
            other.Decline(now);
            await _demands.UpdateOfferAsync(other, cancellationToken);
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferAccepted, demand, cancellationToken);
        foreach (var other in others)
        {
            await NotifyAsync(other.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    /// <summary>Quem pediu recusa uma oferta em aberto.</summary>
    public async Task<DemandResult<DemandDetail>> DeclineOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var (demand, offer, error) = await LoadForCreatorAsync(userId, demandId, offerId, cancellationToken);
        if (error is not null)
        {
            return DemandResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (offer!.Status != DemandOfferStatus.Pending)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer is no longer pending.");
        }

        offer.Decline(DateTime.UtcNow);
        await _demands.UpdateOfferAsync(offer, cancellationToken);
        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand!, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand!, cancellationToken));
    }

    /// <summary>Quem ofereceu desiste de uma oferta em aberto.</summary>
    public async Task<DemandResult<DemandDetail>> WithdrawOfferAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        var offer = await _demands.GetOfferAsync(offerId, cancellationToken);
        if (demand is null || offer is null || offer.DemandId != demandId || offer.OfferedByUserId != userId)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.NotFound, "Offer not found.");
        }

        if (offer.Status != DemandOfferStatus.Pending)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer is no longer pending.");
        }

        offer.Withdraw(DateTime.UtcNow);
        await _demands.UpdateOfferAsync(offer, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    /// <summary>Quem pediu cancela; ofertas em aberto são recusadas.</summary>
    public Task<DemandResult<DemandDetail>> CancelAsync(Guid userId, Guid demandId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(userId, demandId, cancel: true, cancellationToken);

    /// <summary>Quem pediu confirma que foi atendido (depois de aceitar uma oferta).</summary>
    public Task<DemandResult<DemandDetail>> FulfillAsync(Guid userId, Guid demandId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(userId, demandId, cancel: false, cancellationToken);

    private async Task<DemandResult<DemandDetail>> ChangeStatusAsync(
        Guid userId,
        Guid demandId,
        bool cancel,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.NotFound, "Demand not found.");
        }

        if (demand.CreatedByUserId != userId)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Forbidden, "Only who asked can change this demand.");
        }

        var now = DateTime.UtcNow;
        try
        {
            if (cancel)
            {
                demand.Cancel(now);
            }
            else
            {
                demand.Fulfill(now);
            }
        }
        catch (InvalidOperationException ex)
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, ex.Message);
        }

        await _demands.UpdateAsync(demand, cancellationToken);
        if (cancel)
        {
            // Avisa quem tinha oferta em aberto (que vira recusada) e quem já tinha sido escolhido.
            foreach (var offer in await _demands.ListOffersAsync(demandId, cancellationToken))
            {
                if (offer.Status == DemandOfferStatus.Pending)
                {
                    offer.Decline(now);
                    await _demands.UpdateOfferAsync(offer, cancellationToken);
                }
                else if (offer.Status != DemandOfferStatus.Accepted)
                {
                    continue;
                }

                await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.DemandCancelled, demand, cancellationToken);
            }
        }

        await _unitOfWork.CommitAsync(cancellationToken);

        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    private async Task<(Demand? Demand, DemandOffer? Offer, (DemandError Error, string Message)? Error)> LoadForCreatorAsync(
        Guid userId,
        Guid demandId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return (null, null, (DemandError.NotFound, "Demand not found."));
        }

        if (demand.CreatedByUserId != userId)
        {
            return (null, null, (DemandError.Forbidden, "Only who asked can choose offers."));
        }

        var offer = await _demands.GetOfferAsync(offerId, cancellationToken);
        if (offer is null || offer.DemandId != demandId)
        {
            return (null, null, (DemandError.NotFound, "Offer not found."));
        }

        return (demand, offer, null);
    }

    private async Task<DemandDetail> DetailAsync(Guid userId, Demand demand, CancellationToken cancellationToken)
    {
        var summary = (await SummarizeAsync(userId, new[] { demand }, cancellationToken))[0];
        var isCreator = demand.CreatedByUserId == userId;
        var offers = (await _demands.ListOffersAsync(demand.Id, cancellationToken))
            .Where(o => isCreator || o.OfferedByUserId == userId)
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

    private async Task<Viewer> ViewerAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        var isResident = await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        return new Viewer(userId, isResident, blocked);
    }

    private Task NotifyAsync(Guid recipient, DemandNotificationKind kind, Demand demand, CancellationToken cancellationToken) =>
        _eventBus.PublishAsync(
            new DemandNotificationEvent(recipient, kind, demand.Id, demand.TerritoryId, demand.Title, DateTime.UtcNow),
            cancellationToken);

    /// <summary>Quem está olhando: mora no território? bloqueou quem?</summary>
    private sealed record Viewer(Guid UserId, bool IsResident, IReadOnlyCollection<Guid> Blocked)
    {
        public bool CanSee(Demand demand)
        {
            if (demand.CreatedByUserId == UserId)
            {
                return true;
            }

            if (demand.Status == DemandStatus.Cancelled || Blocked.Contains(demand.CreatedByUserId))
            {
                return false;
            }

            return demand.Visibility == DemandVisibility.Public || IsResident;
        }
    }
}
