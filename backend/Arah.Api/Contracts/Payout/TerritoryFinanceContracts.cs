namespace Arah.Api.Contracts.Payout;

/// <summary>Resumo financeiro do território no período (vendas pagas, taxa, divisão e saldo da plataforma).</summary>
public sealed record TerritoryFinanceOverviewResponse(
    Guid TerritoryId,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int Days,
    string Currency,
    int SalesCount,
    decimal GrossAmount,
    decimal FeeAmount,
    IReadOnlyList<TerritoryFinanceLineResponse> Lines,
    TerritoryFinanceBalanceResponse? Balance,
    bool CanManageTeam);

public sealed record TerritoryFinanceLineResponse(string Recipient, decimal Amount);

public sealed record TerritoryFinanceBalanceResponse(long RevenueCents, long ExpensesCents, long NetCents, string Currency);

/// <summary>Quem faz a gestão financeira do território.</summary>
public sealed record TerritoryFinanceTeamResponse(
    IReadOnlyList<FinanceManagerResponse> Managers,
    int MaxManagers,
    bool CanManageTeam,
    bool CanViewFinance);

public sealed record FinanceManagerResponse(Guid UserId, string DisplayName, DateTime SinceUtc, bool IsMe);

public sealed record FinanceCandidateResponse(Guid UserId, string DisplayName);

public sealed record AppointFinanceManagerRequest(Guid UserId);
