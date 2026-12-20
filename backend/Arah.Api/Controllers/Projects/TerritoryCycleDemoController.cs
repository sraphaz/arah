using Arah.Api.Security;
using Arah.Application.Services.Projects;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Cenário de demonstração do ciclo territorial (Rio do Peixe): alertas, pedidos e oferta, mutirão e projetos fictícios,
/// marcados "(demonstração)". Só a administração.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/cycle-demo")]
[Produces("application/json")]
[Tags("Projects")]
public sealed class TerritoryCycleDemoController : ControllerBase
{
    private readonly TerritoryCycleDemoService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryCycleDemoController(TerritoryCycleDemoService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Se quem pede pode criar a demonstração (administração).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CanRun([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return Ok(new { canRun = await _service.CanRunAsync(user.User.Id, cancellationToken) });
    }

    /// <summary>Cria o cenário. Não duplica: se já existe, responde AlreadyThere.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Run([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        var result = await _service.RunAsync(user.User.Id, territoryId, cancellationToken);
        return result.Status switch
        {
            CycleDemoStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            CycleDemoStatus.NotFound => NotFound(),
            _ => Ok(new
            {
                status = result.Status.ToString(),
                projects = result.Projects,
                demands = result.Demands,
                alerts = result.Alerts,
                eventCreated = result.EventCreated
            })
        };
    }
}
