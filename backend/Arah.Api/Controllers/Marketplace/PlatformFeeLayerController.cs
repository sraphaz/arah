using Arah.Api.Contracts.Marketplace;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Camada da plataforma na taxa do Mercado (FASE66, ADR-027): percentual global sobre a venda. Qualquer pessoa vê o
/// valor em vigor e a próxima mudança agendada; só a administração do sistema agenda, com aviso mínimo de 60 dias.
/// </summary>
[ApiController]
[Route("api/v1/market-fees/platform")]
[Produces("application/json")]
[Tags("MarketFees")]
public sealed class PlatformFeeLayerController : ControllerBase
{
    private readonly MarketFeeLayers _layers;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _access;

    public PlatformFeeLayerController(MarketFeeLayers layers, CurrentUserAccessor currentUserAccessor, AccessEvaluator access)
    {
        _layers = layers;
        _currentUserAccessor = currentUserAccessor;
        _access = access;
    }

    /// <summary>Camada da plataforma em vigor e a próxima agendada. Sem login.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PlatformFeeLayerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlatformFeeLayerResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await BuildAsync(cancellationToken));

    /// <summary>
    /// Agenda nova camada da plataforma (administração do sistema). Vale para pedidos criados a partir da data;
    /// a data precisa estar a pelo menos <c>MarketFees:PlatformChangeNoticeDays</c> (60) dias.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PlatformFeeLayerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlatformFeeLayerResponse>> Schedule(
        [FromBody] SchedulePlatformFeeRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        if (!await _access.HasSystemPermissionAsync(user.User.Id, SystemPermissionType.SystemAdmin, cancellationToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var (outcome, _) = await _layers.ScheduleAsync(user.User.Id, request.Percent, request.EffectiveFromUtc, cancellationToken);
        return outcome switch
        {
            PlatformLayerScheduleOutcome.OutOfRange => BadRequest(new
            {
                error = $"Percent must be above 0 and at most {_layers.Options.PlatformMaxPercent}, with up to two decimals.",
                code = "platform_fee_out_of_range"
            }),
            PlatformLayerScheduleOutcome.ChangeAlreadyPending => Conflict(new
            {
                error = "A platform fee change is already announced; schedule the next one after it takes effect.",
                code = "platform_fee_change_pending"
            }),
            PlatformLayerScheduleOutcome.NoticeTooShort => BadRequest(new
            {
                error = $"The change needs at least {_layers.Options.PlatformChangeNoticeDays} days of public notice.",
                code = "platform_fee_notice_too_short"
            }),
            _ => Ok(await BuildAsync(cancellationToken))
        };
    }

    private async Task<PlatformFeeLayerResponse> BuildAsync(CancellationToken cancellationToken)
    {
        var current = await _layers.PlatformRateAtAsync(DateTimeOffset.UtcNow, cancellationToken);
        var scheduled = await _layers.ScheduledAsync(cancellationToken);
        return new PlatformFeeLayerResponse(
            current?.Percent ?? _layers.Options.PlatformDefaultPercent,
            current is null || current.EffectiveFromUtc == DateTimeOffset.MinValue ? null : current.EffectiveFromUtc,
            scheduled?.Percent,
            scheduled?.EffectiveFromUtc,
            _layers.Options.PlatformChangeNoticeDays);
    }
}
