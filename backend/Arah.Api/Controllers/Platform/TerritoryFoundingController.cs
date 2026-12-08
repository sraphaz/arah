using Arah.Api.Contracts.Territories;
using Arah.Api.Security;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Fundação de territórios novos: em que fase está e "sou a primeira pessoa daqui" (moradora
/// verificada pela localização e curadoria provisória até o mínimo de moradores ou o prazo).
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/founding")]
[Produces("application/json")]
[Tags("TerritoryFounding")]
public sealed class TerritoryFoundingController : ControllerBase
{
    private readonly TerritoryFoundingService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryFoundingController(TerritoryFoundingService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Fase da fundação, moradores, prazo, quem fundou e se eu posso fundar.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TerritoryFoundingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TerritoryFoundingResponse>> Get([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetStatusAsync(userId.Value, territoryId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Funda o território com a minha localização. 409 se já há fundadora ou curadoria.</summary>
    [RequireConfirmedEmail]
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(TerritoryFoundingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TerritoryFoundingResponse>> Found(
        [FromRoute] Guid territoryId,
        [FromBody] FoundTerritoryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.FoundAsync(userId.Value, territoryId, request.Latitude!.Value, request.Longitude!.Value, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, ToResponse(result.Value!))
            : Failure(result.Error!.Value, result.Message);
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

    private static TerritoryFoundingResponse ToResponse(TerritoryFoundingStatus s) => new(
        s.TerritoryId, s.Phase.ToString(), s.Enabled, s.ResidentCount, s.ResidentGoal, s.StartedAtUtc, s.EndsAtUtc,
        s.FounderUserId, s.FounderName, s.IsFounder, s.CanFound, s.FoundingDays);
}
