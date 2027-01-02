using Arah.Application.Common;
using Arah.Domain.Demands;

namespace Arah.Application.Services;

/// <summary>Por que uma troca combina com a minha, da melhor para a mais fraca.</summary>
public enum TradeFit
{
    /// <summary>Dá o que eu quero e quer o que eu dou.</summary>
    Both = 1,

    /// <summary>Dá o que eu quero.</summary>
    GivesWhatIWant = 2,

    /// <summary>Quer o que eu dou.</summary>
    WantsWhatIGive = 3
}

/// <summary>
/// Compara trocas pelas palavras do que cada uma dá (título) e quer (FASE20). Sem nota nem IA: a pessoa vê o motivo
/// e decide.
/// </summary>
public static class TradeMatching
{
    /// <summary>Em trocas, coisas de três letras contam ("mel", "ovo", "pão").</summary>
    private const int MinWordLength = 3;

    /// <summary>Palavras comuns em trocas que não dizem o que é a coisa.</summary>
    private static readonly HashSet<string> Fillers = new(StringComparer.Ordinal)
    {
        "troca", "troco", "trocar", "algo", "coisa", "qualquer", "outro", "outra", "seu", "sua", "tem", "dou", "mais", "mai", "bom", "boa",
        "novo", "nova", "usado", "usada", "kit", "combinar", "aceito"
    };

    /// <summary>As trocas que combinam com <paramref name="mine"/>, as melhores primeiro e, entre iguais, na ordem recebida.</summary>
    public static IReadOnlyList<(Demand Trade, TradeFit Fit)> Rank(Demand mine, IEnumerable<Demand> others)
    {
        var (give, want) = (Words(mine.Title), Words(mine.Wants));
        return others
            .Select(other => (Trade: other, Fit: FitOf(Words(other.Title).Overlaps(want), Words(other.Wants).Overlaps(give))))
            .Where(m => m.Fit is not null)
            .Select(m => (m.Trade, m.Fit!.Value))
            .OrderBy(m => m.Value)
            .ToList();
    }

    /// <summary>
    /// A oferta atende o pedido (ou a necessidade de um projeto): alguma palavra do que é pedido está no que é oferecido. Palavras curtas ou de
    /// enchimento não contam, para o aviso não virar ruído.
    /// </summary>
    public static bool Answers(string offerTitle, string needTitle) =>
        Words(needTitle, MinNeedWordLength).Overlaps(Words(offerTitle, MinNeedWordLength));

    /// <summary>Em pedidos o aviso vai sozinho para outra pessoa: exige palavra mais específica.</summary>
    private const int MinNeedWordLength = 4;

    private static TradeFit? FitOf(bool givesWhatIWant, bool wantsWhatIGive) => (givesWhatIWant, wantsWhatIGive) switch
    {
        (true, true) => TradeFit.Both,
        (true, false) => TradeFit.GivesWhatIWant,
        (false, true) => TradeFit.WantsWhatIGive,
        _ => null
    };

    private static IReadOnlySet<string> Words(string? text, int minLength = MinWordLength) =>
        TitleKeywords.Of(text ?? string.Empty, minLength).Where(w => !Fillers.Contains(w)).ToHashSet(StringComparer.Ordinal);
}
