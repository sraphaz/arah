using Microsoft.AspNetCore.RateLimiting;
using Arah.Api.Contracts.Payments;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.Payments;
using Arah.Domain.Financial;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// "Receber pelo Arah" (FASE7): para onde vai o dinheiro de quem vende, hospeda ou organiza compra
/// coletiva. Uma conta por pessoa; o provedor de pagamento abre a conta que recebe os repasses.
/// </summary>
[ApiController]
[Route("api/v1/users/me/receiving-account")]
[Produces("application/json")]
[Tags("Payments")]
public sealed class ReceivingAccountController : ControllerBase
{
    private readonly ReceivingAccountService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public ReceivingAccountController(ReceivingAccountService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>A minha conta de recebimento (204 se ainda não cadastrei).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ReceivingAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var account = await _service.GetMineAsync(userId.Value, cancellationToken);
        return account is null ? NoContent() : Ok(ToResponse(account));
    }

    /// <summary>Cadastra ou troca os dados. 400 com CPF/CNPJ ou chave Pix inválidos.</summary>
    [HttpPut]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(ReceivingAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ReceivingAccountResponse>> Save(
        [FromBody] SaveReceivingAccountRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryName<ReceivingDocumentType>(request.DocumentType, out var documentType))
            return BadRequest(new { error = "documentType must be Cpf or Cnpj." });
        if (!TryName<PixKeyType>(request.PixKeyType, out var pixKeyType))
            return BadRequest(new { error = "pixKeyType must be Cpf, Cnpj, Email, Phone or Random." });

        var result = await _service.SaveAsync(
            userId.Value,
            new ReceivingAccountInput(request.HolderName ?? string.Empty, documentType, request.Document ?? string.Empty,
                pixKeyType, request.PixKey ?? string.Empty),
            cancellationToken);
        if (result.IsSuccess) return Ok(ToResponse(result.Value!));
        return result.Error == CommunityError.NotFound
            ? NotFound(new { error = result.Message })
            : BadRequest(new { error = result.Message });
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    /// <summary>Só o nome exato do enum, sem números nem combinações.</summary>
    private static bool TryName<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, text?.Trim(), StringComparison.OrdinalIgnoreCase));
        value = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    /// <summary>CPF ***.456.789-** e CNPJ **.345.678/0001-**: o meio aparece, para a pessoa reconhecer.</summary>
    public static string MaskDocument(ReceivingDocumentType type, string digits) => type == ReceivingDocumentType.Cpf && digits.Length == 11
        ? $"***.{digits[3..6]}.{digits[6..9]}-**"
        : digits.Length == 14
            ? $"**.{digits[2..5]}.{digits[5..8]}/{digits[8..12]}-**"
            : "***";

    private static ReceivingAccountResponse ToResponse(ReceivingAccount a) => new(
        a.HolderName, a.DocumentType.ToString(), MaskDocument(a.DocumentType, a.Document), a.PixKeyType.ToString(), a.PixKey,
        a.Status.ToString(), a.StatusReason, a.IsActive, a.UpdatedAtUtc);
}
