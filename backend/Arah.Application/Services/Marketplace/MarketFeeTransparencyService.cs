using Arah.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;

namespace Arah.Application.Services;

/// <summary>Taxa de um tipo de item no território, como o vendedor e o comprador a leem.</summary>
public sealed record MarketFeeEntry(ItemType ItemType, PlatformFeeMode Mode, decimal? Percent, long? FixedAmountInCents, string? Currency);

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
            config.ItemType, config.FeeMode, Math.Round(config.FeeValue * 100m, 2, MidpointRounding.ToEven), null, config.Currency),
        _ => new MarketFeeEntry(
            config.ItemType, config.FeeMode, null, (long)Math.Round(config.FeeValue * 100m, 0, MidpointRounding.ToEven), config.Currency)
    };
}
