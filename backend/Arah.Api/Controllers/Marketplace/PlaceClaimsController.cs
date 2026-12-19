using Arah.Api.Contracts.Marketplace;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// "Esta loja é minha": quem já abriu loja liga a loja a um lugar do mapa (importado das fontes abertas
/// ou sugerido) e a curadoria confirma o dono. Confirmado, o lugar mostra "Loja na Arah".
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/place-claims")]
[Produces("application/json")]
[Tags("PlaceClaims")]
public sealed class PlaceClaimsController : ControllerBase
{
    private readonly PlaceClaimService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public PlaceClaimsController(PlaceClaimService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Pede o lugar para a minha loja. 409 sem loja no território ou se o lugar já tem dono.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PlaceClaimResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PlaceClaimResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlaceClaimResponse>> Create(
        [FromRoute] Guid territoryId,
        [FromBody] CreatePlaceClaimRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();

        var (outcome, claim) = await _service.ClaimAsync(userId.Value, territoryId, request.MapEntityId, cancellationToken);
        switch (outcome)
        {
            case PlaceClaimOutcome.PlaceNotFound:
                return NotFound(new { error = "Place not found." });
            case PlaceClaimOutcome.NeedsStore:
                return Conflict(new { error = "Open your store first.", code = "needs_store" });
            case PlaceClaimOutcome.AlreadyOwned:
                return Conflict(new { error = "This place already has a confirmed store.", code = "place_taken" });
        }

        var view = (await _service.ListMineAsync(userId.Value, territoryId, cancellationToken)).First(v => v.Claim.Id == claim!.Id);
        return outcome == PlaceClaimOutcome.Created
            ? StatusCode(StatusCodes.Status201Created, ToResponse(view))
            : Ok(ToResponse(view));
    }

    /// <summary>Meus pedidos neste território, mais recentes primeiro.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(IReadOnlyList<PlaceClaimResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<PlaceClaimResponse>>> Mine([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var views = await _service.ListMineAsync(userId.Value, territoryId, cancellationToken);
        return Ok(views.Select(ToResponse).ToList());
    }

    /// <summary>Pedidos para a curadoria. Query: status = pending (padrão) | all. 403 fora da curadoria.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PlaceClaimResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PlaceClaimResponse>>> List(
        [FromRoute] Guid territoryId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        PlaceClaimStatus? filter = string.Equals(status, "all", StringComparison.OrdinalIgnoreCase) ? null : PlaceClaimStatus.Pending;
        var views = await _service.ListForCurationAsync(userId.Value, territoryId, filter, cancellationToken);
        return views is null ? StatusCode(StatusCodes.Status403Forbidden) : Ok(views.Select(ToResponse).ToList());
    }

    /// <summary>Curadoria confirma o dono. 409 se já decidido ou se o lugar ganhou outro dono.</summary>
    [HttpPost("{claimId:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve([FromRoute] Guid territoryId, [FromRoute] Guid claimId, CancellationToken cancellationToken) =>
        DecideAsync(territoryId, claimId, approve: true, cancellationToken);

    /// <summary>Curadoria recusa o pedido.</summary>
    [HttpPost("{claimId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Reject([FromRoute] Guid territoryId, [FromRoute] Guid claimId, CancellationToken cancellationToken) =>
        DecideAsync(territoryId, claimId, approve: false, cancellationToken);

    /// <summary>Loja confirmada do lugar (para o mapa). 404 se o lugar não tem loja na Arah.</summary>
    [HttpGet("places/{mapEntityId:guid}")]
    [ProducesResponseType(typeof(PlaceStoreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlaceStoreResponse>> StoreForPlace(
        [FromRoute] Guid territoryId,
        [FromRoute] Guid mapEntityId,
        CancellationToken cancellationToken)
    {
        var link = await _service.StoreForPlaceAsync(territoryId, mapEntityId, cancellationToken);
        return link is null ? NotFound() : Ok(new PlaceStoreResponse(link.StoreId, link.StoreName));
    }

    private async Task<IActionResult> DecideAsync(Guid territoryId, Guid claimId, bool approve, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        return await _service.DecideAsync(userId.Value, territoryId, claimId, approve, cancellationToken) switch
        {
            PlaceClaimDecisionOutcome.Done => NoContent(),
            PlaceClaimDecisionOutcome.NotFound => NotFound(new { error = "Claim not found." }),
            PlaceClaimDecisionOutcome.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            PlaceClaimDecisionOutcome.PlaceTaken => Conflict(new { error = "This place already has a confirmed store.", code = "place_taken" }),
            _ => Conflict(new { error = "Claim already decided.", code = "already_decided" })
        };
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return user.Status == TokenStatus.Valid && user.User is not null ? user.User.Id : null;
    }

    private static PlaceClaimResponse ToResponse(PlaceClaimView view) =>
        new(view.Claim.Id,
            view.Claim.MapEntityId,
            view.PlaceName,
            view.PlaceCategory,
            view.Claim.StoreId,
            view.StoreName,
            view.ClaimantName,
            view.Claim.Status.ToString(),
            view.Claim.CreatedAtUtc,
            view.Claim.DecidedAtUtc);
}
