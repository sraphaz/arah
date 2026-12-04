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
/// Um lançamento: <c>kind</c> Transfer, Credit ou Reversal; <c>amount</c> positivo entra, negativo sai;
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
