using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Arah.Domain.Wallets;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Caixa comum (AC-F22-6 a AC-F22-8) num Postgres de verdade: nem a carteira nem a caixa ficam negativas.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresCommunityFundTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Guid _territoryId = Guid.NewGuid();
    private readonly Guid _curator = Guid.NewGuid();

    /// <summary>Uma pessoa com 100 de saldo.</summary>
    private async Task<Guid> ArrangeMemberAsync()
    {
        PostgresDatabase.SkipIfMissing();
        var id = Guid.NewGuid();
        await using var context = PostgresDatabase.CreateSharedContext();
        context.Users.Add(new UserRecord
        {
            Id = id,
            DisplayName = "Pessoa Teste",
            AuthProvider = "teste",
            ExternalId = id.ToString(),
            IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var credit = new CommunityLedgerEntry(Guid.NewGuid(), _territoryId, id, 100, LedgerEntryKind.Credit, Guid.NewGuid(), _curator, "Mutirão", null, DateTime.UtcNow);
        await new PostgresCommunityWalletRepository(context).TryCreditAsync(credit, 1_000, DateTime.UtcNow.AddDays(-1), Ct);
        return id;
    }

    private async Task<WalletWriteOutcome> ContributeAsync(Guid userId, long amount, string? key = null)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return (await new PostgresCommunityWalletRepository(context)
            .TryContributeAsync(CommunityFund.Contribution(_territoryId, userId, amount, key, DateTime.UtcNow), Ct)).Outcome;
    }

    private CommunityLedgerEntry Allocation(Guid toUserId, long amount) =>
        CommunityFund.Allocation(_territoryId, toUserId, _curator, amount, "Conserto do telhado", null, DateTime.UtcNow);

    private async Task<WalletWriteOutcome> AllocateAsync(Guid toUserId, long amount)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return (await new PostgresCommunityWalletRepository(context).TryAllocateAsync(Allocation(toUserId, amount), Ct)).Outcome;
    }

    private async Task<(long Wallet, long Fund, long Exists)> BalancesAsync(Guid userId)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        var ledger = new PostgresCommunityWalletRepository(context);
        return (await ledger.GetBalanceAsync(_territoryId, userId, Ct), await ledger.GetFundBalanceAsync(_territoryId, Ct),
            (await ledger.GetSupplyAsync(_territoryId, DateTime.UtcNow.AddDays(-1), Ct)).InCirculation);
    }

    [SkippableFact]
    public async Task ContributingTwiceAtOnce_DoesNotSpendTheSameBalance()
    {
        var member = await ArrangeMemberAsync();

        var outcomes = await Task.WhenAll(ContributeAsync(member, 70), ContributeAsync(member, 70));

        Assert.Single(outcomes, WalletWriteOutcome.Done);
        Assert.Single(outcomes, WalletWriteOutcome.InsufficientBalance);
        Assert.Equal((30, 70, 100), await BalancesAsync(member));
    }

    [SkippableFact]
    public async Task UsingTheFundTwiceAtOnce_StopsAtWhatItHas_AndEverythingIsListed()
    {
        var (giver, supported, other) = (await ArrangeMemberAsync(), await ArrangeMemberAsync(), await ArrangeMemberAsync());
        Assert.Equal(WalletWriteOutcome.Done, await ContributeAsync(giver, 50, "k1"));
        Assert.Equal(WalletWriteOutcome.Duplicate, await ContributeAsync(giver, 50, "k1"));

        var outcomes = await Task.WhenAll(AllocateAsync(supported, 40), AllocateAsync(other, 40));

        Assert.Single(outcomes, WalletWriteOutcome.Done);
        Assert.Single(outcomes, WalletWriteOutcome.InsufficientBalance);
        Assert.Equal((50, 10, 300), await BalancesAsync(giver));
        await using var context = PostgresDatabase.CreateSharedContext();
        var entries = await new PostgresCommunityWalletRepository(context).ListFundEntriesAsync(_territoryId, 0, 10, Ct);
        Assert.Equal(new long[] { -40, 50 }, entries.Select(CommunityFund.ChangeOf));
    }

    [SkippableFact]
    public async Task WhenTheCommitReplyIsLost_TheSupportCountsOnce_AndAsDone()
    {
        var member = await ArrangeMemberAsync();
        await ContributeAsync(member, 50);
        await using var context = PostgresDatabase.CreateSharedContext(new PostgresDatabase.CommitReplyLostOnce());

        var write = await new PostgresCommunityWalletRepository(context).TryAllocateAsync(Allocation(member, 20), Ct);

        Assert.Equal(WalletWriteOutcome.Done, write.Outcome);
        Assert.Equal((70, 30, 100), await BalancesAsync(member));
    }
}
