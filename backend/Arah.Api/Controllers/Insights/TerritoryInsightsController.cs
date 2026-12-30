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
        var userId = await UserIdAsync(cancellationToken);
        var view = await _service.GetAsync(userId, territoryId, cancellationToken);
        return Ok(new TerritoryInsightsResponse(
            view.GeneratedAtUtc,
            view.Dimensions.Select(d => new InsightDimensionResponse(
                d.Key, d.Indicators.Select(i => new InsightIndicatorResponse(i.Key, i.Value, i.Capped, i.Previous)).ToList())).ToList(),
            view.Insights.Select(i => new TerritoryInsightResponse(
                i.Rule, i.Dimension, i.Confidence, i.Limitation, i.Facts,
                i.Evidence.Select(Ref).ToList(), i.Action, i.ActionTarget is null ? null : Ref(i.ActionTarget), i.Key)).ToList(),
            view.MeasuringSince));
    }

    /// <summary>Dispensa uma sugestão para mim (ela não volta). 400 se a chave não é de uma sugestão.</summary>
    [HttpPost("dismiss")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Dismiss([FromRoute] Guid territoryId, [FromBody] DismissInsightRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        return await _service.DismissAsync(userId.Value, territoryId, request.Key ?? string.Empty, cancellationToken)
            ? NoContent()
            : BadRequest(new { error = "invalid_key", code = "invalid_key" });
    }

    /// <summary>Regras de sugestão do território e se eu posso mudar (curadoria eleita ou administração).</summary>
    [HttpGet("rules")]
    [ProducesResponseType(typeof(InsightRulesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InsightRulesResponse>> Rules([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        var (rules, canEdit) = await _service.GetRulesAsync(userId, territoryId, cancellationToken);
        return Ok(new InsightRulesResponse(rules.Select(r => new InsightRuleResponse(r.Rule, r.Enabled)).ToList(), canEdit));
    }

    /// <summary>Curadoria liga ou desliga uma regra no território. 404 regra desconhecida; 403 fora da curadoria.</summary>
    [HttpPut("rules/{rule}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetRule(
        [FromRoute] Guid territoryId, [FromRoute] string rule, [FromBody] SetInsightRuleRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        return await _service.SetRuleAsync(userId.Value, territoryId, rule, request.Enabled, cancellationToken) switch
        {
            null => NotFound(new { error = "unknown_rule", code = "unknown_rule" }),
            false => StatusCode(StatusCodes.Status403Forbidden),
            _ => NoContent()
        };
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return user.Status == TokenStatus.Valid && user.User is not null ? user.User.Id : null;
    }

    private static InsightReferenceResponse Ref(InsightReference r) => new(r.Kind, r.Id, r.Title);
}
