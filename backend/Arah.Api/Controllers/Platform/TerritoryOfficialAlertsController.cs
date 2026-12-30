using Arah.Api.Contracts.Territories;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services.DataSources;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Alertas oficiais (INMET, INPE...) em vigor no território: os mesmos que o feed mostra. São públicos,
/// então valem para visitantes e moradores.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/official-alerts")]
[Produces("application/json")]
[Tags("TerritoryDataSources")]
public sealed class TerritoryOfficialAlertsController : ControllerBase
{
    private readonly TerritoryDataSourceService _service;
    private readonly ITerritoryRepository _territories;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryOfficialAlertsController(
        TerritoryDataSourceService service, ITerritoryRepository territories, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _territories = territories;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Alertas oficiais em vigor, os mais graves primeiro, e as fontes que não deu para conferir.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(OfficialAlertsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OfficialAlertsResponse>> List([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        if (await _territories.GetByIdAsync(territoryId, cancellationToken) is null) return NotFound();

        var view = await _service.ListOfficialAlertsAsync(territoryId, DateTime.UtcNow, cancellationToken);
        return Ok(new OfficialAlertsResponse(
            view.Alerts.Select(a => new OfficialAlertResponse(
                a.PostId, a.Title, a.Description, a.Severity, a.SourceCode, a.Attribution, a.SourceUrl, a.PublishedAtUtc, a.ExpiresAtUtc)).ToList(),
            view.UncheckedSources));
    }
}
