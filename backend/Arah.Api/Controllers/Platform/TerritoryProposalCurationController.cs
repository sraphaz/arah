using Arah.Api.Contracts.Admin;
using Arah.Api.Security;
using Arah.Application.Interfaces.Geo;
using Arah.Modules.Moderation.Domain.Work;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Propostas de território desenhadas no mapa dentro de um território-mãe: a curadoria dele aprova ou
/// recusa pela fila (item de trabalho <c>TerritoryProposal</c>). Quem propôs é avisado.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/territory-proposals")]
[Produces("application/json")]
[Tags("Territories")]
public sealed class TerritoryProposalCurationController : ControllerBase
{
    private readonly ITerritoryProposalService _proposals;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryProposalCurationController(ITerritoryProposalService proposals, CurrentUserAccessor currentUserAccessor)
    {
        _proposals = proposals;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Aprova (APPROVED) ou recusa (REJECTED) a proposta. Corpo: outcome, notes (motivo, opcional).</summary>
    [HttpPost("{workItemId:guid}/decide")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decide(
        Guid territoryId,
        Guid workItemId,
        [FromBody] CompleteWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        if (!Enum.TryParse<WorkItemOutcome>(request.Outcome, true, out var outcome) ||
            outcome is not (WorkItemOutcome.Approved or WorkItemOutcome.Rejected))
            return BadRequest(new { error = "outcome must be APPROVED or REJECTED." });

        var decision = await _proposals.DecideByCuratorAsync(
            userContext.User.Id, territoryId, workItemId, outcome == WorkItemOutcome.Approved, request.Notes, cancellationToken);
        return decision switch
        {
            TerritoryProposalDecision.Done => Ok(new { workItemId, outcome = outcome.ToString() }),
            // 403 e não 401: o app trata 401 como sessão expirada.
            TerritoryProposalDecision.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = "Only curators of this territory decide." }),
            TerritoryProposalDecision.AlreadyDecided => Conflict(new { error = "This proposal was already decided." }),
            TerritoryProposalDecision.Invalid => BadRequest(new { error = "Notes are too long." }),
            _ => NotFound()
        };
    }
}
