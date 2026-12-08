using Arah.Api.Contracts.Admin;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Modules.Moderation.Domain.Work;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/territories/{territoryId:guid}/verifications")]
[Produces("application/json")]
[Tags("Verification")]
public sealed class TerritoryVerificationController : ControllerBase
{
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly VerificationQueueService _verificationQueue;

    public TerritoryVerificationController(
        CurrentUserAccessor currentUserAccessor,
        AccessEvaluator accessEvaluator,
        VerificationQueueService verificationQueue)
    {
        _currentUserAccessor = currentUserAccessor;
        _accessEvaluator = accessEvaluator;
        _verificationQueue = verificationQueue;
    }

    /// <summary>
    /// Decide verificação documental de residência (fallback humano: Curator do território).
    /// </summary>
    [HttpPost("residency/{workItemId:guid}/decide")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DecideResidency(
        [FromRoute] Guid territoryId,
        [FromRoute] Guid workItemId,
        [FromBody] CompleteWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        // Curadoria provisória da fundação não decide residência de outras pessoas (só a eleita).
        var isCurator = await _accessEvaluator.HasFullCapabilityAsync(
            userContext.User.Id,
            territoryId,
            MembershipCapabilityType.Curator,
            cancellationToken);
        if (!isCurator)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!Enum.TryParse<WorkItemOutcome>(request.Outcome, true, out var outcome) ||
            (outcome != WorkItemOutcome.Approved && outcome != WorkItemOutcome.Rejected))
        {
            return BadRequest(new { error = $"Invalid outcome: {request.Outcome}" });
        }

        var result = await _verificationQueue.DecideResidencyAsync(
            workItemId,
            userContext.User.Id,
            outcome,
            request.Notes,
            cancellationToken,
            territoryId);

        if (!result.IsSuccess)
        {
            if (string.Equals(result.Error, "Work item not found.", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            return BadRequest(new { error = result.Error ?? "Unable to decide residency verification." });
        }

        return Ok(new { message = "Residency verification decided." });
    }
}

