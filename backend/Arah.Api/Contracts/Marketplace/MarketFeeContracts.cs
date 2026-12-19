namespace Arah.Api.Contracts.Marketplace;

/// <summary>Taxa de um tipo de item: PERCENTAGE (percent, em pontos percentuais) ou FIXED (fixedAmount por unidade, na moeda, sem arredondar).</summary>
public sealed record MarketFeeEntryResponse(string ItemType, string Mode, decimal? Percent, decimal? FixedAmount, string? Currency);

/// <summary>Divisão da taxa em pontos percentuais (soma 100).</summary>
public sealed record MarketFeeSplitResponse(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>
/// Taxas públicas do Mercado no território. Vender não exige assinatura: a taxa só vale para venda confirmada
/// pelo app e é descontada no repasse; venda combinada e paga por fora não tem taxa.
/// </summary>
public sealed record MarketFeesResponse(
    IReadOnlyList<MarketFeeEntryResponse> Fees,
    MarketFeeSplitResponse? Split,
    bool SubscriptionRequired);
