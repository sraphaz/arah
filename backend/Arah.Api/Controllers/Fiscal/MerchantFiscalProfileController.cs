using Arah.Api.Contracts.Fiscal;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.Fiscal;
using Arah.Domain.Fiscal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Fiscal;

/// <summary>
/// Cadastro fiscal da loja (FASE62.a): CPF ou CNPJ, nome ou razão social, município e regime. Só a
/// dona da loja vê e envia; com o pacote fiscal ativo no território, a loja só vende com o cadastro
/// aprovado pela administração.
/// </summary>
[ApiController]
[Produces("application/json")]
[Tags("Fiscal Packs")]
public sealed class MerchantFiscalProfileController : ControllerBase
{
    private readonly MerchantFiscalProfileService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public MerchantFiscalProfileController(MerchantFiscalProfileService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Situação fiscal da loja (dona da loja ou administração).</summary>
    [HttpGet("api/v1/stores/{storeId:guid}/fiscal-profile")]
    [ProducesResponseType(typeof(MerchantFiscalStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MerchantFiscalStatusResponse>> Get(Guid storeId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.GetAsync(userId.Value, storeId, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>A dona da loja envia (ou corrige) o cadastro; vai para a conferência.</summary>
    [HttpPut("api/v1/stores/{storeId:guid}/fiscal-profile")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(MerchantFiscalStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MerchantFiscalStatusResponse>> Submit(
        Guid storeId,
        [FromBody] SubmitMerchantFiscalProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryParse<MerchantTaxIdType>(request.TaxIdType, out var taxIdType))
            return BadRequest(new { error = "taxIdType must be Cpf or Cnpj." });
        if (!TryParse<MerchantTaxRegime>(request.TaxRegime, out var regime))
            return BadRequest(new { error = "taxRegime must be PessoaFisica, Mei, SimplesNacional, LucroPresumido or LucroReal." });

        var result = await _service.SubmitAsync(userId.Value, storeId, new MerchantFiscalInput(
            taxIdType, request.TaxId ?? string.Empty, request.LegalName ?? string.Empty, request.MunicipalityIbge, regime, request.Cnae),
            cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Fila da conferência (administração). Query: status (Pending, Approved, Rejected), pageNumber, pageSize.</summary>
    [HttpGet("api/v1/admin/merchant-fiscal-profiles")]
    [ProducesResponseType(typeof(IReadOnlyList<MerchantFiscalReviewItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MerchantFiscalReviewItemResponse>>> ListForReview(
        CancellationToken cancellationToken,
        [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var kycStatus = MerchantKycStatus.Pending;
        if (!string.IsNullOrWhiteSpace(status) && !TryParse(status, out kycStatus))
            return BadRequest(new { error = "status must be Pending, Approved or Rejected." });
        var result = await _service.ListForReviewAsync(userId.Value, kycStatus, pageNumber, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value!.Select(i => new MerchantFiscalReviewItemResponse(
                i.Profile.StoreId, i.Profile.TerritoryId, i.Profile.OwnerUserId, i.StoreName, ToResponse(i.Profile))).ToList())
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Aprova a versão conferida do cadastro (administração): a loja passa a poder vender. Corpo: revision.</summary>
    [HttpPost("api/v1/admin/merchant-fiscal-profiles/{storeId:guid}/approve")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(MerchantFiscalProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MerchantFiscalProfileResponse>> Approve(
        Guid storeId, [FromBody] ApproveMerchantFiscalProfileRequest request, CancellationToken cancellationToken) =>
        ReviewAsync(storeId, request.Revision, approve: true, null, cancellationToken);

    /// <summary>Recusa o cadastro com motivo (administração); a loja corrige e envia de novo.</summary>
    [HttpPost("api/v1/admin/merchant-fiscal-profiles/{storeId:guid}/reject")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(MerchantFiscalProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MerchantFiscalProfileResponse>> Reject(
        Guid storeId, [FromBody] RejectMerchantFiscalProfileRequest request, CancellationToken cancellationToken) =>
        ReviewAsync(storeId, request.Revision, approve: false, request.Reason, cancellationToken);

    private async Task<ActionResult<MerchantFiscalProfileResponse>> ReviewAsync(
        Guid storeId, int revision, bool approve, string? reason, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _service.ReviewAsync(userId.Value, storeId, revision, approve, reason, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    private static bool TryParse<T>(string? value, out T parsed) where T : struct, Enum =>
        Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(parsed) && !int.TryParse(value, out _);

    private ActionResult Failure(CommunityError error, string? message) => error switch
    {
        CommunityError.NotFound => NotFound(new { error = message }),
        // 403 e não 401: o app trata 401 como sessão expirada.
        CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = message }),
        CommunityError.Conflict => Conflict(new { error = message }),
        _ => BadRequest(new { error = message })
    };

    private static MerchantFiscalStatusResponse ToResponse(MerchantFiscalStatus s) => new(
        s.StoreId, s.TerritoryId, s.Required, s.CanSell, s.DefaultMunicipalityIbge, s.Profile is null ? null : ToResponse(s.Profile));

    private static MerchantFiscalProfileResponse ToResponse(MerchantFiscalProfile p) => new(
        p.TaxIdType.ToString(), p.TaxId, p.LegalName, p.MunicipalityIbge, p.TaxRegime.ToString(), p.Cnae,
        p.KycStatus.ToString(), p.ReviewNote, p.SubmittedAtUtc, p.ReviewedAtUtc, p.Revision);
}
