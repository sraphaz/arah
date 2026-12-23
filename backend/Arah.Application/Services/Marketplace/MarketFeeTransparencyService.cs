using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Taxa de um tipo de item no território, como o vendedor e o comprador a leem.</summary>
/// <remarks>
/// Percent em pontos percentuais (8 = 8%): a taxa total percentual; FixedAmount por unidade, na moeda, com a precisão
/// gravada (o checkout multiplica pela quantidade). No modelo de duas camadas, TerritoryPercent é a camada do
/// território (nula quando ela é fixa) e PlatformPercent a da plataforma.
/// </remarks>
public sealed record MarketFeeEntry(
    ItemType ItemType,
    PlatformFeeMode Mode,
    decimal? Percent,
    decimal? FixedAmount,
    string? Currency,
    decimal? TerritoryPercent = null,
    decimal? PlatformPercent = null);

/// <summary>Como a taxa se divide entre implementador local, fundo do território e plataforma.</summary>
public sealed record MarketFeeSplit(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>Camadas da taxa (FASE66), em pontos percentuais sobre a venda.</summary>
/// <remarks>TerritoryPercent é nula quando a camada do território de produtos é um valor fixo por unidade.</remarks>
public sealed record MarketFeeLayersView(
    decimal PlatformPercent,
    decimal? TerritoryPercent,
    decimal TerritoryMaxPercent,
    decimal PartnerShareOfTerritoryPercent,
    DateTimeOffset? LastChangedAtUtc,
    decimal? ScheduledPlatformPercent,
    DateTimeOffset? ScheduledPlatformFromUtc);

/// <summary>Taxas públicas do Mercado num território. Split só para o modelo antigo; Layers no de duas camadas.</summary>
public sealed record MarketFeeOverview(IReadOnlyList<MarketFeeEntry> Fees, MarketFeeSplit? Split, MarketFeeLayersView? Layers = null);

/// <summary>
/// Transparência da cobrança do Mercado: quanto a Arah fica de cada venda confirmada e para onde vai.
/// Vender não exige assinatura; a taxa é descontada no repasse. Qualquer pessoa pode consultar.
/// </summary>
public sealed class MarketFeeTransparencyService
{
    private readonly PlatformFeeService _fees;
    private readonly IFeeSplitRuleRepository _splitRules;
    private readonly MarketFeeLayers? _layers;

    public MarketFeeTransparencyService(PlatformFeeService fees, IFeeSplitRuleRepository splitRules, MarketFeeLayers? layers = null)
    {
        _fees = fees;
        _splitRules = splitRules;
        _layers = layers;
    }

    public async Task<MarketFeeOverview> GetAsync(Guid territoryId, DateTimeOffset atUtc, CancellationToken cancellationToken)
    {
        var configs = await _fees.ListActiveAsync(territoryId, cancellationToken);
        if (_layers is not null && await _layers.PlatformRateAtAsync(atUtc, cancellationToken) is { } platformRate)
        {
            return await LayeredAsync(configs, platformRate, cancellationToken);
        }

        var fees = configs
            .Where(c => c.IsActive)
            .OrderBy(c => c.ItemType)
            .Select(ToEntry)
            .ToList();

        var rule = await _splitRules.GetActiveAsync(territoryId, TransactionQuoteService.DefaultRevenueType, atUtc, cancellationToken);
        var split = rule is null
            ? null
            : new MarketFeeSplit(rule.ImplementerSharePercent, rule.TerritoryFundSharePercent, rule.PlatformSharePercent);

        return new MarketFeeOverview(fees, split);
    }

    /// <summary>
    /// Duas camadas: produto e serviço sempre aparecem (sem configuração, o padrão do território); a taxa total
    /// percentual é plataforma + território.
    /// </summary>
    private async Task<MarketFeeOverview> LayeredAsync(
        IReadOnlyList<PlatformFeeConfig> configs,
        PlatformLayerRate platformRate,
        CancellationToken cancellationToken)
    {
        var layers = _layers!;
        var platform = platformRate.Percent;
        var active = configs.Where(c => c.IsActive).ToList();
        var entries = new List<MarketFeeEntry>();
        foreach (var type in new[] { ItemType.Product, ItemType.Service })
        {
            var config = active.FirstOrDefault(c => c.ItemType == type);
            if (config is { FeeMode: PlatformFeeMode.Fixed })
            {
                entries.Add(new MarketFeeEntry(type, PlatformFeeMode.Fixed, null, config.FeeValue, config.Currency, null, platform));
                continue;
            }

            var territory = layers.TerritoryPercentFor(config);
            entries.Add(new MarketFeeEntry(type, PlatformFeeMode.Percentage, platform + territory, null, config?.Currency ?? "BRL", territory, platform));
        }

        var productConfig = active.FirstOrDefault(c => c.ItemType == ItemType.Product);
        var lastChange = active.Count == 0 ? (DateTimeOffset?)null : active.Max(c => new DateTimeOffset(DateTime.SpecifyKind(c.UpdatedAtUtc, DateTimeKind.Utc)));
        var platformSince = platformRate.EffectiveFromUtc == DateTimeOffset.MinValue ? (DateTimeOffset?)null : platformRate.EffectiveFromUtc;
        if (platformSince is { } since && (lastChange is null || since > lastChange))
        {
            lastChange = since;
        }

        var scheduled = await layers.ScheduledAsync(cancellationToken);
        return new MarketFeeOverview(entries, null, new MarketFeeLayersView(
            platform,
            productConfig is { FeeMode: PlatformFeeMode.Fixed } ? null : layers.TerritoryPercentFor(productConfig),
            layers.Options.TerritoryMaxPercent,
            layers.Options.PartnerShareOfTerritoryPercent,
            lastChange,
            scheduled?.Percent,
            scheduled?.EffectiveFromUtc));
    }

    private static MarketFeeEntry ToEntry(PlatformFeeConfig config) => config.FeeMode switch
    {
        // FeeValue em fração (0,08 = 8%); exposto em pontos percentuais.
        PlatformFeeMode.Percentage => new MarketFeeEntry(
            config.ItemType, config.FeeMode, config.FeeValue * 100m, null, config.Currency),
        _ => new MarketFeeEntry(config.ItemType, config.FeeMode, null, config.FeeValue, config.Currency)
    };
}
