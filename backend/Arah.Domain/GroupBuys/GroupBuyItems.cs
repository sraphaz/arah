namespace Arah.Domain.GroupBuys;

/// <summary>Um item que pode vir na próxima rodada e quantas pessoas o escolheram.</summary>
public sealed record GroupBuyItemVotes(string Name, int Votes);

/// <summary>
/// Itens de uma compra coletiva e a votação do que vem na próxima rodada: quem organiza lista as
/// opções e cada pessoa que entrou marca as que quer, quantas quiser.
/// </summary>
public static class GroupBuyItems
{
    public const int MinOptions = 2;
    public const int MaxOptions = 10;
    public const int MaxNameLength = 60;

    /// <summary>
    /// As opções sem espaços sobrando. Vazia tira a votação; fora isso, de <see cref="MinOptions"/> a
    /// <see cref="MaxOptions"/> nomes diferentes. Null se não vale.
    /// </summary>
    public static IReadOnlyList<string>? NormalizeOptions(IReadOnlyList<string?> names)
    {
        var clean = names.Select(n => n?.Trim() ?? string.Empty).ToList();
        var valid = clean.Count == 0 ||
                    (clean.Count is >= MinOptions and <= MaxOptions &&
                     clean.All(n => n.Length is >= 1 and <= MaxNameLength) &&
                     clean.Distinct(StringComparer.OrdinalIgnoreCase).Count() == clean.Count);
        return valid ? clean : null;
    }

    /// <summary>As escolhas com o nome como está na lista de opções, sem repetir. Null se alguma não está na lista.</summary>
    public static IReadOnlyList<string>? NormalizeVote(IReadOnlyList<string> options, IReadOnlyList<string?> choices)
    {
        var chosen = choices.Select(c => c?.Trim() ?? string.Empty).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var known = options.Where(chosen.Contains).ToList();
        return known.Count == chosen.Count ? known : null;
    }

    /// <summary>Votos de cada opção, na ordem da lista. Voto em opção que saiu da lista não conta.</summary>
    public static IReadOnlyList<GroupBuyItemVotes> Tally(IReadOnlyList<string> options, IReadOnlyList<GroupBuyParticipant> participants) =>
        options.Select(o => new GroupBuyItemVotes(o, participants.Count(p => Chose(p, o)))).ToList();

    /// <summary>Quantas pessoas votaram em algo que está na lista.</summary>
    public static int CountVoters(IReadOnlyList<string> options, IReadOnlyList<GroupBuyParticipant> participants) =>
        participants.Count(p => options.Any(o => Chose(p, o)));

    /// <summary>
    /// O que vem na próxima rodada: as opções que pelo menos metade de quem votou escolheu ou, se nenhuma
    /// chegou lá, as mais votadas. Vazia se ninguém votou.
    /// </summary>
    public static IReadOnlyList<string> Choose(IReadOnlyList<string> options, IReadOnlyList<GroupBuyParticipant> participants)
    {
        var voters = CountVoters(options, participants);
        if (voters == 0)
        {
            return Array.Empty<string>();
        }

        var tally = Tally(options, participants);
        var most = tally.Max(i => i.Votes);
        var needed = Math.Min(most, (voters + 1) / 2);
        return tally.Where(i => i.Votes >= needed).Select(i => i.Name).ToList();
    }

    private static bool Chose(GroupBuyParticipant participant, string option) =>
        participant.NextItemVotes.Contains(option, StringComparer.OrdinalIgnoreCase);
}
