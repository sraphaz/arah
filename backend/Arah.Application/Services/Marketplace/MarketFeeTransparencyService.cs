using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Taxa de um tipo de item no território, como o vendedor e o comprador a leem.</summary>
/// <remarks>Percent em pontos percentuais (8 = 8%); FixedAmount por unidade, na moeda, com a precisão gravada (o checkout multiplica pela quantidade).</remarks>
public sealed record MarketFeeEntry(ItemType ItemType, PlatformFeeMode Mode, decimal? Percent, decimal? FixedAmount, string? Currency);

/// <summary>Como a taxa se divide entre implementador local, fundo do território e plataforma.</summary>
public sealed record MarketFeeSplit(decimal ImplementerPercent, decimal TerritoryFundPercent, decimal PlatformPercent);

/// <summary>Taxas públicas do Mercado num território.</summary>
public sealed record MarketFeeOverview(IReadOnlyList<MarketFeeEntry> Fees, MarketFeeSplit? Split);

/// <summary>
/// Transparência da cobrança do Mercado: quanto a Arah fica de cada venda confirmada e para onde vai.
/// Vender não exige assinatura; a taxa é descontada no repasse. Qualquer pessoa pode consultar.
/// </summary>
public sealed class MarketFeeTransparencyService
{
    private readonly PlatformFeeService _fees;
    private readonly IFeeSplitRuleRepository _splitRules;

    public MarketFeeTransparencyService(PlatformFeeService fees, IFeeSplitRuleRepository splitRules)
    {
        _fees = fees;
        _splitRules = splitRules;
    }

    public async Task<MarketFeeOverview> GetAsync(Guid territoryId, DateTimeOffset atUtc, CancellationToken cancellationToken)
    {
        var configs = await _fees.ListActiveAsync(territoryId, cancellationToken);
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

    private static MarketFeeEntry ToEntry(PlatformFeeConfig config) => config.FeeMode switch
    {
        // FeeValue em fração (0,08 = 8%); exposto em pontos percentuais.
        PlatformFeeMode.Percentage => new MarketFeeEntry(
            config.ItemType, config.FeeMode, config.FeeValue * 100m, null, config.Currency),
        _ => new MarketFeeEntry(config.ItemType, config.FeeMode, null, config.FeeValue, config.Currency)
    };
}
