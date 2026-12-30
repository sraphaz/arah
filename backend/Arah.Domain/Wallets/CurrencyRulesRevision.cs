using System.Globalization;

namespace Arah.Domain.Wallets;

/// <summary>As regras da moeda que a curadoria ajusta.</summary>
public enum CurrencyRule
{
    CurrencyName = 1,
    CurrencySymbol = 2,
    MonthlyCreditCap = 3,
    MaxTransfer = 4,
    MaxCredit = 5,
    TransferPresets = 6,
    CreditPresets = 7
}

/// <summary>Uma regra que mudou. Os atalhos vêm separados por vírgula.</summary>
public sealed record CurrencyRuleChange(CurrencyRule Rule, string From, string To);

/// <summary>Um ajuste da moeda do território: o que mudou, quem mudou e quando (FASE22). Só acrescenta.</summary>
public sealed record CurrencyRulesRevision(
    Guid Id,
    Guid TerritoryId,
    Guid ChangedByUserId,
    DateTime ChangedAtUtc,
    IReadOnlyList<CurrencyRuleChange> Changes)
{
    /// <summary>A diferença entre o que valia e o que passa a valer. Null se nada mudou.</summary>
    public static CurrencyRulesRevision? Between(CommunityWalletSettings before, CommunityWalletSettings after)
    {
        if (after.UpdatedByUserId is not { } changedBy)
            throw new ArgumentException("A revision needs who changed the rules.", nameof(after));

        var values = RulesOf(before).Zip(RulesOf(after), (b, a) => new CurrencyRuleChange(b.Rule, b.Value, a.Value));
        var changes = values.Where(c => c.From != c.To).ToList();
        return changes.Count == 0 ? null : new CurrencyRulesRevision(Guid.NewGuid(), after.TerritoryId, changedBy, after.UpdatedAtUtc, changes);
    }

    private static IEnumerable<(CurrencyRule Rule, string Value)> RulesOf(CommunityWalletSettings s)
    {
        yield return (CurrencyRule.CurrencyName, s.CurrencyName);
        yield return (CurrencyRule.CurrencySymbol, s.CurrencySymbol);
        yield return (CurrencyRule.MonthlyCreditCap, Text(s.MonthlyCreditCap));
        yield return (CurrencyRule.MaxTransfer, Text(s.MaxTransfer));
        yield return (CurrencyRule.MaxCredit, Text(s.MaxCredit));
        yield return (CurrencyRule.TransferPresets, string.Join(',', s.TransferPresets.Select(Text)));
        yield return (CurrencyRule.CreditPresets, string.Join(',', s.CreditPresets.Select(Text)));
    }

    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);
}
