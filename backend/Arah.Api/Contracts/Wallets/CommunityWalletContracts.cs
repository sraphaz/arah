namespace Arah.Api.Contracts.Wallets;

/// <summary>Nome e símbolo da moeda do território.</summary>
public sealed record CurrencyResponse(string Name, string Symbol);

/// <summary>A carteira da pessoa no território e o que existe de Aratá ali.</summary>
public sealed record CommunityWalletResponse(
    Guid TerritoryId,
    CurrencyResponse Currency,
    long Balance,
    long InCirculation,
    long CreditedThisMonth,
    long MonthlyCreditCap,
    bool CanCredit,
    bool TopUpAvailable,
    WalletLimitsResponse Limits);

/// <summary>Limites e atalhos de valor que valem no território (ajustáveis pela curadoria).</summary>
public sealed record WalletLimitsResponse(
    long MaxTransfer,
    long MaxCredit,
    IReadOnlyList<long> TransferPresets,
    IReadOnlyList<long> CreditPresets);

/// <summary>Os ajustes da moeda do território; <c>customized</c> falso quando valem os padrões do deploy.</summary>
public sealed record WalletSettingsResponse(
    Guid TerritoryId,
    CurrencyResponse Currency,
    long MonthlyCreditCap,
    WalletLimitsResponse Limits,
    bool Customized,
    DateTime? UpdatedAtUtc);

/// <summary>O que a curadoria muda na moeda do território.</summary>
public sealed record UpdateWalletSettingsRequest(
    string? CurrencyName,
    string? CurrencySymbol,
    long MonthlyCreditCap,
    long MaxTransfer,
    long MaxCredit,
    IReadOnlyList<long>? TransferPresets,
    IReadOnlyList<long>? CreditPresets);

/// <summary>
/// Uma regra que mudou: <c>rule</c> é CurrencyName, CurrencySymbol, MonthlyCreditCap, MaxTransfer, MaxCredit,
/// TransferPresets ou CreditPresets (atalhos separados por vírgula).
/// </summary>
public sealed record CurrencyRuleChangeResponse(string Rule, string From, string To);

/// <summary>Um ajuste das regras da moeda: o que mudou, quem mudou e quando.</summary>
public sealed record CurrencyRulesRevisionResponse(
    Guid Id,
    string? CuratorName,
    DateTime ChangedAtUtc,
    IReadOnlyList<CurrencyRuleChangeResponse> Changes);

public sealed record ListCurrencyRulesHistoryResponse(IReadOnlyList<CurrencyRulesRevisionResponse> Items, bool HasMore);

/// <summary>
/// Um lançamento: <c>kind</c> Transfer, Credit, Reversal, FundContribution ou FundAllocation; <c>amount</c> positivo entra, negativo sai;
/// <c>counterparty</c> é quem estava do outro lado (num crédito, quem deu).
/// </summary>
public sealed record WalletEntryResponse(
    Guid Id,
    string Kind,
    long Amount,
    Guid? CounterpartyUserId,
    string? CounterpartyName,
    string? Note,
    DateTime CreatedAtUtc);

public sealed record ListWalletEntriesResponse(IReadOnlyList<WalletEntryResponse> Items, bool HasMore);

/// <summary>Crédito comunitário na lista pública.</summary>
public sealed record WalletCreditResponse(
    Guid Id,
    long Amount,
    Guid RecipientUserId,
    string RecipientName,
    Guid CuratorUserId,
    string CuratorName,
    string Reason,
    DateTime CreatedAtUtc);

public sealed record ListWalletCreditsResponse(IReadOnlyList<WalletCreditResponse> Items, bool HasMore);

public sealed record WalletRecipientResponse(Guid UserId, string DisplayName, bool IsResident);

/// <summary>Envio de Aratá. <c>idempotencyKey</c>: o app gera uma por envio; repetir não envia de novo.</summary>
public sealed record TransferRequest(Guid TerritoryId, Guid ToUserId, long Amount, string? Note, string? IdempotencyKey);

/// <summary>Crédito comunitário (curadoria), com motivo.</summary>
public sealed record CreditRequest(Guid TerritoryId, Guid ToUserId, long Amount, string Reason, string? IdempotencyKey);

/// <summary>Caixa comum do território. <c>canAllocate</c>: a pessoa é da curadoria e pode usar.</summary>
public sealed record CommunityFundResponse(
    Guid TerritoryId,
    CurrencyResponse Currency,
    long Balance,
    bool CanAllocate,
    long MaxContribution);

/// <summary>
/// Um movimento da caixa comum: <c>amount</c> positivo entrou, negativo saiu. Nas entradas os nomes vêm
/// vazios (quem contribuiu não aparece); <c>mine</c> diz se foi a própria pessoa que pôs ou recebeu.
/// </summary>
public sealed record FundEntryResponse(
    Guid Id,
    long Amount,
    bool Mine,
    string? RecipientName,
    string? CuratorName,
    string? Purpose,
    DateTime CreatedAtUtc);

public sealed record ListFundEntriesResponse(IReadOnlyList<FundEntryResponse> Items, bool HasMore);

/// <summary>Pôr na caixa comum. <c>idempotencyKey</c>: repetir não põe de novo.</summary>
public sealed record FundContributionRequest(Guid TerritoryId, long Amount, string? IdempotencyKey);

/// <summary>Usar a caixa comum para apoiar um membro (curadoria), dizendo para quê.</summary>
public sealed record FundAllocationRequest(Guid TerritoryId, Guid ToUserId, long Amount, string? Purpose, string? IdempotencyKey);
