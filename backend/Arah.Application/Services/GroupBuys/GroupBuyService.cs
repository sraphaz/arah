using System.Globalization;
using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.GroupBuys;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Dados para abrir uma compra coletiva.</summary>
public sealed record CreateGroupBuyInput(
    Guid TerritoryId,
    string Title,
    string? Description,
    string Unit,
    int GoalQuantity,
    IReadOnlyList<GroupBuyTier> Tiers,
    DateTime DeadlineUtc,
    GroupBuyRecurrence Recurrence = GroupBuyRecurrence.None,
    string? Pickup = null,
    Guid? StoreItemId = null);

/// <summary>
/// Uma compra coletiva como a pessoa vê: totais, faixa alcançada e a adesão dela. <c>Pickup</c> só vem para quem
/// organizou e quem entrou; <c>Product</c>, enquanto o produto está no catálogo de produtores.
/// </summary>
public sealed record GroupBuySummary(
    GroupBuy GroupBuy,
    string OrganizerDisplayName,
    int TotalQuantity,
    int ParticipantCount,
    GroupBuyTier? ReachedTier,
    GroupBuyTier? NextTier,
    bool IsOrganizer,
    int? MyQuantity,
    bool IsJoinable,
    IReadOnlyList<string> ParticipantNames,
    GroupBuyNextItems? NextItems,
    string? Pickup,
    LocalProduct? Product);

/// <summary>A votação do que vem na próxima rodada: a contagem de cada item, quantas pessoas votaram e o que eu escolhi.</summary>
public sealed record GroupBuyNextItems(IReadOnlyList<GroupBuyItemVotes> Options, int VoterCount, IReadOnlyList<string> Mine);

/// <summary>Uma adesão com o nome da pessoa (só quem organizou vê a lista).</summary>
public sealed record GroupBuyParticipantView(GroupBuyParticipant Participant, string DisplayName);

/// <summary>Detalhe: resumo e, para quem organizou, a lista de quem entrou.</summary>
public sealed record GroupBuyDetail(GroupBuySummary Summary, IReadOnlyList<GroupBuyParticipantView> Participants);

/// <summary>Uma página de compras coletivas e se ainda há mais.</summary>
public sealed record GroupBuyPage(IReadOnlyList<GroupBuySummary> Items, bool HasMore);

/// <summary>
/// Compra coletiva (FASE17): o organizador abre a compra com meta, faixas de preço e prazo;
/// os membros do território entram com a quantidade que querem; quanto mais gente, menor o
/// preço. O organizador fecha (confirma) ou cancela, e quem entrou é avisado. Se a compra se
/// repete, fechar uma rodada abre a próxima. O pagamento é
/// combinado em reais com o organizador; não depende da moeda territorial.
/// </summary>
public sealed class GroupBuyService
{
    public const int MaxPageSize = 50;
    public static readonly TimeSpan MinDeadlineAhead = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaxDeadlineAhead = TimeSpan.FromDays(180);
    private const int MaxOffset = 5_000;
    private const int AvatarNames = 5;

    private readonly IGroupBuyRepository _groupBuys;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly IOutbox _outbox;
    private readonly ProducerCatalogService _producers;

    public GroupBuyService(
        IGroupBuyRepository groupBuys,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        IOutbox outbox,
        ProducerCatalogService producers)
    {
        _groupBuys = groupBuys;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _outbox = outbox;
        _producers = producers;
    }

    /// <summary>Abre uma compra coletiva. Só morador verificado organiza; o prazo fica entre 1 hora e 180 dias.</summary>
    public async Task<CommunityResult<GroupBuyDetail>> CreateAsync(Guid userId, CreateGroupBuyInput input, CancellationToken cancellationToken)
    {
        if (!await _accessEvaluator.IsResidentAsync(userId, input.TerritoryId, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Forbidden, "Only residents can organize a group buy.");
        }

        var now = DateTime.UtcNow;
        var deadline = DateTime.SpecifyKind(input.DeadlineUtc, DateTimeKind.Utc);
        if (deadline < now + MinDeadlineAhead || deadline > now + MaxDeadlineAhead)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, "The deadline must be between 1 hour and 180 days from now.");
        }

        if (input.StoreItemId is { } itemId)
        {
            var products = await _producers.FindProductsAsync(new[] { itemId }, cancellationToken);
            if (!products.TryGetValue(itemId, out var product) || product.Store.TerritoryId != input.TerritoryId)
            {
                return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, "Choose a product for sale from a local producer of this territory.");
            }
        }

        GroupBuy groupBuy;
        try
        {
            groupBuy = new GroupBuy(Guid.NewGuid(), input.TerritoryId, userId, input.Title, input.Description ?? string.Empty,
                input.Unit, input.GoalQuantity, input.Tiers, deadline, GroupBuyStatus.Open, now, now, input.Recurrence, pickup: input.Pickup,
                storeItemId: input.StoreItemId);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _groupBuys.AddAsync(groupBuy, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return CommunityResult<GroupBuyDetail>.Ok(await DetailAsync(userId, groupBuy, cancellationToken));
    }

    /// <summary>Compras abertas do território (só para membros) ou as minhas (organizei ou entrei).</summary>
    public async Task<GroupBuyPage> ListAsync(
        Guid userId,
        Guid territoryId,
        bool mineOnly,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        if (skip > MaxOffset)
        {
            return new GroupBuyPage(Array.Empty<GroupBuySummary>(), false);
        }

        IReadOnlyList<GroupBuy> rows;
        if (mineOnly)
        {
            rows = await _groupBuys.ListMineAsync(territoryId, userId, (int)skip, size + 1, cancellationToken);
        }
        else
        {
            if (!await IsMemberAsync(userId, territoryId, cancellationToken))
            {
                return new GroupBuyPage(Array.Empty<GroupBuySummary>(), false);
            }

            // Quem a pessoa bloqueou não aparece como organizador para ela (filtrado antes de paginar).
            var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
            rows = await _groupBuys.ListOpenByTerritoryAsync(territoryId, blocked.ToList(), (int)skip, size + 1, cancellationToken);
        }

        var page = rows.Take(size).ToList();
        return new GroupBuyPage(await SummarizeAsync(userId, page, cancellationToken), rows.Count > size);
    }

    /// <summary>Detalhe (membros do território, quem organizou ou quem entrou).</summary>
    public async Task<CommunityResult<GroupBuyDetail>> GetAsync(Guid userId, Guid groupBuyId, CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        if (groupBuy is null || !await CanSeeAsync(userId, groupBuy, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.NotFound, "Group buy not found.");
        }

        return CommunityResult<GroupBuyDetail>.Ok(await DetailAsync(userId, groupBuy, cancellationToken));
    }

    /// <summary>
    /// Entra (ou muda a quantidade). Precisa ser membro do território e a compra precisa estar aberta
    /// e no prazo. Quem organizou também pode entrar. Ao bater a meta, quem organizou é avisado.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> JoinAsync(Guid userId, Guid groupBuyId, int quantity, CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        if (groupBuy is null || !await CanSeeAsync(userId, groupBuy, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.NotFound, "Group buy not found.");
        }

        if (quantity < 1 || quantity > GroupBuyParticipant.MaxQuantity)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, $"Quantity must be between 1 and {GroupBuyParticipant.MaxQuantity}.");
        }

        if (!await IsMemberAsync(userId, groupBuy.TerritoryId, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Forbidden, "Join the territory to take part.");
        }

        if (await _blocks.ExistsAsync(groupBuy.OrganizerUserId, userId, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Forbidden, "You cannot take part in this group buy.");
        }

        var before = await TotalAsync(groupBuyId, cancellationToken);
        var existing = await _groupBuys.GetParticipantAsync(groupBuyId, userId, cancellationToken);
        // Hora lida logo antes da gravação condicional, que confere o prazo.
        var now = DateTime.UtcNow;
        var participant = new GroupBuyParticipant(groupBuyId, userId, quantity, existing?.JoinedAtUtc ?? now, now);
        if (!await _groupBuys.TryUpsertParticipantAsync(participant, now, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "This group buy is no longer taking part.");
        }

        var after = await TotalAsync(groupBuyId, cancellationToken);
        if (before < groupBuy.GoalQuantity && after >= groupBuy.GoalQuantity && groupBuy.OrganizerUserId != userId)
        {
            await NotifyAsync(new[] { groupBuy.OrganizerUserId }, GroupBuyNotificationKind.GoalReached, groupBuy, null, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        return await FreshDetailAsync(userId, groupBuyId, cancellationToken);
    }

    /// <summary>Sai da compra (aberta e no prazo).</summary>
    public async Task<CommunityResult<GroupBuyDetail>> LeaveAsync(Guid userId, Guid groupBuyId, CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        if (groupBuy is null || !await CanSeeAsync(userId, groupBuy, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.NotFound, "Group buy not found.");
        }

        if (await _groupBuys.GetParticipantAsync(groupBuyId, userId, cancellationToken) is null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "You are not taking part in this group buy.");
        }

        if (!await _groupBuys.TryRemoveParticipantAsync(groupBuyId, userId, DateTime.UtcNow, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "This group buy is closed; talk to who organized it.");
        }

        return await FreshDetailAsync(userId, groupBuyId, cancellationToken);
    }

    /// <summary>
    /// Quem organizou fecha a compra (mesmo antes do prazo). Todos que entraram são avisados com o
    /// preço da faixa alcançada. Precisa ter ao menos uma adesão. Se a compra se repete e quem organizou
    /// continua morador, a próxima rodada abre junto, sem ninguém dentro.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> ConfirmAsync(Guid userId, Guid groupBuyId, CancellationToken cancellationToken)
    {
        var (groupBuy, error) = await LoadOwnAsync(userId, groupBuyId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var canOrganize = await _accessEvaluator.IsResidentAsync(userId, groupBuy!.TerritoryId, cancellationToken);
        var now = DateTime.UtcNow;

        // Trava a compra, lê quem entrou, fecha, abre a próxima rodada e grava o aviso de uma vez só.
        var closing = await _groupBuys.TryCloseAsync(
            groupBuyId,
            GroupBuyStatus.Confirmed,
            requireParticipants: true,
            now,
            (current, participants) =>
            {
                var tier = current.ReachedTier(participants.Sum(p => p.Quantity));
                var nextRound = canOrganize ? current.NextRound(Guid.NewGuid(), now, participants) : null;
                var notice = Notification(participants, userId, GroupBuyNotificationKind.Confirmed, current,
                    tier is null ? null : PriceLabel(tier.PriceCents), nextRound is not null);
                return new GroupBuyClosingEffects(notice, nextRound);
            },
            cancellationToken);
        return await FinishCloseAsync(userId, groupBuyId, closing, "Only an open group buy can be confirmed.", cancellationToken);
    }

    /// <summary>
    /// Quem organizou diz de quanto em quanto tempo a compra se repete, ou para a repetição
    /// (<see cref="GroupBuyRecurrence.None"/>). Só com a rodada aberta.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> SetRecurrenceAsync(
        Guid userId,
        Guid groupBuyId,
        GroupBuyRecurrence recurrence,
        CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnAsync(userId, groupBuyId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        return await _groupBuys.TrySetRecurrenceAsync(groupBuyId, recurrence, DateTime.UtcNow, cancellationToken)
            ? await FreshDetailAsync(userId, groupBuyId, cancellationToken)
            : CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "Only an open group buy can change how it repeats.");
    }

    /// <summary>
    /// Quem organizou diz onde e quando retirar, ou tira o que disse (vazio), com a compra aberta ou fechada. Se ela
    /// já fechou, quem entrou é avisado da novidade.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> SetPickupAsync(
        Guid userId,
        Guid groupBuyId,
        string? pickup,
        CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnAsync(userId, groupBuyId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var place = GroupBuy.NormalizePickup(pickup);
        if (place?.Length > GroupBuy.MaxPickupLength)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, $"Pickup must have at most {GroupBuy.MaxPickupLength} characters.");
        }

        var change = await _groupBuys.TrySetPickupAsync(
            groupBuyId,
            place,
            DateTime.UtcNow,
            (current, participants) => current.Status == GroupBuyStatus.Confirmed && place is not null && place != current.Pickup
                ? Notification(participants, userId, GroupBuyNotificationKind.PickupChanged, current, null)
                : null,
            cancellationToken);
        if (!change.Saved)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "This group buy was cancelled.");
        }

        await EnqueueAsync(change.MessageToEnqueue, cancellationToken);
        return await FreshDetailAsync(userId, groupBuyId, cancellationToken);
    }

    /// <summary>
    /// Quem organizou diz o que pode vir na próxima rodada, para quem entrou votar, ou tira a votação
    /// (lista vazia). Só com a rodada aberta e numa compra que se repete. Mudar a lista mantém os votos
    /// nos itens que ficam.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> SetNextItemsAsync(
        Guid userId,
        Guid groupBuyId,
        IReadOnlyList<string?> names,
        CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnAsync(userId, groupBuyId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        if (GroupBuyItems.NormalizeOptions(names) is not { } options)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid,
                $"List {GroupBuyItems.MinOptions} to {GroupBuyItems.MaxOptions} different items with up to {GroupBuyItems.MaxNameLength} characters, or none.");
        }

        return await _groupBuys.TrySetNextItemOptionsAsync(groupBuyId, options, DateTime.UtcNow, cancellationToken)
            ? await FreshDetailAsync(userId, groupBuyId, cancellationToken)
            : CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "Only an open group buy that repeats can ask what comes next.");
    }

    /// <summary>
    /// Quem entrou escolhe o que quer na próxima rodada; vale a última escolha, e a lista vazia tira o voto.
    /// Só com a compra aberta e no prazo.
    /// </summary>
    public async Task<CommunityResult<GroupBuyDetail>> VoteNextItemsAsync(
        Guid userId,
        Guid groupBuyId,
        IReadOnlyList<string?> choices,
        CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        if (groupBuy is null || !await CanSeeAsync(userId, groupBuy, cancellationToken))
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.NotFound, "Group buy not found.");
        }

        if (await _groupBuys.GetParticipantAsync(groupBuyId, userId, cancellationToken) is null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Forbidden, "Join the group buy to vote.");
        }

        var options = groupBuy.NextItemOptions;
        if (!groupBuy.HasNextItemsVote)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "There is nothing to vote on.");
        }

        if (GroupBuyItems.NormalizeVote(options, choices) is not { } votes)
        {
            return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Invalid, "Choose only items from the list.");
        }

        return await _groupBuys.TrySetNextItemVotesAsync(groupBuyId, userId, options, votes, DateTime.UtcNow, cancellationToken)
            ? await FreshDetailAsync(userId, groupBuyId, cancellationToken)
            : CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "The vote changed or is closed; check the options again.");
    }

    /// <summary>Quem organizou cancela a compra aberta; todos que entraram são avisados e a repetição acaba.</summary>
    public async Task<CommunityResult<GroupBuyDetail>> CancelAsync(Guid userId, Guid groupBuyId, CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnAsync(userId, groupBuyId, cancellationToken);
        if (error is not null)
        {
            return CommunityResult<GroupBuyDetail>.Fail(error.Value.Error, error.Value.Message);
        }

        var closing = await _groupBuys.TryCloseAsync(
            groupBuyId,
            GroupBuyStatus.Cancelled,
            requireParticipants: false,
            DateTime.UtcNow,
            (current, participants) =>
                new GroupBuyClosingEffects(Notification(participants, userId, GroupBuyNotificationKind.Cancelled, current, null)),
            cancellationToken);
        return await FinishCloseAsync(userId, groupBuyId, closing, "Only an open group buy can be cancelled.", cancellationToken);
    }

    private async Task<CommunityResult<GroupBuyDetail>> FinishCloseAsync(
        Guid userId,
        Guid groupBuyId,
        GroupBuyClosing closing,
        string notOpenMessage,
        CancellationToken cancellationToken)
    {
        switch (closing.Outcome)
        {
            case GroupBuyCloseOutcome.NoParticipants:
                return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, "Nobody has joined yet.");
            case GroupBuyCloseOutcome.NotOpen:
                return CommunityResult<GroupBuyDetail>.Fail(CommunityError.Conflict, notOpenMessage);
        }

        await EnqueueAsync(closing.MessageToEnqueue, cancellationToken);
        return await FreshDetailAsync(userId, groupBuyId, cancellationToken);
    }

    /// <summary>Só há o que enfileirar quando o repositório não grava o aviso junto com a mudança (InMemory).</summary>
    private async Task EnqueueAsync(OutboxMessage? message, CancellationToken cancellationToken)
    {
        if (message is not null)
        {
            await _outbox.EnqueueAsync(message, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }
    }

    private static OutboxMessage? Notification(
        IReadOnlyList<GroupBuyParticipant> participants,
        Guid organizerId,
        GroupBuyNotificationKind kind,
        GroupBuy groupBuy,
        string? priceLabel,
        bool nextRoundOpened = false) =>
        GroupBuyNotificationHandler.BuildMessage(new GroupBuyNotificationEvent(
            participants.Select(p => p.UserId).Where(id => id != organizerId).ToList(),
            kind,
            groupBuy.Id,
            groupBuy.TerritoryId,
            groupBuy.Title,
            priceLabel,
            DateTime.UtcNow,
            nextRoundOpened));

    private async Task<(GroupBuy? GroupBuy, (CommunityError Error, string Message)? Error)> LoadOwnAsync(
        Guid userId,
        Guid groupBuyId,
        CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        if (groupBuy is null || !await CanSeeAsync(userId, groupBuy, cancellationToken))
        {
            return (null, (CommunityError.NotFound, "Group buy not found."));
        }

        return groupBuy.OrganizerUserId != userId
            ? (null, (CommunityError.Forbidden, "Only who organized can do this."))
            : (groupBuy, null);
    }

    private async Task<CommunityResult<GroupBuyDetail>> FreshDetailAsync(Guid userId, Guid groupBuyId, CancellationToken cancellationToken)
    {
        var groupBuy = await _groupBuys.GetByIdAsync(groupBuyId, cancellationToken);
        return groupBuy is null
            ? CommunityResult<GroupBuyDetail>.Fail(CommunityError.NotFound, "Group buy not found.")
            : CommunityResult<GroupBuyDetail>.Ok(await DetailAsync(userId, groupBuy, cancellationToken));
    }

    private async Task<GroupBuyDetail> DetailAsync(Guid userId, GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        var summary = (await SummarizeAsync(userId, new[] { groupBuy }, cancellationToken))[0];
        if (groupBuy.OrganizerUserId != userId)
        {
            return new GroupBuyDetail(summary, Array.Empty<GroupBuyParticipantView>());
        }

        var participants = await _groupBuys.ListParticipantsAsync(groupBuy.Id, cancellationToken);
        var names = await NamesAsync(participants.Select(p => p.UserId), cancellationToken);
        return new GroupBuyDetail(
            summary,
            participants.Select(p => new GroupBuyParticipantView(p, names.GetValueOrDefault(p.UserId) ?? string.Empty)).ToList());
    }

    private async Task<IReadOnlyList<GroupBuySummary>> SummarizeAsync(
        Guid userId,
        IReadOnlyList<GroupBuy> groupBuys,
        CancellationToken cancellationToken)
    {
        if (groupBuys.Count == 0)
        {
            return Array.Empty<GroupBuySummary>();
        }

        var now = DateTime.UtcNow;
        var totals = await _groupBuys.GetTotalsAsync(groupBuys.Select(g => g.Id).ToList(), cancellationToken);
        var organizers = await NamesAsync(groupBuys.Select(g => g.OrganizerUserId), cancellationToken);
        var products = await _producers.FindProductsAsync(
            groupBuys.Select(g => g.StoreItemId).OfType<Guid>().Distinct().ToList(), cancellationToken);
        var result = new List<GroupBuySummary>(groupBuys.Count);
        foreach (var groupBuy in groupBuys)
        {
            var total = totals.GetValueOrDefault(groupBuy.Id) ?? new GroupBuyTotals(0, 0);
            var participants = await _groupBuys.ListParticipantsAsync(groupBuy.Id, cancellationToken);
            var mine = participants.FirstOrDefault(p => p.UserId == userId);
            var avatarNames = await NamesAsync(participants.Take(AvatarNames).Select(p => p.UserId), cancellationToken);
            result.Add(new GroupBuySummary(
                groupBuy,
                organizers.GetValueOrDefault(groupBuy.OrganizerUserId) ?? string.Empty,
                total.TotalQuantity,
                total.ParticipantCount,
                groupBuy.ReachedTier(total.TotalQuantity),
                groupBuy.NextTier(total.TotalQuantity),
                groupBuy.OrganizerUserId == userId,
                mine?.Quantity,
                groupBuy.IsJoinable(now),
                participants.Take(AvatarNames).Select(p => avatarNames.GetValueOrDefault(p.UserId) ?? string.Empty).ToList(),
                NextItems(groupBuy, participants, mine),
                groupBuy.OrganizerUserId == userId || mine is not null ? groupBuy.Pickup : null,
                groupBuy.StoreItemId is { } itemId ? products.GetValueOrDefault(itemId) : null));
        }

        return result;
    }

    private static GroupBuyNextItems? NextItems(GroupBuy groupBuy, IReadOnlyList<GroupBuyParticipant> participants, GroupBuyParticipant? mine) =>
        groupBuy.HasNextItemsVote
            ? new GroupBuyNextItems(
                GroupBuyItems.Tally(groupBuy.NextItemOptions, participants),
                GroupBuyItems.CountVoters(groupBuy.NextItemOptions, participants),
                mine?.NextItemVotes ?? Array.Empty<string>())
            : null;

    private async Task<int> TotalAsync(Guid groupBuyId, CancellationToken cancellationToken)
    {
        var totals = await _groupBuys.GetTotalsAsync(new[] { groupBuyId }, cancellationToken);
        return totals.GetValueOrDefault(groupBuyId)?.TotalQuantity ?? 0;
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

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken) is not null;

    /// <summary>Membros do território veem; quem organizou e quem entrou sempre veem a sua.</summary>
    private async Task<bool> CanSeeAsync(Guid userId, GroupBuy groupBuy, CancellationToken cancellationToken)
    {
        if (groupBuy.OrganizerUserId == userId ||
            await _groupBuys.GetParticipantAsync(groupBuy.Id, userId, cancellationToken) is not null)
        {
            return true;
        }

        if (!await IsMemberAsync(userId, groupBuy.TerritoryId, cancellationToken))
        {
            return false;
        }

        var blocked = await _blocks.GetBlockedUserIdsAsync(userId, cancellationToken);
        return !blocked.Contains(groupBuy.OrganizerUserId);
    }

    /// <summary>Preço em reais no formato brasileiro (R$ 2.400,00), sem depender da cultura do servidor.</summary>
    internal static string PriceLabel(long cents)
    {
        var reais = (cents / 100m).ToString("#,##0.00", CultureInfo.InvariantCulture);
        return "R$ " + reais.Replace(",", "\u0001").Replace(".", ",").Replace("\u0001", ".");
    }

    private Task NotifyAsync(
        IReadOnlyCollection<Guid> recipients,
        GroupBuyNotificationKind kind,
        GroupBuy groupBuy,
        string? priceLabel,
        CancellationToken cancellationToken) =>
        recipients.Count == 0
            ? Task.CompletedTask
            : _eventBus.PublishAsync(
                new GroupBuyNotificationEvent(recipients, kind, groupBuy.Id, groupBuy.TerritoryId, groupBuy.Title, priceLabel, DateTime.UtcNow),
                cancellationToken);
}
