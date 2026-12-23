using Arah.Api.Contracts.Common;
using Arah.Api.Contracts.Marketplace;
using Arah.Api.Security;
using Arah.Application.Common;
using Arah.Application.Services;
using Arah.Modules.Marketplace.Domain;
using Arah.Domain.Membership;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/platform-fees")]
[Produces("application/json")]
[Tags("PlatformFees")]
public sealed class PlatformFeesController : ControllerBase
{
    private readonly PlatformFeeService _platformFeeService;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _accessEvaluator;

    private readonly MarketFeeLayers? _layers;

    public PlatformFeesController(
        PlatformFeeService platformFeeService,
        CurrentUserAccessor currentUserAccessor,
        AccessEvaluator accessEvaluator,
        MarketFeeLayers? layers = null)
    {
        _layers = layers;
        _platformFeeService = platformFeeService;
        _currentUserAccessor = currentUserAccessor;
        _accessEvaluator = accessEvaluator;
    }

    /// <summary>
    /// Lista configurações ativas de fee por território.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PlatformFeeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<PlatformFeeResponse>>> ListFees(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken)
    {
        if (territoryId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId is required." });
        }

        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var isCurator = await _accessEvaluator.HasCapabilityAsync(userContext.User.Id, territoryId, MembershipCapabilityType.Curator, cancellationToken);
        if (!isCurator)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var configs = await _platformFeeService.ListActiveAsync(territoryId, cancellationToken);
        var response = configs.Select(ToResponse).ToList();
        return Ok(response);
    }

    /// <summary>
    /// Lista configurações ativas de fee por território (paginado).
    /// </summary>
    /// <param name="territoryId">ID do território</param>
    /// <param name="pageNumber">Número da página (padrão: 1)</param>
    /// <param name="pageSize">Tamanho da página (padrão: 20, máximo recomendado: 100)</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Lista paginada de configurações de fee</returns>
    /// <remarks>
    /// Requer autenticação e permissões de curador.
    /// A paginação é feita no nível do repositório para melhor performance.
    /// </remarks>
    [HttpGet("paged")]
    [ProducesResponseType(typeof(PagedResponse<PlatformFeeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<PlatformFeeResponse>>> ListFeesPaged(
        [FromQuery] Guid territoryId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (territoryId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId is required." });
        }

        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var isCurator = await _accessEvaluator.HasCapabilityAsync(userContext.User.Id, territoryId, MembershipCapabilityType.Curator, cancellationToken);
        if (!isCurator)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var pagination = new PaginationParameters(pageNumber, pageSize);
        var pagedResult = await _platformFeeService.ListActivePagedAsync(territoryId, pagination, cancellationToken);
        const int maxInt32 = int.MaxValue;
        var safeTotalCount = pagedResult.TotalCount > maxInt32 ? maxInt32 : pagedResult.TotalCount;
        var safeTotalPages = pagedResult.TotalPages > maxInt32 ? maxInt32 : pagedResult.TotalPages;
        var response = new PagedResponse<PlatformFeeResponse>(
            pagedResult.Items.Select(ToResponse).ToList(),
            pagedResult.PageNumber,
            pagedResult.PageSize,
            safeTotalCount,
            safeTotalPages,
            pagedResult.HasPreviousPage,
            pagedResult.HasNextPage);
        return Ok(response);
    }

    /// <summary>
    /// Atualiza ou cria uma configuração de fee.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(typeof(PlatformFeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PlatformFeeResponse>> UpsertFee(
        [FromBody] PlatformFeeRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TerritoryId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId is required." });
        }

        if (!TryParseItemType(request.ItemType, out var itemType))
        {
            return BadRequest(new { error = "Invalid itemType." });
        }

        if (!TryParseFeeMode(request.FeeMode, out var feeMode))
        {
            return BadRequest(new { error = "Invalid feeMode." });
        }

        // Camada do território (FASE66): percentual em fração (0,03 = 3%), no máximo o teto (10%); fixo não negativo.
        var layered = _layers is not null && await _layers.PlatformPercentAtAsync(DateTimeOffset.UtcNow, cancellationToken) is not null;
        if (layered && feeMode != PlatformFeeMode.Percentage)
        {
            return BadRequest(new { error = "The territory layer is a percentage of the sale.", code = "territory_layer_is_percentage" });
        }

        var maxFraction = (layered ? _layers!.Options.TerritoryMaxPercent : 50m) / 100m;
        if (request.FeeValue < 0 || (feeMode == PlatformFeeMode.Percentage && request.FeeValue > maxFraction))
        {
            return BadRequest(new { error = $"feeValue out of range (percentage 0–{maxFraction}, fixed ≥ 0).", code = "fee_out_of_range" });
        }

        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        // Taxas mexem com dinheiro de quem vende: só curadoria eleita (não a provisória da fundação).
        var isCurator = await _accessEvaluator.HasFullCapabilityAsync(userContext.User.Id, request.TerritoryId, MembershipCapabilityType.Curator, cancellationToken);
        if (!isCurator)
        {
            return Forbid();
        }

        var config = await _platformFeeService.UpsertFeeConfigAsync(
            request.TerritoryId,
            itemType,
            feeMode,
            request.FeeValue,
            request.Currency,
            request.IsActive,
            cancellationToken);

        return Ok(ToResponse(config));
    }

    private static PlatformFeeResponse ToResponse(PlatformFeeConfig config)
    {
        return new PlatformFeeResponse(
            config.Id,
            config.TerritoryId,
            config.ItemType.ToString().ToUpperInvariant(),
            config.FeeMode.ToString().ToUpperInvariant(),
            config.FeeValue,
            config.Currency,
            config.IsActive,
            config.CreatedAtUtc,
            config.UpdatedAtUtc);
    }

    private static bool TryParseItemType(string? raw, out ItemType itemType)
    {
        return Enum.TryParse(raw, true, out itemType);
    }

    private static bool TryParseFeeMode(string? raw, out PlatformFeeMode feeMode)
    {
        return Enum.TryParse(raw, true, out feeMode);
    }
}
