using Arah.Api.Contracts.Wallets;
using Arah.Api.Security;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>Caixa comum do território (FASE22): membros põem parte do saldo e a curadoria usa para apoiar alguém.</summary>
[ApiController]
[Route("api/v1/community-wallet/fund")]
[Produces("application/json")]
[Tags("CommunityWallet")]
public sealed class CommunityFundController : ControllerBase
{
    private readonly CommunityFundService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public CommunityFundController(CommunityFundService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Quanto há na caixa comum e se posso usar.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CommunityFundResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CommunityFundResponse>> Get([FromQuery] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var result = await _service.GetAsync(userId.Value, territoryId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>O que entrou na caixa e o que saiu dela, mais recentes primeiro.</summary>
    [HttpGet("entries")]
    [ProducesResponseType(typeof(ListFundEntriesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ListFundEntriesResponse>> Entries(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var result = await _service.ListEntriesAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListFundEntriesResponse(result.Value!.Items.Select(ToResponse).ToList(), result.Value.HasMore))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Põe parte do meu saldo na caixa comum. Sem saldo, 409.</summary>
    [HttpPost("contributions")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(CommunityFundResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CommunityFundResponse>> Contribute([FromBody] FundContributionRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ContributeAsync(
            userId.Value, new FundContributionInput(request.TerritoryId, request.Amount, request.IdempotencyKey), cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, ToResponse(result.Value!))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Usa a caixa comum para apoiar um membro (curadoria), dizendo para quê. Se a caixa não tem o valor, 409.</summary>
    [HttpPost("allocations")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(FundEntryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FundEntryResponse>> Allocate([FromBody] FundAllocationRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.AllocateAsync(
            userId.Value,
            new FundAllocationInput(request.TerritoryId, request.ToUserId, request.Amount, request.Purpose ?? string.Empty, request.IdempotencyKey),
            cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, ToResponse(result.Value!))
            : Failure(result.Error!.Value, result.Message);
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

    private static CommunityFundResponse ToResponse(FundSummary s) => new(
        s.TerritoryId, new CurrencyResponse(s.Settings.CurrencyName, s.Settings.CurrencySymbol), s.Balance, s.CanAllocate, s.Settings.MaxTransfer);

    private static FundEntryResponse ToResponse(FundEntryView v) => new(
        v.Entry.Id, v.Change, v.Mine, v.RecipientName, v.CuratorName, v.Entry.Note, v.Entry.CreatedAtUtc);
}
