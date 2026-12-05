using Arah.Api.Contracts.Transactions;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/territories/{territoryId:guid}/payouts")]
[Produces("application/json")]
[Tags("Payouts — FASE55")]
public sealed class TerritoryPayoutsController : ControllerBase
{
    private readonly PayoutConsolidationService _payouts;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _access;

    public TerritoryPayoutsController(PayoutConsolidationService payouts, CurrentUserAccessor currentUserAccessor, AccessEvaluator access)
    {
        _payouts = payouts;
        _currentUserAccessor = currentUserAccessor;
        _access = access;
    }

    /// <summary>
    /// Payout consolidado por período (AC-55-5) — agrega o split das transações pagas. Dado financeiro do
    /// território: exige login e a gestão financeira do território (ou o administrador do sistema).
    /// </summary>
    [HttpGet("consolidated")]
    [ProducesResponseType(typeof(ConsolidatedPayoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ConsolidatedPayoutResponse>> GetConsolidated(
        Guid territoryId,
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null)
        {
            return Unauthorized();
        }

        // Gestão financeira do território (nomeada pela curadoria) ou administrador do sistema.
        if (!await _access.HasCapabilityAsync(user.User.Id, territoryId, MembershipCapabilityType.FinancialManager, cancellationToken))
        {
            return Forbid();
        }

        var result = await _payouts.GetConsolidatedAsync(territoryId, from, to, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error ?? "Consolidation failed." });
        }

        var payout = result.Value!;
        return Ok(new ConsolidatedPayoutResponse(
            payout.TerritoryId,
            payout.FromUtc,
            payout.ToUtc,
            payout.Currency,
            payout.TransactionCount,
            payout.TotalGrossAmount,
            payout.TotalFeeAmount,
            payout.Lines.Select(l => new ConsolidatedPayoutLineResponse(l.Recipient, l.Amount)).ToList()));
    }
}
