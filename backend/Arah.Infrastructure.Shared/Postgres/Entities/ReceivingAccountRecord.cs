using Arah.Domain.Financial;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Conta de recebimento, "Receber pelo Arah" (tabela receiving_accounts, FASE7).</summary>
public sealed class ReceivingAccountRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string HolderName { get; set; } = string.Empty;
    public ReceivingDocumentType DocumentType { get; set; }
    public string Document { get; set; } = string.Empty;
    public PixKeyType PixKeyType { get; set; }
    public string PixKey { get; set; } = string.Empty;
    public ReceivingAccountStatus Status { get; set; }
    public string? ProviderAccountId { get; set; }
    public string? StatusReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
