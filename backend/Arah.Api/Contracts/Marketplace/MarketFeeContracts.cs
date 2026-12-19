namespace Arah.Api.Contracts.Marketplace;

/// <summary>Taxa de um tipo de item: PERCENTAGE (percent, em pontos percentuais) ou FIXED (fixedAmount por unidade, na moeda, sem arredondar).</summary>
public sealed record MarketFeeEntryResponse(string ItemType, string Mode, decimal? Percent, decimal? FixedAmount, string? Currency);

/// <summary>Divisão da taxa em pontos percentuais (soma 100).</summary>
public sealed record MarketFeeSplitResponse(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>
/// Taxas públicas do Mercado no território. Vender não exige assinatura: a taxa só vale para venda confirmada
/// pelo app e é descontada no repasse; venda combinada e paga por fora não tem taxa.
/// </summary>
/// <param name="MinPlatformPercent">Piso da parte da plataforma quando a curadoria muda a divisão.</param>
/// <param name="CanEdit">Quem pede pode mudar a taxa e a divisão (curadoria eleita ou administração).</param>
public sealed record MarketFeesResponse(
    IReadOnlyList<MarketFeeEntryResponse> Fees,
    MarketFeeSplitResponse? Split,
    bool SubscriptionRequired,
    decimal MinPlatformPercent = 20m,
    bool CanEdit = false);

/// <summary>Nova divisão da taxa (pontos percentuais, soma 100). Vale a partir de agora; nunca retroage.</summary>
public sealed record UpdateMarketFeeSplitRequest(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>Taxa percentual por tipo de item (pontos percentuais, 0 a 50). Nulo mantém o tipo como está.</summary>
public sealed record UpdateMarketFeeRatesRequest(decimal? ProductPercent, decimal? ServicePercent);
