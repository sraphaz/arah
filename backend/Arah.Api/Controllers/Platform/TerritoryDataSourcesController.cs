using Arah.Api.Contracts.Territories;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.DataSources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Fontes de dados abertos do território (OpenStreetMap, alertas oficiais, IBGE...): cada uma nasce
/// ligada, com frequência própria. A curadoria liga, desliga, ajusta a frequência e pede "atualizar agora".
/// Lugares importados entram no mapa como sugestão, para os moradores confirmarem.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/data-sources")]
[Produces("application/json")]
[Tags("TerritoryDataSources")]
public sealed class TerritoryDataSourcesController : ControllerBase
{
    private readonly TerritoryDataSourceService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryDataSourcesController(TerritoryDataSourceService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Todas as fontes, com a configuração de fato do território (curadoria).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TerritoryDataSourcesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TerritoryDataSourcesResponse>> List([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ListAsync(userId.Value, territoryId, cancellationToken);
        return result.IsSuccess
            ? Ok(new TerritoryDataSourcesResponse(territoryId, result.Value!.Select(ToResponse).ToList()))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Liga/desliga e ajusta a frequência de uma fonte. 400 fora dos limites; 403 nos alertas oficiais sem ser administração.</summary>
    [HttpPatch("{sourceCode}")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(TerritoryDataSourceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TerritoryDataSourceResponse>> Update(
        [FromRoute] Guid territoryId,
        [FromRoute] string sourceCode,
        [FromBody] UpdateTerritoryDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.UpdateAsync(userId.Value, territoryId, sourceCode, request.Enabled, request.RefreshMinutes, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Atualiza a fonte agora. 409 se a fonte está desligada ou ainda não tem conector.</summary>
    [HttpPost("{sourceCode}/run")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(TerritoryDataSourceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TerritoryDataSourceResponse>> Run(
        [FromRoute] Guid territoryId,
        [FromRoute] string sourceCode,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.RunNowAsync(userId.Value, territoryId, sourceCode, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    private ActionResult Failure(CommunityError error, string? message) => error switch
    {
        CommunityError.NotFound => NotFound(new { error = message }),
        // 403 e não 401: o app trata 401 como sessão expirada.
        CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = message }),
        CommunityError.Conflict => Conflict(new { error = message }),
        _ => BadRequest(new { error = message })
    };

    private static TerritoryDataSourceResponse ToResponse(TerritoryDataSourceView v) => new(
        v.Source.Code,
        v.Source.Name,
        v.Source.Description,
        v.Source.Kind.ToString(),
        v.Source.License,
        v.Source.Attribution,
        v.Source.Url,
        v.Source.Available,
        v.Enabled,
        v.EnabledIsDefault,
        v.CanToggle,
        v.RefreshMinutes,
        v.RefreshIsDefault,
        (int)v.Source.DefaultRefresh.TotalMinutes,
        (int)v.Source.MinRefresh.TotalMinutes,
        (int)v.Source.MaxRefresh.TotalMinutes,
        v.LastRunAtUtc,
        v.NextRunAtUtc,
        v.LastStatus,
        v.LastError,
        v.LastItemCount);
}
