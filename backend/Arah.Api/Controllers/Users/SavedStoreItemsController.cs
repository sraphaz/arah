using Arah.Api.Security;
using Arah.Application.Services.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Users;

/// <summary>Salvos do Mercado: itens que a pessoa guardou para ver depois.</summary>
[ApiController]
[Route("api/v1/users/me/saved-items")]
[Produces("application/json")]
[Tags("Users")]
public sealed class SavedStoreItemsController : ControllerBase
{
    private readonly SavedStoreItemService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public SavedStoreItemsController(SavedStoreItemService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Meus itens salvos, mais recentes primeiro (sem itens ou lojas arquivados).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SavedStoreItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<SavedStoreItemResponse>>> List(
        CancellationToken cancellationToken,
        [FromQuery] int pageSize = SavedStoreItemService.MaxSaved)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
            return Unauthorized();

        var items = await _service.ListAsync(userContext.User.Id, pageSize, cancellationToken);
        return Ok(items.Select(i => new SavedStoreItemResponse(
            i.ItemId, i.TerritoryId, i.StoreId, i.Title, i.StoreName, i.PriceAmount, i.Currency, i.Unit, i.Available, i.SavedAtUtc)));
    }

    /// <summary>Guarda o item (guardar de novo não duplica). 404 se o item não existe ou foi arquivado.</summary>
    [HttpPut("{itemId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Save([FromRoute] Guid itemId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
            return Unauthorized();

        var outcome = await _service.SaveAsync(userContext.User.Id, itemId, cancellationToken);
        return outcome switch
        {
            SaveStoreItemOutcome.ItemNotFound => NotFound(),
            SaveStoreItemOutcome.LimitReached => Conflict(new { error = $"Você já tem {SavedStoreItemService.MaxSaved} itens salvos. Tire alguns para salvar outros." }),
            _ => NoContent(),
        };
    }

    /// <summary>Tira dos salvos.</summary>
    [HttpDelete("{itemId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Remove([FromRoute] Guid itemId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
            return Unauthorized();

        await _service.RemoveAsync(userContext.User.Id, itemId, cancellationToken);
        return NoContent();
    }
}

/// <summary>Item salvo do Mercado.</summary>
public sealed record SavedStoreItemResponse(
    Guid ItemId,
    Guid TerritoryId,
    Guid StoreId,
    string Title,
    string? StoreName,
    decimal? PriceAmount,
    string? Currency,
    string? Unit,
    bool Available,
    DateTime SavedAtUtc);
