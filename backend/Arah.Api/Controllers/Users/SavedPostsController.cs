using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.Users;
using Arah.Api.Security;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Salvos: posts guardados pelo marcador do card, os mesmos em qualquer aparelho.
/// </summary>
[ApiController]
[Route("api/v1/users/me/saved-posts")]
[Produces("application/json")]
[Tags("User Profile")]
public sealed class SavedPostsController : ControllerBase
{
    private readonly SavedPostService _savedPostService;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public SavedPostsController(SavedPostService savedPostService, CurrentUserAccessor currentUserAccessor)
    {
        _savedPostService = savedPostService;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Meus salvos, mais recentes primeiro. Só o que eu posso ver no feed; <c>hasMore</c> diz se há próxima página.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListSavedPostsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListSavedPostsResponse>> List(
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var page = await _savedPostService.ListAsync(userContext.User.Id, pageNumber, pageSize, cancellationToken);
        return Ok(new ListSavedPostsResponse(
            page.Items
                .Select(i => new SavedPostResponse(i.PostId, i.TerritoryId, i.Title, i.AuthorDisplayName, i.SavedAtUtc))
                .ToList(),
            page.HasMore));
    }

    /// <summary>Guarda o post (guardar de novo não duplica).</summary>
    [HttpPut("{postId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Save([FromRoute] Guid postId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var outcome = await _savedPostService.SaveAsync(userContext.User.Id, postId, cancellationToken);
        return outcome == SavePostOutcome.PostNotFound ? NotFound() : NoContent();
    }

    /// <summary>Tira dos salvos.</summary>
    [HttpDelete("{postId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Remove([FromRoute] Guid postId, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        await _savedPostService.RemoveAsync(userContext.User.Id, postId, cancellationToken);
        return NoContent();
    }
}
