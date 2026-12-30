using Arah.Domain.Wallets;
using Arah.Infrastructure.Shared.Postgres;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Histórico das regras da moeda (AC-F22-11) num Postgres de verdade.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresCurrencyRulesTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Guid _territoryId = Guid.NewGuid();
    private readonly Guid _curator = Guid.NewGuid();

    private CommunityWalletSettings Rules(long monthlyCap, string name = "Concha", DateTime? askedAt = null) => new(
        _territoryId, name, "Ç", monthlyCap, 100, 50, new long[] { 10, 20 }, Array.Empty<long>(), askedAt ?? DateTime.UtcNow, _curator);

    private async Task SaveAsync(CommunityWalletSettings rules)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        await new PostgresCommunityWalletRepository(context).SaveAsync(rules, Rules(1_000), Ct);
    }

    private async Task<(CommunityWalletSettings? Current, IReadOnlyList<CurrencyRulesRevision> History)> ReadAsync()
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresCommunityWalletRepository(context);
        return (await repository.GetAsync(_territoryId, Ct), await repository.ListRevisionsAsync(_territoryId, 0, 10, Ct));
    }

    [SkippableFact]
    public async Task EachChange_IsKeptWithTheRules()
    {
        PostgresDatabase.SkipIfMissing();

        await SaveAsync(Rules(1_500));
        await SaveAsync(Rules(1_500));
        await SaveAsync(Rules(1_500, "Búzio"));

        var (current, history) = await ReadAsync();
        Assert.Equal("Búzio", current!.CurrencyName);
        Assert.Equal(1_500, current.MonthlyCreditCap);
        Assert.Equal(new long[] { 10, 20 }, current.TransferPresets);
        Assert.Equal(2, history.Count);
        Assert.Equal(new CurrencyRuleChange(CurrencyRule.CurrencyName, "Concha", "Búzio"), Assert.Single(history[0].Changes));
        Assert.Equal(new CurrencyRuleChange(CurrencyRule.MonthlyCreditCap, "1000", "1500"), Assert.Single(history[1].Changes));
        Assert.Equal(_curator, history[1].ChangedByUserId);
    }

    [SkippableFact]
    public async Task TheHistory_FollowsTheOrderTheyWereSaved_NotAsked()
    {
        PostgresDatabase.SkipIfMissing();

        await SaveAsync(Rules(2_000));
        await SaveAsync(Rules(3_000, askedAt: DateTime.UtcNow.AddMinutes(-1)));

        var (current, history) = await ReadAsync();
        Assert.Equal(3_000, current!.MonthlyCreditCap);
        Assert.Equal(new[] { "3000", "2000" }, history.Select(r => Assert.Single(r.Changes).To));
    }

    [SkippableFact]
    public async Task WhenTheCommitReplyIsLost_ANewerChangeStays()
    {
        PostgresDatabase.SkipIfMissing();
        var lostReply = new PostgresDatabase.CommitReplyLostOnce(meanwhile: () => SaveAsync(Rules(3_000)));
        await using (var context = PostgresDatabase.CreateSharedContext(lostReply))
        {
            await new PostgresCommunityWalletRepository(context).SaveAsync(Rules(2_000), Rules(1_000), Ct);
        }

        var (current, history) = await ReadAsync();
        Assert.Equal(3_000, current!.MonthlyCreditCap);
        Assert.Equal(new[] { "3000", "2000" }, history.Select(r => Assert.Single(r.Changes).To));
    }

    [SkippableFact]
    public async Task TwoChangesAtOnce_FollowOneAnother()
    {
        PostgresDatabase.SkipIfMissing();

        await Task.WhenAll(SaveAsync(Rules(2_000)), SaveAsync(Rules(3_000)));

        var (current, history) = await ReadAsync();
        var changes = history.Select(r => Assert.Single(r.Changes)).ToList();
        var first = Assert.Single(changes, c => c.From == "1000");
        var second = Assert.Single(changes, c => c.From != "1000");
        Assert.Equal(first.To, second.From);
        Assert.Equal(second.To, current!.MonthlyCreditCap.ToString());
    }
}
