using Arah.Api.Contracts.Payout;
using Arah.Api.Security;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Finanças do território para a gestão financeira (nomeada pela curadoria): resumo do período e quem faz parte
/// da gestão. O administrador do sistema continua vendo tudo.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/finance")]
[Produces("application/json")]
[Tags("Territory Finance")]
public sealed class TerritoryFinanceController : ControllerBase
{
    private readonly TerritoryFinanceService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryFinanceController(TerritoryFinanceService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Resumo dos últimos <paramref name="days"/> dias (padrão em <c>TerritoryFinance:OverviewDays</c>).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TerritoryFinanceOverviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TerritoryFinanceOverviewResponse>> GetOverview(
        [FromRoute] Guid territoryId, [FromQuery] int? days, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetOverviewAsync(userId.Value, territoryId, days, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        var o = result.Value!;
        return Ok(new TerritoryFinanceOverviewResponse(o.TerritoryId, o.FromUtc, o.ToUtc, o.Days, o.Currency, o.SalesCount, o.GrossAmount,
            o.FeeAmount, o.Lines.Select(l => new TerritoryFinanceLineResponse(l.Recipient, l.Amount)).ToList(),
            o.Balance is null ? null : new TerritoryFinanceBalanceResponse(o.Balance.RevenueCents, o.Balance.ExpensesCents, o.Balance.NetCents, o.Balance.Currency),
            o.CanManageTeam));
    }

    /// <summary>Gestão financeira atual. Curadoria e a própria gestão veem.</summary>
    [HttpGet("managers")]
    [ProducesResponseType(typeof(TerritoryFinanceTeamResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TerritoryFinanceTeamResponse>> GetTeam([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetTeamAsync(userId.Value, territoryId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Moradores que a curadoria pode nomear (busca pelo nome).</summary>
    [HttpGet("managers/candidates")]
    [ProducesResponseType(typeof(IReadOnlyList<FinanceCandidateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<FinanceCandidateResponse>>> SearchCandidates(
        [FromRoute] Guid territoryId, [FromQuery] string? q, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.SearchCandidatesAsync(userId.Value, territoryId, q, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value!.Select(c => new FinanceCandidateResponse(c.UserId, c.DisplayName)).ToList())
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>A curadoria nomeia um morador para a gestão financeira. 409 se já está ou se a gestão está cheia.</summary>
    [HttpPost("managers")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(TerritoryFinanceTeamResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TerritoryFinanceTeamResponse>> Appoint(
        [FromRoute] Guid territoryId, [FromBody] AppointFinanceManagerRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.AppointAsync(userId.Value, territoryId, request.UserId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>A curadoria tira alguém da gestão financeira; a própria pessoa também pode sair.</summary>
    [HttpDelete("managers/{userId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(TerritoryFinanceTeamResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TerritoryFinanceTeamResponse>> Remove(
        [FromRoute] Guid territoryId, [FromRoute] Guid userId, CancellationToken cancellationToken)
    {
        var me = await UserIdAsync(cancellationToken);
        if (me is null) return Unauthorized();
        var result = await _service.RemoveAsync(me.Value, territoryId, userId, cancellationToken);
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

    private static TerritoryFinanceTeamResponse ToResponse(TerritoryFinanceTeam t) => new(
        t.Managers.Select(m => new FinanceManagerResponse(m.UserId, m.DisplayName, m.SinceUtc, m.IsMe)).ToList(),
        t.MaxManagers, t.CanManageTeam, t.CanViewFinance);
}
