namespace Arah.Api.Contracts.Fiscal;

/// <summary>
/// Cadastro fiscal da loja. <c>taxIdType</c>: Cpf | Cnpj. <c>taxRegime</c>: PessoaFisica | Mei |
/// SimplesNacional | LucroPresumido | LucroReal. <c>kycStatus</c>: Pending | Approved | Rejected.
/// </summary>
public sealed record MerchantFiscalProfileResponse(
    string TaxIdType,
    string TaxId,
    string LegalName,
    string MunicipalityIbge,
    string TaxRegime,
    string? Cnae,
    string KycStatus,
    string? ReviewNote,
    DateTime SubmittedAtUtc,
    DateTime? ReviewedAtUtc,
    int Revision);

/// <summary>
/// Situação fiscal da loja: <c>required</c> quando o território tem pacote fiscal com KYC ativo;
/// <c>canSell</c> falso enquanto o cadastro não for aprovado (só nesse caso).
/// </summary>
public sealed record MerchantFiscalStatusResponse(
    Guid StoreId,
    Guid TerritoryId,
    bool Required,
    bool CanSell,
    string? DefaultMunicipalityIbge,
    MerchantFiscalProfileResponse? Profile);

/// <summary>O que a loja envia. <c>municipalityIbge</c> vazio usa o município do pacote fiscal do território.</summary>
public sealed record SubmitMerchantFiscalProfileRequest(
    string? TaxIdType,
    string? TaxId,
    string? LegalName,
    string? MunicipalityIbge,
    string? TaxRegime,
    string? Cnae);

/// <summary>Um cadastro na fila da conferência.</summary>
public sealed record MerchantFiscalReviewItemResponse(
    Guid StoreId,
    Guid TerritoryId,
    Guid OwnerUserId,
    string StoreName,
    MerchantFiscalProfileResponse Profile);

/// <summary>A versão conferida (<c>profile.revision</c> da fila): se a loja reenviou, a decisão dá 409.</summary>
public sealed record ApproveMerchantFiscalProfileRequest(int Revision);

public sealed record RejectMerchantFiscalProfileRequest(string? Reason, int Revision);
