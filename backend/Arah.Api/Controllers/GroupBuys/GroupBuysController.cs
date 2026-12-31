using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.GroupBuys;
using Arah.Api.Contracts.Media;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.GroupBuys;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Compra coletiva (FASE17): quanto mais gente entra, menor o preço. Só membros do
/// território veem; só moradores organizam. O pagamento é combinado com quem organizou.
/// </summary>
[ApiController]
[Route("api/v1/group-buys")]
[Produces("application/json")]
[Tags("Group buys")]
public sealed class GroupBuysController : ControllerBase
{
    private readonly GroupBuyService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly EntityMediaService _media;

    public GroupBuysController(GroupBuyService service, CurrentUserAccessor currentUserAccessor, EntityMediaService media)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
        _media = media;
    }

    /// <summary>Compras abertas do território (as que fecham antes primeiro) ou as minhas (<c>scope=mine</c>). Query: territoryId, scope, pageNumber, pageSize (até 50).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListGroupBuysResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListGroupBuysResponse>> List(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? scope = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListAsync(
            userId.Value, territoryId, string.Equals(scope, "mine", StringComparison.OrdinalIgnoreCase), pageNumber, pageSize, cancellationToken);
        var media = await _media.ListAsync(MediaOwnerType.GroupBuy, page.Items.Select(i => i.GroupBuy.Id).ToList(), cancellationToken);
        return Ok(new ListGroupBuysResponse(page.Items.Select(i => ToResponse(i, media)).ToList(), page.HasMore));
    }

    /// <summary>Abre uma compra coletiva (só moradores). Prazo entre 1 hora e 180 dias; de 1 a 5 faixas de preço que não sobem. Pode se repetir (<c>recurrence</c>).</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GroupBuyDetailResponse>> Create([FromBody] CreateGroupBuyRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (ParseRecurrence(request.Recurrence ?? nameof(GroupBuyRecurrence.None)) is not { } recurrence) return UnknownRecurrence();
        var result = await _service.CreateAsync(
            userId.Value,
            new CreateGroupBuyInput(
                request.TerritoryId,
                request.Title ?? string.Empty,
                request.Description,
                request.Unit ?? string.Empty,
                request.GoalQuantity,
                (request.Tiers ?? Array.Empty<GroupBuyTierDto>()).Select(t => new GroupBuyTier(t.MinQuantity, t.PriceCents)).ToList(),
                request.DeadlineUtc,
                recurrence,
                request.Pickup,
                request.StoreItemId),
            cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(Get), new { groupBuyId = result.Value!.Summary.GroupBuy.Id }, await DetailAsync(result.Value!, cancellationToken));
    }

    /// <summary>Detalhe. Quem organizou vê também quem entrou e com quanto.</summary>
    [HttpGet("{groupBuyId:guid}")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<GroupBuyDetailResponse>> Get(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.GetAsync(userId, groupBuyId, ct), cancellationToken);

    /// <summary>Entra (ou muda a quantidade). 409 se a compra fechou ou passou do prazo.</summary>
    [HttpPut("{groupBuyId:guid}/participation")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Join(Guid groupBuyId, [FromBody] JoinGroupBuyRequest request, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.JoinAsync(userId, groupBuyId, request.Quantity, ct), cancellationToken);

    /// <summary>Sai da compra (aberta e no prazo).</summary>
    [HttpDelete("{groupBuyId:guid}/participation")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Leave(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.LeaveAsync(userId, groupBuyId, ct), cancellationToken);

    /// <summary>Muda ou para a repetição (quem organizou), com a rodada aberta. 409 se ela já fechou.</summary>
    [HttpPut("{groupBuyId:guid}/recurrence")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupBuyDetailResponse>> SetRecurrence(
        Guid groupBuyId,
        [FromBody] SetGroupBuyRecurrenceRequest request,
        CancellationToken cancellationToken) =>
        ParseRecurrence(request.Recurrence) is { } recurrence
            ? await RunAsync((userId, ct) => _service.SetRecurrenceAsync(userId, groupBuyId, recurrence, ct), cancellationToken)
            : UnknownRecurrence();

    /// <summary>
    /// Diz onde e quando retirar (quem organizou), com a compra aberta ou fechada; vazio tira. Se ela já fechou, quem
    /// entrou é avisado. 409 se foi cancelada.
    /// </summary>
    [HttpPut("{groupBuyId:guid}/pickup")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> SetPickup(
        Guid groupBuyId,
        [FromBody] SetGroupBuyPickupRequest request,
        CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.SetPickupAsync(userId, groupBuyId, request.Pickup, ct), cancellationToken);

    /// <summary>
    /// Diz o que pode vir na próxima rodada, para quem entrou votar (quem organizou): de 2 a 10 itens, ou nenhum para
    /// tirar a votação. 409 se a rodada já fechou ou se a compra não se repete.
    /// </summary>
    [HttpPut("{groupBuyId:guid}/next-items")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupBuyDetailResponse>> SetNextItems(
        Guid groupBuyId,
        [FromBody] GroupBuyItemsRequest request,
        CancellationToken cancellationToken) =>
        request.Items is { } items
            ? await RunAsync((userId, ct) => _service.SetNextItemsAsync(userId, groupBuyId, items, ct), cancellationToken)
            : MissingItems();

    /// <summary>
    /// Escolhe o que quer na próxima rodada, entre as opções (quem entrou). Vale a última escolha; lista vazia tira o
    /// voto. 409 se a compra fechou, passou do prazo ou não tem votação.
    /// </summary>
    [HttpPut("{groupBuyId:guid}/next-items/vote")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupBuyDetailResponse>> VoteNextItems(
        Guid groupBuyId,
        [FromBody] GroupBuyItemsRequest request,
        CancellationToken cancellationToken) =>
        request.Items is { } items
            ? await RunAsync((userId, ct) => _service.VoteNextItemsAsync(userId, groupBuyId, items, ct), cancellationToken)
            : MissingItems();

    /// <summary>
    /// Fecha a compra (quem organizou); quem entrou é avisado com o preço da faixa alcançada. Se ela se repete, a
    /// próxima rodada abre junto e vem em <c>nextRoundId</c>.
    /// </summary>
    [HttpPost("{groupBuyId:guid}/confirm")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Confirm(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.ConfirmAsync(userId, groupBuyId, ct), cancellationToken);

    /// <summary>Cancela a compra (quem organizou); quem entrou é avisado.</summary>
    [HttpPost("{groupBuyId:guid}/cancel")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Cancel(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.CancelAsync(userId, groupBuyId, ct), cancellationToken);

    private async Task<ActionResult<GroupBuyDetailResponse>> RunAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<GroupBuyDetail>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(await DetailAsync(result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    private ActionResult Failure(CommunityError error, string? message) => error switch
    {
        CommunityError.NotFound => NotFound(new { error = message }),
        // 403 e não 401: o app trata 401 como sessão expirada.
        CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = message }),
        CommunityError.Conflict => Conflict(new { error = message }),
        _ => BadRequest(new { error = message })
    };

    private static GroupBuyRecurrence? ParseRecurrence(string? value) =>
        Enum.TryParse<GroupBuyRecurrence>(value, ignoreCase: true, out var recurrence) && Enum.IsDefined(recurrence) ? recurrence : null;

    private ActionResult UnknownRecurrence() =>
        BadRequest(new { error = $"recurrence must be one of: {string.Join(", ", Enum.GetNames<GroupBuyRecurrence>())}." });

    private ActionResult MissingItems() => BadRequest(new { error = "items is required." });

    private static GroupBuyNextItemsResponse? NextItems(GroupBuyNextItems? vote) => vote is null
        ? null
        : new GroupBuyNextItemsResponse(
            vote.Options.Select(o => new GroupBuyNextItemResponse(o.Name, o.Votes, vote.Mine.Contains(o.Name, StringComparer.OrdinalIgnoreCase))).ToList(),
            vote.VoterCount);

    private static GroupBuyTierDto? Tier(GroupBuyTier? tier) => tier is null ? null : new GroupBuyTierDto(tier.MinQuantity, tier.PriceCents);

    private async Task<GroupBuyDetailResponse> DetailAsync(GroupBuyDetail detail, CancellationToken cancellationToken) =>
        ToResponse(detail, await _media.ListAsync(MediaOwnerType.GroupBuy, new[] { detail.Summary.GroupBuy.Id }, cancellationToken));

    private static GroupBuyResponse ToResponse(GroupBuySummary s, IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media)
    {
        var g = s.GroupBuy;
        return new GroupBuyResponse(
            g.Id, g.TerritoryId, g.Title, g.Description, g.Unit, g.GoalQuantity,
            g.Tiers.Select(t => new GroupBuyTierDto(t.MinQuantity, t.PriceCents)).ToList(),
            g.DeadlineUtc, g.Status.ToString(), new GroupBuyPersonResponse(g.OrganizerUserId, s.OrganizerDisplayName),
            s.TotalQuantity, s.ParticipantCount, Tier(s.ReachedTier), Tier(s.NextTier), s.IsOrganizer, s.MyQuantity,
            s.IsJoinable, s.ParticipantNames, g.CreatedAtUtc, MediaItemResponse.For(media, g.Id),
            g.Recurrence.ToString(), g.NextRoundId, g.Items, NextItems(s.NextItems), s.Pickup,
            s.Product is { } p ? new GroupBuyProductResponse(p.Item.Id, p.Item.Title, p.Store.Id, p.Store.DisplayName) : null);
    }

    private static GroupBuyDetailResponse ToResponse(GroupBuyDetail d, IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>> media) => new(
        ToResponse(d.Summary, media),
        d.Participants.Select(p => new GroupBuyParticipantResponse(p.Participant.UserId, p.DisplayName, p.Participant.Quantity, p.Participant.JoinedAtUtc)).ToList());
}
