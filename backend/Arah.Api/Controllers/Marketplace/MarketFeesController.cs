using Arah.Api.Contracts.Marketplace;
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

    public MarketFeesController(MarketFeeTransparencyService service, ITerritoryRepository territories)
    {
        _service = service;
        _territories = territories;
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

        var overview = await _service.GetAsync(territoryId, DateTimeOffset.UtcNow, cancellationToken);
        return Ok(new MarketFeesResponse(
            overview.Fees
                .Select(f => new MarketFeeEntryResponse(
                    f.ItemType.ToString().ToUpperInvariant(),
                    f.Mode.ToString().ToUpperInvariant(),
                    f.Percent,
                    f.FixedAmountInCents,
                    f.Currency))
                .ToList(),
            overview.Split is null
                ? null
                : new MarketFeeSplitResponse(overview.Split.ImplementerPercent, overview.Split.TerritoryFundPercent, overview.Split.PlatformPercent),
            SubscriptionRequired: false));
    }
}
