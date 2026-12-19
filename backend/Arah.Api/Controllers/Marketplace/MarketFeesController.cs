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

    public MarketFeesController(
        MarketFeeTransparencyService service,
        ITerritoryRepository territories,
        FeeSplitConfigService split,
        CurrentUserAccessor currentUserAccessor,
        PlatformFeeService fees)
    {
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

        if (request.ProductPercent is < 0 or > 50 || request.ServicePercent is < 0 or > 50)
        {
            return BadRequest(new { error = "Percent must be between 0 and 50.", code = "fee_out_of_range" });
        }

        if (request.ProductPercent is { } product)
        {
            await _fees.UpsertFeeConfigAsync(territoryId, Arah.Modules.Marketplace.Domain.ItemType.Product,
                Arah.Modules.Marketplace.Domain.PlatformFeeMode.Percentage, product / 100m, "BRL", true, cancellationToken);
        }

        if (request.ServicePercent is { } service)
        {
            await _fees.UpsertFeeConfigAsync(territoryId, Arah.Modules.Marketplace.Domain.ItemType.Service,
                Arah.Modules.Marketplace.Domain.PlatformFeeMode.Percentage, service / 100m, "BRL", true, cancellationToken);
        }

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
                    f.Currency))
                .ToList(),
            overview.Split is null
                ? null
                : new MarketFeeSplitResponse(overview.Split.ImplementerPercent, overview.Split.TerritoryFundPercent, overview.Split.PlatformPercent),
            SubscriptionRequired: false,
            MinPlatformPercent: _split.MinPlatformSharePercent,
            CanEdit: canEdit);
    }
}
