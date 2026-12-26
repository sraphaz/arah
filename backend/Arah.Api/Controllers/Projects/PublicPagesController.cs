using Arah.Api.PublicPages;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Páginas de leitura para quem ainda não tem conta (FASE67). HTML pronto do servidor: abre rápido no
/// celular e aparece com título e foto quando o link é mandado numa conversa. O site publicado encaminha
/// <c>/p/**</c> para cá (infrastructure/gcp-free/deploy-web-hosting.py).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("p")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class PublicPagesController : ControllerBase
{
    private readonly ProjectService _projects;
    private readonly ITerritoryRepository _territories;
    private readonly EntityMediaService _media;

    public PublicPagesController(ProjectService projects, ITerritoryRepository territories, EntityMediaService media)
    {
        _projects = projects;
        _territories = territories;
        _media = media;
    }

    /// <summary>Página do projeto, só quando a organização ligou.</summary>
    [HttpGet("projects/{projectId:guid}")]
    [EnableRateLimiting("public-page")]
    public async Task<ContentResult> Project(Guid projectId, CancellationToken cancellationToken)
    {
        Response.Headers["Content-Security-Policy"] = PublicProjectPage.ContentSecurityPolicy;
        // O link vale para quem recebeu; a página não entra em buscador.
        Response.Headers["X-Robots-Tag"] = "noindex";

        var project = await _projects.GetPublicAsync(projectId, cancellationToken);
        if (project is null)
        {
            // Mesma resposta para "não existe" e "não é público": o link não revela qual dos dois.
            Response.Headers.CacheControl = "no-store";
            return Html(PublicProjectPage.NotFound(), StatusCodes.Status404NotFound);
        }

        var territory = await _territories.GetByIdAsync(project.TerritoryId, cancellationToken);
        var media = await _media.ListAsync(MediaOwnerType.Project, new[] { projectId }, cancellationToken);
        var cover = media.GetValueOrDefault(projectId)?.FirstOrDefault(m => m.Type == MediaType.Image)?.Url;

        // Um minuto: segura um link que se espalha e ainda assim some logo depois de desligado.
        Response.Headers.CacheControl = "public, max-age=60";
        return Html(PublicProjectPage.Render(project, territory?.Name, cover), StatusCodes.Status200OK);
    }

    private static ContentResult Html(string html, int statusCode) => new()
    {
        Content = html,
        ContentType = "text/html; charset=utf-8",
        StatusCode = statusCode
    };
}
