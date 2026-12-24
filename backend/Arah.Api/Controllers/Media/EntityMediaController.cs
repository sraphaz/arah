using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.Media;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Fotos e vídeos de pedidos e ofertas, hospedagens, compras coletivas, bem-estar (FASE10) e projetos (FASE63).
/// O app envia cada arquivo em <c>api/v1/media/upload</c> e depois troca a lista aqui.
/// As respostas de cada funcionalidade já trazem as fotos (campo <c>media</c>).
/// </summary>
[ApiController]
[Route("api/v1/media/owners")]
[Produces("application/json")]
[Tags("Media")]
public sealed class EntityMediaController : ControllerBase
{
    /// <summary>Nome na rota → tipo de dono.</summary>
    public static readonly IReadOnlyDictionary<string, MediaOwnerType> Owners =
        new Dictionary<string, MediaOwnerType>(StringComparer.OrdinalIgnoreCase)
        {
            ["demand"] = MediaOwnerType.Demand,
            ["demand-offer"] = MediaOwnerType.DemandOffer,
            ["stay-listing"] = MediaOwnerType.StayListing,
            ["group-buy"] = MediaOwnerType.GroupBuy,
            ["wellness-space"] = MediaOwnerType.WellnessSpace,
            ["wellness-offering"] = MediaOwnerType.WellnessOffering,
            ["project"] = MediaOwnerType.Project,
        };

    private readonly EntityMediaService _media;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public EntityMediaController(EntityMediaService media, CurrentUserAccessor currentUserAccessor)
    {
        _media = media;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>
    /// Troca as fotos e vídeos do dono (owner: demand, demand-offer, stay-listing, group-buy, wellness-space, wellness-offering ou project). Só quem é dono.
    /// Até 10 itens e 1 vídeo por padrão (limites de mídia do território); em demand-offer (oferta num pedido), até 3 fotos.
    /// </summary>
    [HttpPut("{owner}/{ownerId:guid}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(EntityMediaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntityMediaResponse>> Replace(
        string owner,
        Guid ownerId,
        [FromBody] ReplaceEntityMediaRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        if (!Owners.TryGetValue(owner, out var ownerType)) return NotFound(new { error = "Unknown media owner." });
        if (request?.MediaIds is null) return BadRequest(new { error = "mediaIds is required." });

        var result = await _media.ReplaceAsync(ownerType, ownerId, userContext.User.Id, request.MediaIds, cancellationToken);
        if (result.IsSuccess)
            return Ok(new EntityMediaResponse(result.Value!.Select(MediaItemResponse.From).ToList()));

        return result.Error switch
        {
            CommunityError.NotFound => NotFound(new { error = result.Message }),
            // 403 e não 401: o app trata 401 como sessão expirada.
            CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Message }),
            CommunityError.Conflict => Conflict(new { error = result.Message }),
            _ => BadRequest(new { error = result.Message })
        };
    }
}
