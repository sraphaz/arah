using Arah.Api.Security;
using Arah.Application.Services.Intelligence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Intelligence;

/// <summary>
/// Alertas da inteligência territorial (TI-3): lista e detalhe com o bloco de fonte e a linha do
/// tempo; a curadoria acrescenta atualizações (o alerta original não é editado) e encerra.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/intelligence/alerts")]
[Produces("application/json")]
[Tags("Intelligence")]
public sealed class TerritoryIntelligenceAlertsController : ControllerBase
{
    private readonly IntelligencePublisher _alerts;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryIntelligenceAlertsController(IntelligencePublisher alerts, CurrentUserAccessor currentUserAccessor)
    {
        _alerts = alerts;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Corpo da atualização: <c>text</c> (até 1000) e <c>resolved</c> (encerra o alerta).</summary>
    public sealed record AlertUpdateRequest(string? Text, bool Resolved);

    /// <summary>Alertas no ar e os encerrados recentes.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TerritorialAlertView>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return Ok(await _alerts.ListAsync(territoryId, cancellationToken));
    }

    /// <summary>Detalhe com a linha do tempo.</summary>
    [HttpGet("{alertId:guid}")]
    [ProducesResponseType(typeof(TerritorialAlertView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid territoryId, Guid alertId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return await _alerts.GetAsync(territoryId, alertId, cancellationToken, user.User.Id) is { } view ? Ok(view) : NotFound();
    }

    /// <summary>Detalhe a partir do post do feed (o alerta que virou aquele post).</summary>
    [HttpGet("by-post/{postId:guid}")]
    [ProducesResponseType(typeof(TerritorialAlertView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByPost(Guid territoryId, Guid postId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return await _alerts.GetByPostAsync(territoryId, postId, cancellationToken, user.User.Id) is { } view ? Ok(view) : NotFound();
    }

    /// <summary>Curadoria acrescenta uma atualização; <c>resolved=true</c> encerra o alerta.</summary>
    [HttpPost("{alertId:guid}/updates")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddUpdate(Guid territoryId, Guid alertId, [FromBody] AlertUpdateRequest? request, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        var result = await _alerts.AddUpdateAsync(user.User.Id, territoryId, alertId, request?.Text, request?.Resolved ?? false, cancellationToken);
        return result switch
        {
            AlertUpdateStatus.Done => NoContent(),
            AlertUpdateStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = "Only curators of this territory update alerts." }),
            AlertUpdateStatus.Invalid => BadRequest(new { error = "text is required (up to 1000 characters)." }),
            AlertUpdateStatus.Ended => Conflict(new { error = "alert_ended" }),
            _ => NotFound(),
        };
    }
}
