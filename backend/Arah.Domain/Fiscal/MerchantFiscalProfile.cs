using Arah.Domain.Financial;

namespace Arah.Domain.Fiscal;

/// <summary>Documento fiscal de quem vende.</summary>
public enum MerchantTaxIdType
{
    Cpf = 1,
    Cnpj = 2
}

/// <summary>Regime tributário declarado pela loja.</summary>
public enum MerchantTaxRegime
{
    /// <summary>Pessoa física vendendo com CPF (sem empresa).</summary>
    PessoaFisica = 1,
    Mei = 2,
    SimplesNacional = 3,
    LucroPresumido = 4,
    LucroReal = 5
}

/// <summary>Situação do cadastro fiscal (KYC comercial).</summary>
public enum MerchantKycStatus
{
    /// <summary>Enviado, esperando a conferência.</summary>
    Pending = 1,
    Approved = 2,

    /// <summary>Recusado; o motivo vem em <see cref="MerchantFiscalProfile.ReviewNote"/>. A loja corrige e envia de novo.</summary>
    Rejected = 3
}

/// <summary>
/// Cadastro fiscal da loja (FASE62.a): CPF ou CNPJ, nome ou razão social, município do ISS, regime e
/// CNAE. Com o pacote fiscal do Brasil ativo no território, a loja só publica e vende depois que este
/// cadastro é aprovado. Um por loja; fica fora da entidade Store e do Territory.
/// </summary>
public sealed class MerchantFiscalProfile
{
    public const int MaxLegalName = 150;
    public const int MaxReviewNote = 300;

    public MerchantFiscalProfile(
        Guid storeId,
        Guid territoryId,
        Guid ownerUserId,
        MerchantTaxIdType taxIdType,
        string taxId,
        string legalName,
        string municipalityIbge,
        MerchantTaxRegime taxRegime,
        string? cnae,
        MerchantKycStatus kycStatus,
        string? reviewNote,
        DateTime submittedAtUtc,
        DateTime? reviewedAtUtc,
        Guid? reviewedByUserId,
        int revision = 1)
    {
        if (storeId == Guid.Empty) throw new ArgumentException("Store is required.", nameof(storeId));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (ownerUserId == Guid.Empty) throw new ArgumentException("Owner is required.", nameof(ownerUserId));
        if (!Enum.IsDefined(kycStatus)) throw new ArgumentException("Invalid status.", nameof(kycStatus));

        StoreId = storeId;
        TerritoryId = territoryId;
        OwnerUserId = ownerUserId;
        (TaxIdType, TaxId, LegalName, MunicipalityIbge, TaxRegime, Cnae) =
            Validate(taxIdType, taxId, legalName, municipalityIbge, taxRegime, cnae);
        KycStatus = kycStatus;
        ReviewNote = Note(reviewNote);
        SubmittedAtUtc = submittedAtUtc;
        ReviewedAtUtc = reviewedAtUtc;
        ReviewedByUserId = reviewedByUserId;
        Revision = Math.Max(1, revision);
    }

    public Guid StoreId { get; }

    /// <summary>
    /// Versão dos dados enviados: sobe a cada reenvio. A conferência decide sobre uma versão; se a loja
    /// reenviou no meio, a decisão é recusada (não se aprova o que ninguém conferiu).
    /// </summary>
    public int Revision { get; private set; }
    public Guid TerritoryId { get; }
    public Guid OwnerUserId { get; }
    public MerchantTaxIdType TaxIdType { get; private set; }

    /// <summary>Só dígitos (CPF com 11, CNPJ com 14), com os dígitos verificadores conferidos.</summary>
    public string TaxId { get; private set; }
    public string LegalName { get; private set; }

    /// <summary>Código IBGE do município do ISS (7 dígitos).</summary>
    public string MunicipalityIbge { get; private set; }
    public MerchantTaxRegime TaxRegime { get; private set; }

    /// <summary>CNAE principal (7 dígitos), opcional.</summary>
    public string? Cnae { get; private set; }
    public MerchantKycStatus KycStatus { get; private set; }
    public string? ReviewNote { get; private set; }
    public DateTime SubmittedAtUtc { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }

    public bool IsApproved => KycStatus == MerchantKycStatus.Approved;

    /// <summary>A loja manda (ou corrige) os dados: volta para a conferência.</summary>
    public void Resubmit(
        MerchantTaxIdType taxIdType,
        string taxId,
        string legalName,
        string municipalityIbge,
        MerchantTaxRegime taxRegime,
        string? cnae,
        DateTime nowUtc)
    {
        (TaxIdType, TaxId, LegalName, MunicipalityIbge, TaxRegime, Cnae) =
            Validate(taxIdType, taxId, legalName, municipalityIbge, taxRegime, cnae);
        KycStatus = MerchantKycStatus.Pending;
        ReviewNote = null;
        Revision++;
        SubmittedAtUtc = nowUtc;
        ReviewedAtUtc = null;
        ReviewedByUserId = null;
    }

    public void Approve(Guid reviewerUserId, DateTime nowUtc)
    {
        KycStatus = MerchantKycStatus.Approved;
        ReviewNote = null;
        ReviewedAtUtc = nowUtc;
        ReviewedByUserId = reviewerUserId;
    }

    public void Reject(Guid reviewerUserId, string reason, DateTime nowUtc)
    {
        var note = Note(reason);
        if (note is null || note.Length < 3) throw new ArgumentException("A reason is required.", nameof(reason));
        KycStatus = MerchantKycStatus.Rejected;
        ReviewNote = note;
        ReviewedAtUtc = nowUtc;
        ReviewedByUserId = reviewerUserId;
    }

    /// <summary>Documento com o meio escondido (para quem confere ver sem expor tudo, e para logs).</summary>
    public string MaskedTaxId => TaxIdType == MerchantTaxIdType.Cpf
        ? $"***.{TaxId.Substring(3, 3)}.{TaxId.Substring(6, 3)}-**"
        : $"{TaxId[..2]}.***.***/{TaxId.Substring(8, 4)}-**";

    private static (MerchantTaxIdType, string, string, string, MerchantTaxRegime, string?) Validate(
        MerchantTaxIdType taxIdType,
        string taxId,
        string legalName,
        string municipalityIbge,
        MerchantTaxRegime taxRegime,
        string? cnae)
    {
        if (!Enum.IsDefined(taxIdType)) throw new ArgumentException("Invalid document type.", nameof(taxIdType));
        if (!Enum.IsDefined(taxRegime)) throw new ArgumentException("Invalid tax regime.", nameof(taxRegime));

        var digits = BrazilianDocument.Digits(taxId);
        var valid = taxIdType == MerchantTaxIdType.Cpf ? BrazilianDocument.IsValidCpf(digits) : BrazilianDocument.IsValidCnpj(digits);
        if (!valid) throw new ArgumentException(taxIdType == MerchantTaxIdType.Cpf ? "Invalid CPF." : "Invalid CNPJ.", nameof(taxId));

        // Quem vende com CPF é pessoa física; MEI e empresas têm CNPJ.
        if (taxIdType == MerchantTaxIdType.Cpf && taxRegime != MerchantTaxRegime.PessoaFisica)
            throw new ArgumentException("A CPF sells as an individual (PessoaFisica); MEI and companies use a CNPJ.", nameof(taxRegime));
        if (taxIdType == MerchantTaxIdType.Cnpj && taxRegime == MerchantTaxRegime.PessoaFisica)
            throw new ArgumentException("A CNPJ needs a company regime (MEI, Simples Nacional, Lucro Presumido or Lucro Real).", nameof(taxRegime));

        var name = string.Join(' ', (legalName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (name.Length is < 2 or > MaxLegalName)
            throw new ArgumentException($"Legal name must have 2 to {MaxLegalName} characters.", nameof(legalName));

        var ibge = BrazilianDocument.Digits(municipalityIbge);
        if (ibge.Length != 7) throw new ArgumentException("Municipality IBGE code must have 7 digits.", nameof(municipalityIbge));

        string? cnaeDigits = null;
        if (!string.IsNullOrWhiteSpace(cnae))
        {
            cnaeDigits = BrazilianDocument.Digits(cnae);
            if (cnaeDigits.Length != 7) throw new ArgumentException("CNAE must have 7 digits.", nameof(cnae));
        }

        return (taxIdType, digits, name, ibge, taxRegime, cnaeDigits);
    }

    private static string? Note(string? text)
    {
        var note = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (note is { Length: > MaxReviewNote }) note = note[..MaxReviewNote];
        return note;
    }
}
