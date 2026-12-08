using Arah.Api.Contracts.Common;
using Arah.Api.Contracts.Marketplace;
using Arah.Api.Security;
using Arah.Application.Common;
using Arah.Application.Services;
using Arah.Modules.Marketplace.Domain;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/items")]
[Produces("application/json")]
[Tags("Items")]
public sealed class ItemsController : ControllerBase
{
    private readonly StoreItemService _itemService;
    private readonly MediaService _mediaService;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public ItemsController(
        StoreItemService itemService,
        MediaService mediaService,
        CurrentUserAccessor currentUserAccessor)
    {
        _itemService = itemService;
        _mediaService = mediaService;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>
    /// Cria um item (produto ou serviço).
    /// </summary>
    [RequireConfirmedEmail]
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ItemResponse>> CreateItem(
        [FromBody] CreateItemRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TerritoryId == Guid.Empty || request.StoreId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId and storeId are required." });
        }

        if (!TryParseItemType(request.Type, out var type))
        {
            return BadRequest(new { error = "Invalid type." });
        }

        if (!TryParseItemPricingType(request.PricingType, out var pricingType))
        {
            return BadRequest(new { error = "Invalid pricingType." });
        }

        var status = ItemStatus.Active;
        if (!string.IsNullOrWhiteSpace(request.Status) && !TryParseItemStatus(request.Status, out status))
        {
            return BadRequest(new { error = "Invalid status." });
        }

        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _itemService.CreateItemAsync(
            request.TerritoryId,
            userContext.User.Id,
            request.StoreId,
            type,
            request.Title,
            request.Description,
            request.Category,
            request.Tags,
            pricingType,
            request.PriceAmount,
            request.Currency,
            request.Unit,
            request.Latitude,
            request.Longitude,
            status,
            request.MediaIds,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Error?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            return BadRequest(new { error = result.Error ?? "Unable to create item." });
        }

        var mediaUrls = await LoadMediaUrlsForItemAsync(result.Value.Id, cancellationToken);
        return CreatedAtAction(nameof(GetItemById), new { id = result.Value.Id }, ToResponse(result.Value, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
    }

    /// <summary>
    /// Atualiza um item.
    /// </summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ItemResponse>> UpdateItem(
        [FromRoute] Guid id,
        [FromBody] UpdateItemRequest request,
        CancellationToken cancellationToken)
    {
        ItemType? type = null;
        if (!string.IsNullOrWhiteSpace(request.Type))
        {
            if (!TryParseItemType(request.Type, out var parsedType))
            {
                return BadRequest(new { error = "Invalid type." });
            }

            type = parsedType;
        }

        ItemPricingType? pricingType = null;
        if (!string.IsNullOrWhiteSpace(request.PricingType))
        {
            if (!TryParseItemPricingType(request.PricingType, out var parsedPricing))
            {
                return BadRequest(new { error = "Invalid pricingType." });
            }

            pricingType = parsedPricing;
        }

        ItemStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!TryParseItemStatus(request.Status, out var parsedStatus))
            {
                return BadRequest(new { error = "Invalid status." });
            }

            status = parsedStatus;
        }

        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _itemService.UpdateItemAsync(
            id,
            userContext.User.Id,
            type,
            request.Title,
            request.Description,
            request.Category,
            request.Tags,
            pricingType,
            request.PriceAmount,
            request.Currency,
            request.Unit,
            request.Latitude,
            request.Longitude,
            status,
            request.MediaIds,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
            {
                return NotFound();
            }

            return result.Error?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true
                ? StatusCode(StatusCodes.Status403Forbidden)
                : BadRequest(new { error = result.Error ?? "Unable to update listing." });
        }

        var mediaUrls = await LoadMediaUrlsForItemAsync(result.Value.Id, cancellationToken);
        return Ok(ToResponse(result.Value, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
    }

    /// <summary>
    /// Define o estoque do item (quem cuida da loja). quantity null desliga o controle; 0 deixa esgotado.
    /// </summary>
    [HttpPut("{id:guid}/stock")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> SetStock(
        [FromRoute] Guid id,
        [FromBody] SetItemStockRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _itemService.SetStockAsync(id, userContext.User.Id, request.Quantity, cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
            {
                return NotFound();
            }

            return result.Error?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true
                ? StatusCode(StatusCodes.Status403Forbidden)
                : BadRequest(new { error = result.Error ?? "Unable to set stock." });
        }

        var mediaUrls = await LoadMediaUrlsForItemAsync(result.Value.Id, cancellationToken);
        return Ok(ToResponse(result.Value, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
    }

    /// <summary>
    /// Arquiva um item.
    /// </summary>
    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ItemResponse>> ArchiveItem(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _itemService.ArchiveItemAsync(id, userContext.User.Id, cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
            {
                return NotFound();
            }

            return result.Error?.Contains("not authorized", StringComparison.OrdinalIgnoreCase) == true
                ? StatusCode(StatusCodes.Status403Forbidden)
                : BadRequest(new { error = result.Error ?? "Unable to archive item." });
        }

        var mediaUrls = await LoadMediaUrlsForItemAsync(result.Value.Id, cancellationToken);
        return Ok(ToResponse(result.Value, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
    }

    /// <summary>
    /// Busca items (produtos e serviços) no território.
    /// </summary>
    /// <remarks>
    /// Endpoint público. Visitantes e moradores podem consultar produtos e serviços disponíveis no território.
    /// Por padrão, retorna apenas items ativos (Status=Active).
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<ItemResponse>>> SearchItems(
        [FromQuery] Guid territoryId,
        [FromQuery] string? type,
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? tags,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        if (territoryId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId is required." });
        }

        ItemType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!TryParseItemType(type, out var resolvedType))
            {
                return BadRequest(new { error = "Invalid type." });
            }

            parsedType = resolvedType;
        }

        ItemStatus? parsedStatus = ItemStatus.Active;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseItemStatus(status, out var resolvedStatus))
            {
                return BadRequest(new { error = "Invalid status." });
            }

            parsedStatus = resolvedStatus;
        }

        var result = await _itemService.SearchItemsAsync(
            territoryId,
            parsedType,
            q,
            category,
            tags,
            parsedStatus,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            // Feature flag OFF: evita expor marketplace quando desabilitado no território.
            if (string.Equals(result.Error, "Marketplace is disabled for this territory.", StringComparison.Ordinal))
            {
                return NotFound();
            }

            return BadRequest(new { error = result.Error ?? "Unable to search items." });
        }

        var response = new List<ItemResponse>();
        foreach (var item in result.Value)
        {
            var mediaUrls = await LoadMediaUrlsForItemAsync(item.Id, cancellationToken);
            response.Add(ToResponse(item, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
        }
        return Ok(response);
    }

    /// <summary>
    /// Busca items (produtos e serviços) no território (paginado).
    /// </summary>
    /// <remarks>
    /// Endpoint público. Visitantes e moradores podem consultar produtos e serviços disponíveis no território.
    /// Por padrão, retorna apenas items ativos (Status=Active).
    /// </remarks>
    [HttpGet("paged")]
    [ProducesResponseType(typeof(PagedResponse<ItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ItemResponse>>> SearchItemsPaged(
        [FromQuery] Guid territoryId,
        [FromQuery] string? type,
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? tags,
        [FromQuery] string? status,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        if (territoryId == Guid.Empty)
        {
            return BadRequest(new { error = "territoryId is required." });
        }

        ItemType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!TryParseItemType(type, out var resolvedType))
            {
                return BadRequest(new { error = "Invalid type." });
            }

            parsedType = resolvedType;
        }

        ItemStatus? parsedStatus = ItemStatus.Active;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseItemStatus(status, out var resolvedStatus))
            {
                return BadRequest(new { error = "Invalid status." });
            }

            parsedStatus = resolvedStatus;
        }

        var pagination = new PaginationParameters(pageNumber, pageSize);
        var result = await _itemService.SearchItemsPagedAsync(
            territoryId,
            parsedType,
            q,
            category,
            tags,
            parsedStatus,
            pagination,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            if (string.Equals(result.Error, "Marketplace is disabled for this territory.", StringComparison.Ordinal))
            {
                return NotFound();
            }

            return BadRequest(new { error = result.Error ?? "Unable to search items." });
        }

        var pagedResult = result.Value;
        var items = new List<ItemResponse>();
        foreach (var item in pagedResult.Items)
        {
            var mediaUrls = await LoadMediaUrlsForItemAsync(item.Id, cancellationToken);
            items.Add(ToResponse(item, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
        }
        const int maxInt32 = int.MaxValue;
        var safeTotalCount = pagedResult.TotalCount > maxInt32 ? maxInt32 : pagedResult.TotalCount;
        var safeTotalPages = pagedResult.TotalPages > maxInt32 ? maxInt32 : pagedResult.TotalPages;
        var response = new PagedResponse<ItemResponse>(
            items,
            pagedResult.PageNumber,
            pagedResult.PageSize,
            safeTotalCount,
            safeTotalPages,
            pagedResult.HasPreviousPage,
            pagedResult.HasNextPage);

        return Ok(response);
    }

    /// <summary>
    /// Obtém detalhes de um item (produto ou serviço).
    /// </summary>
    /// <remarks>
    /// Endpoint público. Visitantes e moradores podem consultar detalhes de produtos e serviços.
    /// </remarks>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> GetItemById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var item = await _itemService.GetByIdAsync(id, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        var mediaUrls = await LoadMediaUrlsForItemAsync(item.Id, cancellationToken);
        return Ok(ToResponse(item, mediaUrls.PrimaryImageUrl, mediaUrls.ImageUrls));
    }

    private static ItemResponse ToResponse(StoreItem item, string? primaryImageUrl = null, IReadOnlyCollection<string>? imageUrls = null)
    {
        return new ItemResponse(
            item.Id,
            item.TerritoryId,
            item.StoreId,
            item.Type.ToString().ToUpperInvariant(),
            item.Title,
            item.Description,
            item.Category,
            item.Tags,
            item.PricingType.ToString().ToUpperInvariant(),
            item.PriceAmount,
            item.Currency,
            item.Unit,
            item.Latitude,
            item.Longitude,
            item.Status.ToString().ToUpperInvariant(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc,
            primaryImageUrl,
            imageUrls,
            item.StockQuantity);
    }

    private async Task<(string? PrimaryImageUrl, IReadOnlyCollection<string> ImageUrls)> LoadMediaUrlsForItemAsync(
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var mediaAssets = await _mediaService.ListMediaByOwnerAsync(MediaOwnerType.StoreItem, itemId, cancellationToken);
        if (mediaAssets.Count == 0)
        {
            return (null, Array.Empty<string>());
        }

        // Primeira mídia (DisplayOrder = 0) é a imagem principal
        string? primaryImageUrl = null;
        var imageUrls = new List<string>();

        foreach (var mediaAsset in mediaAssets)
        {
            var urlResult = await _mediaService.GetMediaUrlAsync(mediaAsset.Id, null, cancellationToken);
            if (urlResult.IsSuccess && urlResult.Value is not null)
            {
                if (primaryImageUrl is null)
                {
                    primaryImageUrl = urlResult.Value;
                }
                else
                {
                    imageUrls.Add(urlResult.Value);
                }
            }
        }

        return (primaryImageUrl, imageUrls);
    }

    private static bool TryParseItemType(string? raw, out ItemType type)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            type = default;
            return false;
        }

        var normalized = raw.Replace("_", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase);

        return Enum.TryParse(normalized, true, out type);
    }

    private static bool TryParseItemPricingType(string? raw, out ItemPricingType pricingType)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            pricingType = default;
            return false;
        }

        var normalized = raw.Replace("_", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase);

        return Enum.TryParse(normalized, true, out pricingType);
    }

    private static bool TryParseItemStatus(string? raw, out ItemStatus status)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            status = default;
            return false;
        }

        var normalized = raw.Replace("_", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase);

        return Enum.TryParse(normalized, true, out status);
    }
}
