using System.Data.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.GroupBuys;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Fechar uma compra que se repete (AC-F17-9 e AC-F17-10) num Postgres de verdade.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresGroupBuyRepositoryTests
{
    /// <summary>Uma compra semanal aberta, com quem organizou já dentro.</summary>
    private static async Task<GroupBuy> ArrangeAsync()
    {
        PostgresDatabase.SkipIfMissing();
        var now = DateTime.UtcNow;
        var organizer = Guid.NewGuid();
        await using var context = PostgresDatabase.CreateSharedContext();
        context.Users.Add(new UserRecord
        {
            Id = organizer,
            DisplayName = "Pessoa Teste",
            AuthProvider = "teste",
            ExternalId = organizer.ToString(),
            IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
            CreatedAtUtc = now
        });
        await context.SaveChangesAsync();

        var groupBuy = new GroupBuy(Guid.NewGuid(), Guid.NewGuid(), organizer, "Cesta de hortaliças", "", "cestas", 30,
            new[] { new GroupBuyTier(10, 4_000) }, now.AddDays(5), GroupBuyStatus.Open, now, now, GroupBuyRecurrence.Weekly,
            storeItemId: Guid.NewGuid());
        var repository = new PostgresGroupBuyRepository(context);
        await repository.AddAsync(groupBuy, CancellationToken.None);
        await context.SaveChangesAsync();
        Assert.True(await repository.TryUpsertParticipantAsync(new GroupBuyParticipant(groupBuy.Id, organizer, 2, now, now), now, CancellationToken.None));
        return groupBuy;
    }

    private static async Task<GroupBuyClosing> CloseAsync(GroupBuy groupBuy, OutboxMessage? notice = null)
    {
        var now = DateTime.UtcNow;
        await using var context = PostgresDatabase.CreateSharedContext();
        return await new PostgresGroupBuyRepository(context).TryCloseAsync(
            groupBuy.Id, GroupBuyStatus.Confirmed, requireParticipants: true, now,
            (current, participants) => new GroupBuyClosingEffects(notice, current.NextRound(Guid.NewGuid(), now, participants)),
            CancellationToken.None);
    }

    private static async Task<List<GroupBuyRecord>> RoundsAsync(GroupBuy groupBuy)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return await context.GroupBuys.AsNoTracking()
            .Where(g => g.TerritoryId == groupBuy.TerritoryId)
            .OrderBy(g => g.DeadlineUtc)
            .ToListAsync();
    }

    [SkippableFact]
    public async Task ClosingTwiceAtOnce_OpensOneNextRound()
    {
        var groupBuy = await ArrangeAsync();

        var closings = await Task.WhenAll(CloseAsync(groupBuy), CloseAsync(groupBuy));

        Assert.Single(closings, c => c.Outcome == GroupBuyCloseOutcome.Closed);
        var rounds = await RoundsAsync(groupBuy);
        Assert.Equal(2, rounds.Count);
        Assert.Equal((GroupBuyStatus.Confirmed, rounds[1].Id), (rounds[0].Status, rounds[0].NextRoundId));
        Assert.Equal((GroupBuyStatus.Open, GroupBuyRecurrence.Weekly), (rounds[1].Status, rounds[1].Recurrence));
        Assert.Equal(rounds[0].DeadlineUtc.AddDays(7), rounds[1].DeadlineUtc);
        Assert.Equal(rounds[0].TiersJson, rounds[1].TiersJson);
        Assert.Equal((groupBuy.StoreItemId, groupBuy.StoreItemId), (rounds[0].StoreItemId, rounds[1].StoreItemId));
    }

    [SkippableFact]
    public async Task StoppingTheRecurrence_JustBeforeClosing_Counts()
    {
        var groupBuy = await ArrangeAsync();

        await using var context = PostgresDatabase.CreateSharedContext();
        Assert.True(await new PostgresGroupBuyRepository(context)
            .TrySetRecurrenceAsync(groupBuy.Id, GroupBuyRecurrence.None, DateTime.UtcNow, CancellationToken.None));

        var closing = await CloseAsync(groupBuy);

        Assert.Equal(GroupBuyCloseOutcome.Closed, closing.Outcome);
        Assert.Null(Assert.Single(await RoundsAsync(groupBuy)).NextRoundId);
        await using var after = PostgresDatabase.CreateSharedContext();
        Assert.False(await new PostgresGroupBuyRepository(after)
            .TrySetRecurrenceAsync(groupBuy.Id, GroupBuyRecurrence.Weekly, DateTime.UtcNow, CancellationToken.None));
    }

    // AC-F17-13 e AC-F17-14
    [SkippableFact]
    public async Task VotesAreKept_WhenTheQuantityChanges_AndDecideTheNextRound()
    {
        var groupBuy = await ArrangeAsync();
        var now = DateTime.UtcNow;
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresGroupBuyRepository(context);
        var organizer = groupBuy.OrganizerUserId;
        string[] options = { "Pão", "Mel", "Ovos" };
        Assert.True(await repository.TrySetNextItemOptionsAsync(groupBuy.Id, options, now, CancellationToken.None));
        Assert.True(await repository.TrySetNextItemVotesAsync(groupBuy.Id, organizer, options, new[] { "Pão", "Ovos" }, now, CancellationToken.None));
        // A lista mudou depois que a pessoa a viu: o voto anterior fica.
        Assert.False(await repository.TrySetNextItemVotesAsync(groupBuy.Id, organizer, new[] { "Pão", "Queijo" }, new[] { "Queijo" }, now, CancellationToken.None));
        Assert.False(await repository.TrySetNextItemVotesAsync(groupBuy.Id, Guid.NewGuid(), options, new[] { "Mel" }, now, CancellationToken.None));
        Assert.True(await repository.TryUpsertParticipantAsync(new GroupBuyParticipant(groupBuy.Id, organizer, 5, now, now), now, CancellationToken.None));

        Assert.Equal(new[] { "Pão", "Ovos" }, (await repository.GetParticipantAsync(groupBuy.Id, organizer, CancellationToken.None))!.NextItemVotes);
        Assert.Equal(GroupBuyCloseOutcome.Closed, (await CloseAsync(groupBuy)).Outcome);

        var closed = await repository.GetByIdAsync(groupBuy.Id, CancellationToken.None);
        var next = await repository.GetByIdAsync(closed!.NextRoundId!.Value, CancellationToken.None);
        Assert.Equal(new[] { "Pão", "Ovos" }, next!.Items);
        Assert.Equal(new[] { "Pão", "Mel", "Ovos" }, next.NextItemOptions);
        Assert.False(await repository.TrySetNextItemVotesAsync(groupBuy.Id, organizer, options, new[] { "Mel" }, now, CancellationToken.None));
        Assert.False(await repository.TrySetNextItemOptionsAsync(groupBuy.Id, Array.Empty<string>(), now, CancellationToken.None));

        // Ao excluir a conta, o voto sai também da rodada fechada; a quantidade fica no histórico.
        await repository.ClearNextItemVotesAsync(organizer, CancellationToken.None);
        var kept = await repository.GetParticipantAsync(groupBuy.Id, organizer, CancellationToken.None);
        Assert.Equal(5, kept!.Quantity);
        Assert.Empty(kept.NextItemVotes);
    }

    // AC-F17-16 e AC-F17-17
    [SkippableFact]
    public async Task Pickup_GoesToTheNextRound_ChangesAfterClosing_AndLeavesWithTheAccount()
    {
        var groupBuy = await ArrangeAsync();
        var now = DateTime.UtcNow;
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresGroupBuyRepository(context);
        Assert.True((await repository.TrySetPickupAsync(groupBuy.Id, "Praça, sábado às 9h", now, (_, _) => null, CancellationToken.None)).Saved);
        Assert.Equal(GroupBuyCloseOutcome.Closed, (await CloseAsync(groupBuy)).Outcome);
        var notice = new OutboxMessage(Guid.NewGuid(), "teste", "{}", now);
        Assert.True((await repository.TrySetPickupAsync(groupBuy.Id, "Escola", now, (_, _) => notice, CancellationToken.None)).Saved);
        Assert.True(await context.OutboxMessages.AsNoTracking().AnyAsync(m => m.Id == notice.Id));
        // O outbox recusa o id repetido: sem o aviso, a retirada também não muda.
        await Assert.ThrowsAnyAsync<DbException>(() =>
            repository.TrySetPickupAsync(groupBuy.Id, "Outro lugar", now, (_, _) => notice, CancellationToken.None));
        Assert.Equal(new[] { "Escola", "Praça, sábado às 9h" }, (await RoundsAsync(groupBuy)).Select(r => r.Pickup));

        await repository.ClearPickupsByOrganizerAsync(groupBuy.OrganizerUserId, CancellationToken.None);
        Assert.All(await RoundsAsync(groupBuy), r => Assert.Null(r.Pickup));

        var cancelled = await ArrangeAsync();
        await repository.TryCloseAsync(cancelled.Id, GroupBuyStatus.Cancelled, requireParticipants: false, now,
            (_, _) => new GroupBuyClosingEffects(null), CancellationToken.None);
        Assert.False((await repository.TrySetPickupAsync(cancelled.Id, "Praça", now, (_, _) => null, CancellationToken.None)).Saved);
    }

    [SkippableFact]
    public async Task WithoutRecurrence_OptionsCanOnlyBeCleared()
    {
        var groupBuy = await ArrangeAsync();
        await using var context = PostgresDatabase.CreateSharedContext();
        var repository = new PostgresGroupBuyRepository(context);
        Assert.True(await repository.TrySetRecurrenceAsync(groupBuy.Id, GroupBuyRecurrence.None, DateTime.UtcNow, CancellationToken.None));

        Assert.False(await repository.TrySetNextItemOptionsAsync(groupBuy.Id, new[] { "Pão", "Mel" }, DateTime.UtcNow, CancellationToken.None));
        Assert.True(await repository.TrySetNextItemOptionsAsync(groupBuy.Id, Array.Empty<string>(), DateTime.UtcNow, CancellationToken.None));
    }

    [SkippableFact]
    public async Task ClosingTheNextRoundAndTheNotice_AreSavedTogether_OrNotAtAll()
    {
        var (saved, refused) = (await ArrangeAsync(), await ArrangeAsync());
        var notice = new OutboxMessage(Guid.NewGuid(), "teste", "{}", DateTime.UtcNow);

        Assert.Equal(GroupBuyCloseOutcome.Closed, (await CloseAsync(saved, notice)).Outcome);
        // O mesmo aviso de novo: o outbox recusa o id repetido, depois de a próxima rodada já ter sido gravada.
        await Assert.ThrowsAnyAsync<DbException>(() => CloseAsync(refused, notice));

        await using var context = PostgresDatabase.CreateSharedContext();
        Assert.True(await context.OutboxMessages.AnyAsync(m => m.Id == notice.Id));
        Assert.Equal(2, (await RoundsAsync(saved)).Count);
        var untouched = Assert.Single(await RoundsAsync(refused));
        Assert.Equal((GroupBuyStatus.Open, (Guid?)null), (untouched.Status, untouched.NextRoundId));
    }
}
