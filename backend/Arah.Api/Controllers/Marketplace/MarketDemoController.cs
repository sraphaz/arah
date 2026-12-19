using Arah.Api.Security;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>Dados de demonstração do Mercado num território (lojas, produtos, evento e votação fictícios). Só a administração.</summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/market-demo")]
[Produces("application/json")]
[Tags("MarketDemo")]
public sealed class MarketDemoController : ControllerBase
{
    private readonly MarketDemoScenarioService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _access;

    public MarketDemoController(MarketDemoScenarioService service, CurrentUserAccessor currentUserAccessor, AccessEvaluator access)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
        _access = access;
    }

    /// <summary>Se quem pede pode criar os dados de demonstração (administração).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CanRun([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return Ok(new { canRun = await _access.IsSystemAdminAsync(user.User.Id, cancellationToken) });
    }

    /// <summary>Liga o Mercado, define taxa (8%) e prazo de reclamação (7 dias) e cria os dados fictícios. Não duplica.</summary>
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
            MarketDemoStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            MarketDemoStatus.NotFound => NotFound(),
            _ => Ok(new
            {
                status = result.Status.ToString(),
                stores = result.Stores,
                items = result.Items,
                eventCreated = result.EventCreated,
                votingCreated = result.VotingCreated
            })
        };
    }
}
