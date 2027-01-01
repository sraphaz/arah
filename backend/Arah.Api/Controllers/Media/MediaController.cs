using Arah.Api;
using Arah.Api.Contracts.Media;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Controller para operações com mídias (imagens, vídeos, etc.).
/// </summary>
[ApiController]
[Route("api/v1/media")]
[Produces("application/json")]
[Tags("Media")]
public sealed class MediaController : ControllerBase
{
    private readonly MediaService _mediaService;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly MediaAccessService _mediaAccess;

    public MediaController(
        MediaService mediaService,
        CurrentUserAccessor currentUserAccessor,
        MediaAccessService mediaAccess)
    {
        _mediaService = mediaService;
        _currentUserAccessor = currentUserAccessor;
        _mediaAccess = mediaAccess;
    }

    /// <summary>
    /// Faz upload de uma mídia (imagem, vídeo, etc.).
    /// </summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<MediaAssetResponse>> UploadMedia(
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "Arquivo é obrigatório." });
        }

        if (string.IsNullOrWhiteSpace(file.ContentType))
        {
            return BadRequest(new { error = "Tipo MIME do arquivo é obrigatório." });
        }

        using var stream = file.OpenReadStream();
        var result = await _mediaService.UploadMediaAsync(
            stream,
            file.ContentType,
            file.FileName,
            userContext.User.Id,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var mediaAsset = result.Value!;
        var response = new MediaAssetResponse(
            mediaAsset.Id,
            mediaAsset.UploadedByUserId,
            mediaAsset.MediaType.ToString().ToUpperInvariant(),
            mediaAsset.MimeType,
            mediaAsset.StorageKey,
            mediaAsset.SizeBytes,
            mediaAsset.WidthPx,
            mediaAsset.HeightPx,
            mediaAsset.Checksum,
            mediaAsset.CreatedAtUtc,
            mediaAsset.IsDeleted);

        return Created($"/api/v1/media/{mediaAsset.Id}", response);
    }

    /// <summary>
    /// Faz download de uma mídia. Exige login e que a pessoa possa ver o dono da mídia (post, conversa,
    /// perfil...); quem não pode recebe 404, como se a mídia não existisse. Link assinado de 15 minutos.
    /// O navegador não guarda a resposta: a cópia abriria para outra conta sem passar por essa conferência.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadMedia(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var (visibleAsset, denied) = await VisibleAssetAsync(id, cancellationToken);
        if (denied is not null || visibleAsset is null)
        {
            return denied ?? NotFound();
        }

        var mediaAsset = visibleAsset;

        var urlResult = await _mediaService.GetMediaUrlAsync(id, MediaAccessService.DirectLinkTtl, cancellationToken);
        if (urlResult.IsFailure)
        {
            return NotFound(new { error = urlResult.Error });
        }

        // Para armazenamento local, retornar o arquivo diretamente
        // Em produção com cloud storage, isso retornaria uma redirect ou signed URL
        var url = urlResult.Value!;
        if (url.StartsWith("/media/", StringComparison.OrdinalIgnoreCase))
        {
            // URL relativa para armazenamento local - retornar arquivo
            var storageKey = url.Substring(7); // Remove "/media/"
            return File($"/media/{storageKey}", mediaAsset.MimeType, enableRangeProcessing: true);
        }

        // Para cloud storage, retornar redirect
        return Redirect(url);
    }

    /// <summary>A mídia, se existe e a pessoa logada pode vê-la; senão a resposta (401 ou 404).</summary>
    private async Task<(MediaAsset? Asset, IActionResult? Denied)> VisibleAssetAsync(Guid id, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return (null, Unauthorized());
        }

        var mediaAsset = await _mediaService.GetMediaAssetAsync(id, cancellationToken);
        if (mediaAsset is null || mediaAsset.IsDeleted ||
            !await _mediaAccess.CanViewAsync(mediaAsset, userContext.User.Id, cancellationToken))
        {
            return (null, NotFound(new { error = "Mídia não encontrada." }));
        }

        return (mediaAsset, null);
    }

    /// <summary>
    /// Obtém informações sobre uma mídia (mesmas regras de acesso do download).
    /// </summary>
    [HttpGet("{id:guid}/info")]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MediaAssetResponse>> GetMediaInfo(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var (visibleAsset, denied) = await VisibleAssetAsync(id, cancellationToken);
        if (denied is not null || visibleAsset is null)
        {
            return (ActionResult?)denied ?? NotFound();
        }

        var mediaAsset = visibleAsset;

        var response = new MediaAssetResponse(
            mediaAsset.Id,
            mediaAsset.UploadedByUserId,
            mediaAsset.MediaType.ToString().ToUpperInvariant(),
            mediaAsset.MimeType,
            mediaAsset.StorageKey,
            mediaAsset.SizeBytes,
            mediaAsset.WidthPx,
            mediaAsset.HeightPx,
            mediaAsset.Checksum,
            mediaAsset.CreatedAtUtc,
            mediaAsset.IsDeleted);

        return Ok(response);
    }

    /// <summary>
    /// Deleta uma mídia.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMedia(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _mediaService.DeleteMediaAsync(id, userContext.User.Id, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }
}