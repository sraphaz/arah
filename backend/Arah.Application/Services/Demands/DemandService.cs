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
        CancellationToken cancellationToken)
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
            var mine = await _demands.ListByCreatorAsync(territoryId, userId, kind, (int)skip, size + 1, cancellationToken);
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
            var batch = await _demands.ListByTerritoryAsync(territoryId, statuses, rawOffset, ScanBatchSize, cancellationToken);
            rawOffset += batch.Count;
            visible.AddRange(batch.Where(d => (kind is null || d.Kind == kind) && viewer.CanSee(d)));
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
    public async Task<DemandResult<DemandDetail>> GetAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.NotFound, "Demand not found.");
        }

        return DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
    }

    /// <summary>
    /// Responde a um pedido aberto. Precisa ser membro do território, não pode ser quem pediu nem
    /// alguém que quem pediu bloqueou; uma oferta em aberto por pessoa (garantido no banco).
    /// </summary>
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

        // Quem pediu bloqueou esta pessoa: a oferta não chega (como em conexões e mensagens).
        if (await _blocks.ExistsAsync(demand.CreatedByUserId, userId, cancellationToken))
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Forbidden, "You cannot make an offer on this demand.");
        }

        if (demand.Status != DemandStatus.Active)
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Conflict, "This demand is no longer open.");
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

        if (!await _demands.TryAddOfferAsync(offer, cancellationToken))
        {
            return DemandResult<DemandOffer>.Fail(DemandError.Conflict, "You already have an open offer on this demand.");
        }

        // Aviso antes do commit: a entrada do outbox vai na mesma gravação.
        await NotifyAsync(demand.CreatedByUserId, DemandNotificationKind.OfferReceived, demand, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return DemandResult<DemandOffer>.Ok(offer);
    }

    /// <summary>
    /// Quem pediu escolhe a oferta; as outras ofertas em aberto são recusadas. A oferta só vira
    /// escolhida se ainda estiver pendente, e o pedido só vira combinado se ainda estiver aberto:
    /// de duas ações simultâneas (dois aceites, aceite e desistência, aceite e cancelamento), uma perde com 409.
    /// </summary>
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

        var conflict = DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer can no longer be accepted.");
        if (demand!.Status != DemandStatus.Active || offer!.Status != DemandOfferStatus.Pending)
        {
            return conflict;
        }

        var now = DateTime.UtcNow;
        if (!await _demands.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Accepted, now, cancellationToken))
        {
            return conflict;
        }

        if (!await _demands.TryChangeStatusAsync(demandId, new[] { DemandStatus.Active }, DemandStatus.Accepted, offer.Id, now, cancellationToken))
        {
            // Outro aceite (ou o cancelamento) chegou antes: a oferta volta a ficar pendente.
            await _demands.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Accepted, DemandOfferStatus.Pending, now, cancellationToken);
            return conflict;
        }

        var declined = new List<DemandOffer>();
        foreach (var other in await _demands.ListOffersAsync(demandId, cancellationToken))
        {
            if (other.Id != offer.Id &&
                await _demands.TryChangeOfferStatusAsync(other.Id, DemandOfferStatus.Pending, DemandOfferStatus.Declined, now, cancellationToken))
            {
                declined.Add(other);
            }
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferAccepted, demand, cancellationToken);
        foreach (var other in declined)
        {
            await NotifyAsync(other.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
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

        if (!await _demands.TryChangeOfferStatusAsync(offer!.Id, DemandOfferStatus.Pending, DemandOfferStatus.Declined, DateTime.UtcNow, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer is no longer pending.");
        }

        await NotifyAsync(offer.OfferedByUserId, DemandNotificationKind.OfferDeclined, demand!, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, demandId, cancellationToken);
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

        if (!await _demands.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Withdrawn, DateTime.UtcNow, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "This offer is no longer pending.");
        }

        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    /// <summary>
    /// Quem pediu cancela (aberto ou combinado). Ofertas em aberto são recusadas; quem tinha oferta
    /// em aberto e quem tinha sido escolhido são avisados.
    /// </summary>
    public async Task<DemandResult<DemandDetail>> CancelAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var (demand, error) = await LoadOwnDemandAsync(userId, demandId, cancellationToken);
        if (error is not null)
        {
            return DemandResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var now = DateTime.UtcNow;
        if (!await _demands.TryChangeStatusAsync(
                demandId, new[] { DemandStatus.Active, DemandStatus.Accepted }, DemandStatus.Cancelled, null, now, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "Only an open or accepted demand can be cancelled.");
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
    public async Task<DemandResult<DemandDetail>> FulfillAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnDemandAsync(userId, demandId, cancellationToken);
        if (error is not null)
        {
            return DemandResult<DemandDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (!await _demands.TryChangeStatusAsync(
                demandId, new[] { DemandStatus.Accepted }, DemandStatus.Fulfilled, null, DateTime.UtcNow, cancellationToken))
        {
            return DemandResult<DemandDetail>.Fail(DemandError.Conflict, "Only an accepted demand can be fulfilled.");
        }

        return await FreshDetailAsync(userId, demandId, cancellationToken);
    }

    private async Task<(Demand? Demand, (DemandError Error, string Message)? Error)> LoadOwnDemandAsync(
        Guid userId,
        Guid demandId,
        CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        if (demand is null || !await CanSeeAsync(userId, demand, cancellationToken))
        {
            return (null, (DemandError.NotFound, "Demand not found."));
        }

        return demand.CreatedByUserId != userId
            ? (null, (DemandError.Forbidden, "Only who asked can change this demand."))
            : (demand, null);
    }

    /// <summary>Lê de novo depois de uma mudança (as trocas atômicas gravam direto no banco).</summary>
    private async Task<DemandResult<DemandDetail>> FreshDetailAsync(Guid userId, Guid demandId, CancellationToken cancellationToken)
    {
        var demand = await _demands.GetByIdAsync(demandId, cancellationToken);
        return demand is null
            ? DemandResult<DemandDetail>.Fail(DemandError.NotFound, "Demand not found.")
            : DemandResult<DemandDetail>.Ok(await DetailAsync(userId, demand, cancellationToken));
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
        var blocked = isCreator
            ? await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken)
            : (IReadOnlyCollection<Guid>)Array.Empty<Guid>();
        // Quem pediu não vê ofertas de quem bloqueou (inclusive as feitas antes do bloqueio).
        var offers = (await _demands.ListOffersAsync(demand.Id, cancellationToken))
            .Where(o => isCreator ? !blocked.Contains(o.OfferedByUserId) : o.OfferedByUserId == userId)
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
        var isMember = await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is not null;
        var isResident = isMember && await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        return new Viewer(userId, isMember, isResident, blocked);
    }

    private Task NotifyAsync(Guid recipient, DemandNotificationKind kind, Demand demand, CancellationToken cancellationToken) =>
        _eventBus.PublishAsync(
            new DemandNotificationEvent(recipient, kind, demand.Id, demand.TerritoryId, demand.Title, DateTime.UtcNow),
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
