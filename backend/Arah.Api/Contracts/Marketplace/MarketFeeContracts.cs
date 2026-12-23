namespace Arah.Api.Contracts.Marketplace;

/// <summary>Taxa de um tipo de item: PERCENTAGE (percent, em pontos percentuais) ou FIXED (fixedAmount por unidade, na moeda, sem arredondar).</summary>
/// <remarks>No modelo de duas camadas, percent é a taxa total (plataforma + território) e territoryPercent/platformPercent as camadas.</remarks>
public sealed record MarketFeeEntryResponse(
    string ItemType,
    string Mode,
    decimal? Percent,
    decimal? FixedAmount,
    string? Currency,
    decimal? TerritoryPercent = null,
    decimal? PlatformPercent = null);

/// <summary>Divisão da taxa em pontos percentuais (soma 100).</summary>
public sealed record MarketFeeSplitResponse(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>
/// Taxas públicas do Mercado no território. Vender não exige assinatura: a taxa só vale para venda confirmada
/// pelo app e é descontada no repasse; venda combinada e paga por fora não tem taxa.
/// </summary>
/// <param name="MinPlatformPercent">Piso da parte da plataforma quando a curadoria muda a divisão.</param>
/// <param name="CanEdit">Quem pede pode mudar a taxa e a divisão (curadoria eleita ou administração).</param>
/// <param name="PlatformPercent">Camada da plataforma (global; só a administração muda, com aviso de 60 dias).</param>
/// <param name="TerritoryPercent">Camada do território (produtos), 0 a <c>TerritoryMaxPercent</c>; vai ao fundo.</param>
/// <param name="PartnerShareOfTerritoryPercent">Parte da camada do território que vai ao parceiro local que trouxe a loja.</param>
/// <param name="LastChangedAtUtc">Última mudança de qualquer camada.</param>
/// <param name="ScheduledPlatformPercent">Próxima camada da plataforma agendada, se houver, a partir de ScheduledPlatformFromUtc.</param>
public sealed record MarketFeesResponse(
    IReadOnlyList<MarketFeeEntryResponse> Fees,
    MarketFeeSplitResponse? Split,
    bool SubscriptionRequired,
    decimal MinPlatformPercent = 20m,
    bool CanEdit = false,
    decimal? PlatformPercent = null,
    decimal? TerritoryPercent = null,
    decimal? TerritoryMaxPercent = null,
    decimal? PartnerShareOfTerritoryPercent = null,
    DateTimeOffset? LastChangedAtUtc = null,
    decimal? ScheduledPlatformPercent = null,
    DateTimeOffset? ScheduledPlatformFromUtc = null);

/// <summary>Camada da plataforma: em vigor, agendada e histórico (FASE66).</summary>
public sealed record PlatformFeeLayerResponse(
    decimal PlatformPercent,
    DateTimeOffset? EffectiveFromUtc,
    decimal? ScheduledPercent,
    DateTimeOffset? ScheduledFromUtc,
    int NoticeDays);

/// <summary>Agenda uma nova camada da plataforma (só a administração), com pelo menos o aviso mínimo.</summary>
public sealed record SchedulePlatformFeeRequest(decimal Percent, DateTimeOffset EffectiveFromUtc);

/// <summary>Nova divisão da taxa (pontos percentuais, soma 100). Vale a partir de agora; nunca retroage.</summary>
public sealed record UpdateMarketFeeSplitRequest(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>Camada do território por tipo de item (pontos percentuais, 0 a 10). Nulo mantém o tipo como está.</summary>
public sealed record UpdateMarketFeeRatesRequest(decimal? ProductPercent, decimal? ServicePercent);
