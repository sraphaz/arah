using Arah.Api.Contracts.Insights;
using Arah.Api.Security;
using Arah.Application.Services.Insights;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Insights do Território (FASE64): visão consolidada por dimensão e sugestões com evidência, calculadas na hora
/// sobre os módulos existentes. Sem login, mostra só o que é público.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/insights")]
[Produces("application/json")]
[Tags("Insights")]
public sealed class TerritoryInsightsController : ControllerBase
{
    private readonly TerritoryInsightsService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryInsightsController(TerritoryInsightsService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    [HttpGet]
    [ProducesResponseType(typeof(TerritoryInsightsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TerritoryInsightsResponse>> Get([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        Guid? userId = user.Status == TokenStatus.Valid && user.User is not null ? user.User.Id : null;
        var view = await _service.GetAsync(userId, territoryId, cancellationToken);
        return Ok(new TerritoryInsightsResponse(
            view.GeneratedAtUtc,
            view.Dimensions.Select(d => new InsightDimensionResponse(
                d.Key, d.Indicators.Select(i => new InsightIndicatorResponse(i.Key, i.Value, i.Capped)).ToList())).ToList(),
            view.Insights.Select(i => new TerritoryInsightResponse(
                i.Rule, i.Dimension, i.Confidence, i.Limitation, i.Facts,
                i.Evidence.Select(Ref).ToList(), i.Action, i.ActionTarget is null ? null : Ref(i.ActionTarget))).ToList()));
    }

    private static InsightReferenceResponse Ref(InsightReference r) => new(r.Kind, r.Id, r.Title);
}
