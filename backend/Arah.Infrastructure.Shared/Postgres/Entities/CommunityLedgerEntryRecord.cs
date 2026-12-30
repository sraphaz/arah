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

/// <summary>Ajustes da moeda por território (tabela community_wallet_settings).</summary>
public sealed class CommunityWalletSettingsRecord
{
    public Guid TerritoryId { get; set; }
    public string CurrencyName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;
    public long MonthlyCreditCap { get; set; }
    public long MaxTransfer { get; set; }
    public long MaxCredit { get; set; }

    /// <summary>Atalhos separados por vírgula ("20,50,80").</summary>
    public string TransferPresets { get; set; } = string.Empty;
    public string CreditPresets { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }
}

/// <summary>O que mudou nos ajustes da moeda (tabela community_wallet_settings_revisions). Só acrescenta.</summary>
public sealed class CommunityWalletSettingsRevisionRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid ChangedByUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; }

    /// <summary>Lista de { Rule, From, To }.</summary>
    public string ChangesJson { get; set; } = "[]";
}
