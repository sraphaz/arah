using Arah.Domain.Wallets;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Lançamento da carteira territorial (tabela community_ledger_entries, FASE22). Só acrescenta.</summary>
public sealed class CommunityLedgerEntryRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid AccountUserId { get; set; }
    public long Amount { get; set; }
    public LedgerEntryKind Kind { get; set; }
    public Guid OperationId { get; set; }
    public Guid? CounterpartyUserId { get; set; }
    public string? Note { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
