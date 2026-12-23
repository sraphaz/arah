using Arah.Api.Contracts.Marketplace;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Transparência da cobrança do Mercado: quanto a Arah fica de cada venda confirmada no território e como
/// a taxa se divide. Público — quem pensa em abrir uma loja vê o custo antes de entrar.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/market-fees")]
[Produces("application/json")]
[Tags("MarketFees")]
public sealed class MarketFeesController : ControllerBase
{
    private readonly MarketFeeTransparencyService _service;
    private readonly ITerritoryRepository _territories;
    private readonly FeeSplitConfigService _split;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly PlatformFeeService _fees;
    private readonly MarketFeeLayers? _layers;

    public MarketFeesController(
        MarketFeeTransparencyService service,
        ITerritoryRepository territories,
        FeeSplitConfigService split,
        CurrentUserAccessor currentUserAccessor,
        PlatformFeeService fees,
        MarketFeeLayers? layers = null)
    {
        _layers = layers;
        _service = service;
        _territories = territories;
        _split = split;
        _currentUserAccessor = currentUserAccessor;
        _fees = fees;
    }

    /// <summary>Taxas ativas por tipo de item e divisão da taxa. 404 se o território não existe.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(MarketFeesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarketFeesResponse>> Get([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        if (await _territories.GetByIdAsync(territoryId, cancellationToken) is null)
        {
            return NotFound();
        }

        return Ok(await BuildAsync(territoryId, cancellationToken));
    }

    /// <summary>
    /// Muda a divisão da taxa no território (curadoria eleita ou administração). Soma 100; a parte da
    /// plataforma não fica abaixo do piso (<c>FeeSplit:MinPlatformSharePercent</c>) para a curadoria.
    /// Vale a partir de agora: pedidos já pagos continuam com a divisão da época.
    /// </summary>
    [HttpPut("split")]
    [ProducesResponseType(typeof(MarketFeesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarketFeesResponse>> UpdateSplit(
        [FromRoute] Guid territoryId,
        [FromBody] UpdateMarketFeeSplitRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        if (await _territories.GetByIdAsync(territoryId, cancellationToken) is null)
        {
            return NotFound();
        }

        // Modelo de duas camadas (FASE66): a divisão não é mais editável. A camada da plataforma é global (só a
        // administração, com aviso) e a do território vai ao fundo; a curadoria muda só a do território (/rates).
        if (_layers is not null && await _layers.PlatformPercentAtAsync(DateTimeOffset.UtcNow, cancellationToken) is not null)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = "The fee split is no longer editable: the platform layer is global and the territory layer goes to the territory fund. Use /rates for the territory layer.",
                code = "split_replaced_by_layers"
            });
        }

        var outcome = await _split.SetAsync(user.User.Id, territoryId,
            request.ImplementerPercent, request.TerritoryFundPercent, request.PlatformPercent, cancellationToken);
        return outcome switch
        {
            FeeSplitChangeOutcome.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            FeeSplitChangeOutcome.Invalid => BadRequest(new { error = "Percentages must be non-negative and sum to 100.", code = "invalid_split" }),
            FeeSplitChangeOutcome.BelowPlatformFloor => BadRequest(new
            {
                error = $"Platform share must be at least {_split.MinPlatformSharePercent}%.",
                code = "platform_floor"
            }),
            _ => Ok(await BuildAsync(territoryId, cancellationToken))
        };
    }

    /// <summary>
    /// Muda a taxa percentual de produtos e/ou serviços no território (curadoria eleita ou administração),
    /// de 0 a 50%. Vale para pedidos novos; quem já pagou continua com a taxa cobrada.
    /// </summary>
    [HttpPut("rates")]
    [ProducesResponseType(typeof(MarketFeesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarketFeesResponse>> UpdateRates(
        [FromRoute] Guid territoryId,
        [FromBody] UpdateMarketFeeRatesRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        if (await _territories.GetByIdAsync(territoryId, cancellationToken) is null)
        {
            return NotFound();
        }

        if (!(await _split.CanEditAsync(user.User.Id, territoryId, cancellationToken)).CanEdit)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        // Duas camadas: a curadoria muda só a do território, de 0 ao teto (10%). Modelo antigo: 0 a 50.
        var max = _layers is not null && await _layers.PlatformPercentAtAsync(DateTimeOffset.UtcNow, cancellationToken) is not null
            ? _layers.Options.TerritoryMaxPercent
            : 50m;
        if (request.ProductPercent < 0 || request.ProductPercent > max || request.ServicePercent < 0 || request.ServicePercent > max)
        {
            return BadRequest(new { error = $"Percent must be between 0 and {max}.", code = "fee_out_of_range", max });
        }

        await _fees.UpsertPercentRatesAsync(territoryId, request.ProductPercent / 100m, request.ServicePercent / 100m, cancellationToken);

        return Ok(await BuildAsync(territoryId, cancellationToken));
    }

    private async Task<MarketFeesResponse> BuildAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var overview = await _service.GetAsync(territoryId, DateTimeOffset.UtcNow, cancellationToken);
        var canEdit = false;
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status == TokenStatus.Valid && user.User is not null)
        {
            canEdit = (await _split.CanEditAsync(user.User.Id, territoryId, cancellationToken)).CanEdit;
        }

        return new MarketFeesResponse(
            overview.Fees
                .Select(f => new MarketFeeEntryResponse(
                    f.ItemType.ToString().ToUpperInvariant(),
                    f.Mode.ToString().ToUpperInvariant(),
                    f.Percent,
                    f.FixedAmount,
                    f.Currency,
                    f.TerritoryPercent,
                    f.PlatformPercent))
                .ToList(),
            overview.Split is null
                ? null
                : new MarketFeeSplitResponse(overview.Split.ImplementerPercent, overview.Split.TerritoryFundPercent, overview.Split.PlatformPercent),
            SubscriptionRequired: false,
            MinPlatformPercent: _split.MinPlatformSharePercent,
            CanEdit: canEdit,
            PlatformPercent: overview.Layers?.PlatformPercent,
            TerritoryPercent: overview.Layers?.TerritoryPercent,
            TerritoryMaxPercent: overview.Layers?.TerritoryMaxPercent,
            PartnerShareOfTerritoryPercent: overview.Layers?.PartnerShareOfTerritoryPercent,
            LastChangedAtUtc: overview.Layers?.LastChangedAtUtc,
            ScheduledPlatformPercent: overview.Layers?.ScheduledPlatformPercent,
            ScheduledPlatformFromUtc: overview.Layers?.ScheduledPlatformFromUtc);
    }
}
