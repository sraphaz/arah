namespace Arah.Infrastructure.Postgres.Entities;

/// <summary>Cadastro fiscal da loja (tabela merchant_fiscal_profiles).</summary>
public sealed class MerchantFiscalProfileRecord
{
    public Guid StoreId { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid OwnerUserId { get; set; }
    public int TaxIdType { get; set; }
    public string TaxId { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string MunicipalityIbge { get; set; } = string.Empty;
    public int TaxRegime { get; set; }
    public string? Cnae { get; set; }
    public int KycStatus { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public int Revision { get; set; }
}
