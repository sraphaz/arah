using Arah.Api.Contracts.Wallets;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Domain.Wallets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Carteira territorial (FASE22): saldo em Aratá, envios entre vizinhos e créditos comunitários
/// dados pela curadoria (lista pública). Comprar Aratá com reais ainda não está disponível.
/// </summary>
[ApiController]
[Route("api/v1/community-wallet")]
[Produces("application/json")]
[Tags("CommunityWallet")]
public sealed class CommunityWalletController : ControllerBase
{
    private readonly CommunityWalletService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public CommunityWalletController(CommunityWalletService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Minha carteira no território: saldo, quanto existe e o teto de créditos do mês.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CommunityWalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CommunityWalletResponse>> Get([FromQuery] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var result = await _service.GetSummaryAsync(userId.Value, territoryId, cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);
        var s = result.Value!;
        return Ok(new CommunityWalletResponse(
            s.TerritoryId,
            new CurrencyResponse(s.Settings.CurrencyName, s.Settings.CurrencySymbol),
            s.Balance,
            s.InCirculation,
            s.CreditedThisMonth,
            s.Settings.MonthlyCreditCap,
            s.CanCredit,
            TopUpAvailable: false,
            Limits(s.Settings)));
    }

    /// <summary>Ajustes da moeda do território (nome, símbolo, tetos e atalhos). Membros podem ver.</summary>
    [HttpGet("settings")]
    [ProducesResponseType(typeof(WalletSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<WalletSettingsResponse>> GetSettings([FromQuery] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var summary = await _service.GetSummaryAsync(userId.Value, territoryId, cancellationToken);
        if (!summary.IsSuccess) return Failure(summary.Error!.Value, summary.Message);
        return Ok(ToResponse(summary.Value!.Settings));
    }

    /// <summary>O que a curadoria mudou nas regras da moeda, mais recentes primeiro. Membros podem ver.</summary>
    [HttpGet("settings/history")]
    [ProducesResponseType(typeof(ListCurrencyRulesHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ListCurrencyRulesHistoryResponse>> SettingsHistory(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var result = await _service.ListRulesHistoryAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListCurrencyRulesHistoryResponse(result.Value!.Items.Select(ToResponse).ToList(), result.Value.HasMore))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>A curadoria ajusta a moeda do território.</summary>
    [HttpPut("settings")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WalletSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<WalletSettingsResponse>> UpdateSettings(
        [FromQuery] Guid territoryId,
        [FromBody] UpdateWalletSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var result = await _service.UpdateSettingsAsync(userId.Value, territoryId, new WalletSettingsInput(
            request.CurrencyName ?? string.Empty, request.CurrencySymbol ?? string.Empty, request.MonthlyCreditCap,
            request.MaxTransfer, request.MaxCredit, request.TransferPresets, request.CreditPresets), cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    private static WalletLimitsResponse Limits(CommunityWalletSettings s) =>
        new(s.MaxTransfer, s.MaxCredit, s.TransferPresets, s.CreditPresets);

    private static WalletSettingsResponse ToResponse(CommunityWalletSettings s) => new(
        s.TerritoryId,
        new CurrencyResponse(s.CurrencyName, s.CurrencySymbol),
        s.MonthlyCreditCap,
        Limits(s),
        Customized: s.UpdatedByUserId is not null,
        s.UpdatedByUserId is null ? null : s.UpdatedAtUtc);

    /// <summary>Movimentações da minha carteira, mais recentes primeiro.</summary>
    [HttpGet("entries")]
    [ProducesResponseType(typeof(ListWalletEntriesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWalletEntriesResponse>> Entries(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListEntriesAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken);
        return Ok(new ListWalletEntriesResponse(page.Items.Select(ToResponse).ToList(), page.HasMore));
    }

    /// <summary>Créditos comunitários do território (lista pública para os membros).</summary>
    [HttpGet("credits")]
    [ProducesResponseType(typeof(ListWalletCreditsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ListWalletCreditsResponse>> Credits(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var page = await _service.ListCreditsAsync(userId.Value, territoryId, pageNumber, pageSize, cancellationToken);
        return Ok(new ListWalletCreditsResponse(page.Items.Select(ToResponse).ToList(), page.HasMore));
    }

    /// <summary>Membros do território pelo nome, para escolher para quem enviar.</summary>
    [HttpGet("recipients")]
    [ProducesResponseType(typeof(IReadOnlyList<WalletRecipientResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WalletRecipientResponse>>> Recipients(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });
        var people = await _service.SearchRecipientsAsync(userId.Value, territoryId, q, cancellationToken);
        return Ok(people.Select(p => new WalletRecipientResponse(p.UserId, p.DisplayName, p.IsResident)).ToList());
    }

    /// <summary>Envia Aratá para outro membro. Sem saldo, 409.</summary>
    [HttpPost("transfers")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WalletEntryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WalletEntryResponse>> Transfer([FromBody] TransferRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.TransferAsync(
            userId.Value,
            new TransferInput(request.TerritoryId, request.ToUserId, request.Amount, request.Note, request.IdempotencyKey),
            cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, ToResponse(result.Value!))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Dá um crédito comunitário (curadoria), com motivo e dentro do teto do mês.</summary>
    [HttpPost("credits")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(WalletCreditResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WalletCreditResponse>> Credit([FromBody] CreditRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.CreditAsync(
            userId.Value,
            new CreditInput(request.TerritoryId, request.ToUserId, request.Amount, request.Reason ?? string.Empty, request.IdempotencyKey),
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

    private static CurrencyRulesRevisionResponse ToResponse(CurrencyRulesRevisionView v) => new(
        v.Revision.Id, v.CuratorName, v.Revision.ChangedAtUtc,
        v.Revision.Changes.Select(c => new CurrencyRuleChangeResponse(c.Rule.ToString(), c.From, c.To)).ToList());

    private static WalletEntryResponse ToResponse(WalletEntryView v) => new(
        v.Entry.Id, v.Entry.Kind.ToString(), v.Entry.Amount, v.Entry.CounterpartyUserId, v.CounterpartyName, v.Entry.Note, v.Entry.CreatedAtUtc);

    private static WalletCreditResponse ToResponse(WalletCreditView v) => new(
        v.Entry.Id, v.Entry.Amount, v.Entry.AccountUserId, v.RecipientName, v.Entry.CounterpartyUserId ?? Guid.Empty,
        v.CuratorName, v.Entry.Note ?? string.Empty, v.Entry.CreatedAtUtc);
}
