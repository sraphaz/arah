using Arah.Api.Security;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Intelligence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Intelligence;

/// <summary>
/// Revisão da curadoria sobre sinais externos do território (TI-2). Os itens aparecem na fila do
/// território (<c>GET /api/v1/territories/{id}/work-items?type=SIGNALREVIEW</c>).
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/intelligence/reviews")]
[Produces("application/json")]
[Tags("Intelligence")]
public sealed class TerritoryIntelligenceReviewController : ControllerBase
{
    private readonly SignalReviewService _reviews;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryIntelligenceReviewController(SignalReviewService reviews, CurrentUserAccessor currentUserAccessor)
    {
        _reviews = reviews;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>
    /// Corpo da decisão. <c>outcome</c>: APPROVE (ou APPROVED), ADJUST ou REJECT (ou REJECTED).
    /// <c>notes</c> é a justificativa (obrigatória para ajustar e recusar); title, summary e severity
    /// (info, watch, warning, emergency) são os ajustes; <c>validUntilUtc</c> diz até quando vale um sinal
    /// que veio sem validade (publicar exige validade).
    /// </summary>
    public sealed record SignalReviewDecisionRequest(string? Outcome, string? Notes, string? Title, string? Summary, string? Severity, DateTime? ValidUntilUtc = null);

    /// <summary>Aprova, ajusta ou recusa o sinal. Segunda decisão: 409 already_reviewed.</summary>
    [HttpPost("{workItemId:guid}/decide")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decide(
        Guid territoryId,
        Guid workItemId,
        [FromBody] SignalReviewDecisionRequest? request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        if (ParseOutcome(request?.Outcome) is not { } outcome)
            return BadRequest(new { error = "outcome must be APPROVE, ADJUST or REJECT." });

        var adjustment = new SignalAdjustment(request!.Title, request.Summary, request.Severity,
            request.ValidUntilUtc is { } until ? DateTime.SpecifyKind(until.ToUniversalTime(), DateTimeKind.Utc) : null);
        var result = await _reviews.DecideAsync(userContext.User.Id, territoryId, workItemId, outcome, request.Notes, adjustment, cancellationToken);
        return result.Status switch
        {
            SignalReviewStatus.Done => Ok(new
            {
                workItemId,
                outcome = outcome.ToString().ToUpperInvariant(),
                status = result.Match!.Status.ToString(),
                publishedPostId = result.Match.PublishedPostId,
            }),
            // 403 e não 401: o app trata 401 como sessão expirada.
            SignalReviewStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = "Only curators of this territory decide." }),
            SignalReviewStatus.AlreadyReviewed => Conflict(new { error = "already_reviewed" }),
            SignalReviewStatus.Invalid => BadRequest(new { error = result.Message }),
            _ => NotFound(),
        };
    }

    private static SignalReviewOutcome? ParseOutcome(string? value) => value?.Trim().ToUpperInvariant() switch
    {
        "APPROVE" or "APPROVED" => SignalReviewOutcome.Approve,
        "ADJUST" or "ADJUSTED" => SignalReviewOutcome.Adjust,
        "REJECT" or "REJECTED" => SignalReviewOutcome.Reject,
        _ => null,
    };
}
