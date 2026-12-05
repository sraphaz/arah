using Arah.Api;
using Arah.Api.Contracts.Payout;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Modules.Marketplace.Domain;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/territories/{territoryId:guid}/payout-config")]
[Produces("application/json")]
[Tags("Payout Configuration")]
public sealed class TerritoryPayoutConfigController : ControllerBase
{
    private readonly TerritoryPayoutConfigService _configService;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _accessEvaluator;

    public TerritoryPayoutConfigController(
        TerritoryPayoutConfigService configService,
        CurrentUserAccessor currentUserAccessor,
        AccessEvaluator accessEvaluator)
    {
        _configService = configService;
        _currentUserAccessor = currentUserAccessor;
        _accessEvaluator = accessEvaluator;
    }

    /// <summary>
    /// Obtém a configuração ativa de payout para um território.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(TerritoryPayoutConfigResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TerritoryPayoutConfigResponse>> GetActiveConfig(
        [FromRoute] Guid territoryId,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }
        // Gestão financeira do território (nomeada pela curadoria) ou administrador do sistema.
        if (!await _accessEvaluator.HasCapabilityAsync(userContext.User.Id, territoryId, MembershipCapabilityType.FinancialManager, cancellationToken))
        {
            return Forbid();
        }

        var config = await _configService.GetActiveConfigAsync(territoryId, cancellationToken);
        if (config is null)
        {
            return NotFound(new { error = "Payout configuration not found." });
        }

        var response = new TerritoryPayoutConfigResponse(
            config.Id,
            config.TerritoryId,
            config.RetentionPeriodDays,
            config.MinimumPayoutAmountInCents,
            config.MaximumPayoutAmountInCents,
            config.Frequency.ToString(),
            config.AutoPayoutEnabled,
            config.RequiresApproval,
            config.Currency,
            config.IsActive,
            config.CreatedAtUtc,
            config.UpdatedAtUtc);

        return Ok(response);
    }

    /// <summary>
    /// Cria ou atualiza a configuração de payout para um território.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TerritoryPayoutConfigResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TerritoryPayoutConfigResponse>> UpsertConfig(
        [FromRoute] Guid territoryId,
        [FromBody] TerritoryPayoutConfigRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }
        // Gestão financeira do território (nomeada pela curadoria) ou administrador do sistema.
        if (!await _accessEvaluator.HasCapabilityAsync(userContext.User.Id, territoryId, MembershipCapabilityType.FinancialManager, cancellationToken))
        {
            return Forbid();
        }

        // Validar e converter Frequency
        if (!Enum.TryParse<PayoutFrequency>(request.Frequency, ignoreCase: true, out var frequency))
        {
            return BadRequest(new { error = $"Invalid frequency. Must be one of: Daily, Weekly, Monthly, Manual" });
        }

        var result = await _configService.UpsertConfigAsync(
            territoryId,
            request.RetentionPeriodDays,
            request.MinimumPayoutAmountInCents,
            request.MaximumPayoutAmountInCents,
            frequency,
            request.AutoPayoutEnabled,
            request.RequiresApproval,
            request.Currency,
            userContext.User.Id,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            return BadRequest(new { error = result.Error });
        }

        var config = result.Value;
        var response = new TerritoryPayoutConfigResponse(
            config.Id,
            config.TerritoryId,
            config.RetentionPeriodDays,
            config.MinimumPayoutAmountInCents,
            config.MaximumPayoutAmountInCents,
            config.Frequency.ToString(),
            config.AutoPayoutEnabled,
            config.RequiresApproval,
            config.Currency,
            config.IsActive,
            config.CreatedAtUtc,
            config.UpdatedAtUtc);

        return Ok(response);
    }
}
