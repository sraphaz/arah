using Arah.Domain.Financial;

namespace Arah.Application.Services;

/// <summary>
/// Fonte única da matemática de split (FASE55). Usa banker's rounding e garante
/// reconciliação: a soma das linhas é exatamente igual à taxa (plataforma recebe o resto).
/// </summary>
public static class FeeSplitCalculator
{
    public const string Implementer = "implementer";
    public const string TerritoryFund = "territory_fund";
    public const string Platform = "platform";

    public static IReadOnlyList<FeeSplitLine> Build(decimal feeAmount, FeeSplitRule rule)
    {
        var implementer = RoundBankers(feeAmount * rule.ImplementerSharePercent / 100m);
        var territoryFund = RoundBankers(feeAmount * rule.TerritoryFundSharePercent / 100m);

        // Com a plataforma em zero (ou quase), os dois arredondamentos para cima podem passar da taxa
        // (50/50/0 sobre 0,03 dá 0,02 + 0,02): o centavo a mais sai do fundo e, se preciso, do implementador,
        // para nenhuma linha ficar negativa e a soma continuar igual à taxa.
        var excess = implementer + territoryFund - feeAmount;
        if (excess > 0)
        {
            var fromFund = Math.Min(excess, territoryFund);
            territoryFund -= fromFund;
            implementer -= Math.Min(excess - fromFund, implementer);
        }

        var platform = RoundBankers(feeAmount - implementer - territoryFund);

        return new[]
        {
            new FeeSplitLine(Implementer, implementer),
            new FeeSplitLine(TerritoryFund, territoryFund),
            new FeeSplitLine(Platform, platform),
        };
    }

    /// <summary>
    /// Divisão no modelo de duas camadas (FASE66): a plataforma fica com o percentual dela sobre a venda (nunca mais
    /// que a taxa); o resto da taxa é a camada do território, que vai ao fundo. Sem linha de implementador.
    /// </summary>
    public static IReadOnlyList<FeeSplitLine> BuildLayered(decimal feeAmount, decimal grossAmount, decimal platformPercent)
    {
        var platform = RoundBankers(grossAmount * platformPercent / 100m);
        platform = Math.Max(0m, Math.Min(platform, feeAmount));
        var territoryFund = RoundBankers(feeAmount - platform);

        return new[]
        {
            new FeeSplitLine(TerritoryFund, territoryFund),
            new FeeSplitLine(Platform, platform),
        };
    }

    /// <summary>
    /// Arredonda a soma no centavo uma vez e reparte entre as linhas em centavos (cada uma arredondada, a sobra na
    /// maior), de modo que a soma das linhas seja exatamente o total arredondado.
    /// </summary>
    public static List<decimal> AllocateCents(IReadOnlyList<decimal> lines)
    {
        var result = lines.Select(RoundBankers).ToList();
        if (result.Count == 0)
        {
            return result;
        }

        var diff = RoundBankers(lines.Sum()) - result.Sum();
        if (diff != 0)
        {
            var largest = 0;
            for (var i = 1; i < result.Count; i++)
            {
                if (result[i] > result[largest]) largest = i;
            }

            result[largest] = Math.Max(0m, result[largest] + diff);
        }

        return result;
    }

    /// <summary>Nega cada linha do split (usado no estorno — AC-55-6).</summary>
    public static IReadOnlyList<FeeSplitLine> Reverse(IReadOnlyList<FeeSplitLine> split) =>
        split.Select(l => new FeeSplitLine(l.Recipient, -l.Amount)).ToList();

    public static decimal RoundBankers(decimal value) =>
        Math.Round(value, 2, MidpointRounding.ToEven);
}
