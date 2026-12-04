using Arah.Api.Contracts.GroupBuys;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.GroupBuys;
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

    public GroupBuysController(GroupBuyService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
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
        return Ok(new ListGroupBuysResponse(page.Items.Select(ToResponse).ToList(), page.HasMore));
    }

    /// <summary>Abre uma compra coletiva (só moradores). Prazo entre 1 hora e 180 dias; de 1 a 5 faixas de preço que não sobem.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GroupBuyDetailResponse>> Create([FromBody] CreateGroupBuyRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.CreateAsync(
            userId.Value,
            new CreateGroupBuyInput(
                request.TerritoryId,
                request.Title ?? string.Empty,
                request.Description,
                request.Unit ?? string.Empty,
                request.GoalQuantity,
                (request.Tiers ?? Array.Empty<GroupBuyTierDto>()).Select(t => new GroupBuyTier(t.MinQuantity, t.PriceCents)).ToList(),
                request.DeadlineUtc),
            cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        return CreatedAtAction(nameof(Get), new { groupBuyId = result.Value!.Summary.GroupBuy.Id }, ToResponse(result.Value));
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
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Join(Guid groupBuyId, [FromBody] JoinGroupBuyRequest request, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.JoinAsync(userId, groupBuyId, request.Quantity, ct), cancellationToken);

    /// <summary>Sai da compra (aberta e no prazo).</summary>
    [HttpDelete("{groupBuyId:guid}/participation")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Leave(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.LeaveAsync(userId, groupBuyId, ct), cancellationToken);

    /// <summary>Fecha a compra (quem organizou); quem entrou é avisado com o preço da faixa alcançada.</summary>
    [HttpPost("{groupBuyId:guid}/confirm")]
    [ProducesResponseType(typeof(GroupBuyDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<GroupBuyDetailResponse>> Confirm(Guid groupBuyId, CancellationToken cancellationToken) =>
        RunAsync((userId, ct) => _service.ConfirmAsync(userId, groupBuyId, ct), cancellationToken);

    /// <summary>Cancela a compra (quem organizou); quem entrou é avisado.</summary>
    [HttpPost("{groupBuyId:guid}/cancel")]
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
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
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

    private static GroupBuyTierDto? Tier(GroupBuyTier? tier) => tier is null ? null : new GroupBuyTierDto(tier.MinQuantity, tier.PriceCents);

    private static GroupBuyResponse ToResponse(GroupBuySummary s)
    {
        var g = s.GroupBuy;
        return new GroupBuyResponse(
            g.Id, g.TerritoryId, g.Title, g.Description, g.Unit, g.GoalQuantity,
            g.Tiers.Select(t => new GroupBuyTierDto(t.MinQuantity, t.PriceCents)).ToList(),
            g.DeadlineUtc, g.Status.ToString(), new GroupBuyPersonResponse(g.OrganizerUserId, s.OrganizerDisplayName),
            s.TotalQuantity, s.ParticipantCount, Tier(s.ReachedTier), Tier(s.NextTier), s.IsOrganizer, s.MyQuantity,
            s.IsJoinable, s.ParticipantNames, g.CreatedAtUtc);
    }

    private static GroupBuyDetailResponse ToResponse(GroupBuyDetail d) => new(
        ToResponse(d.Summary),
        d.Participants.Select(p => new GroupBuyParticipantResponse(p.Participant.UserId, p.DisplayName, p.Participant.Quantity, p.Participant.JoinedAtUtc)).ToList());
}
