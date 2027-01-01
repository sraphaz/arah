using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Infrastructure.Postgres;
using Arah.Infrastructure.Shared.Postgres;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Dias e horários das ofertas de serviço (AC-F65-6) num Postgres de verdade.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresDemandOfferTermsTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly WeeklySlot Monday = new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 30));

    private static async Task<(PostgresDemandOfferTermsStore Store, Guid Offer, Guid Owner)> OpenOfferAsync()
    {
        var (demand, _, _) = await PostgresDatabase.AddDemandWithTwoOffersAsync();
        return (new PostgresDemandOfferTermsStore(PostgresDatabase.ConnectionString!), demand.Id, demand.CreatedByUserId);
    }

    private static async Task CancelAsync(Guid offer)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        Assert.True(await new PostgresDemandRepository(context).TryChangeStatusAsync(
            offer, [DemandStatus.Active], DemandStatus.Cancelled, null, Now, Ct));
    }

    [SkippableFact]
    public async Task ChangingTheSlots_KeepsModeAndConditions_AndAnEmptyWeekRemovesThem()
    {
        var (store, offer, owner) = await OpenOfferAsync();
        await store.UpsertAsync(new DemandOfferTerms(offer, owner, OfferMode.Donate, "Traga o violão", Now, []), Ct);

        Assert.True(await store.TrySetWeeklySlotsAsync(offer, owner, [Monday], Now, Ct));
        var changed = (await store.GetManyAsync([offer], Ct))[offer];
        Assert.True(await store.TrySetWeeklySlotsAsync(offer, owner, [], Now, Ct));
        var cleared = (await store.GetManyAsync([offer], Ct))[offer];

        Assert.Equal((OfferMode.Donate, "Traga o violão"), (changed.Mode, changed.Conditions));
        Assert.Equal(Monday, Assert.Single(changed.WeeklySlots));
        Assert.Empty(cleared.WeeklySlots);
    }

    [SkippableFact]
    public async Task OfferWithoutTerms_GetsTheSlotsAsASale()
    {
        var (store, offer, owner) = await OpenOfferAsync();

        Assert.True(await store.TrySetWeeklySlotsAsync(offer, owner, [Monday], Now, Ct));

        var mine = Assert.Single(await store.ListByOwnerAsync(owner, Ct));
        Assert.Equal((OfferMode.Sell, null), (mine.Mode, mine.Conditions));
        Assert.Equal(Monday, Assert.Single(mine.WeeklySlots));
    }

    [SkippableFact]
    public async Task SlotsArrivingAfterTheAccountIsRetired_LeaveNothingBehind()
    {
        var (store, offer, owner) = await OpenOfferAsync();
        // A exclusão da conta: cancela o que está aberto e depois apaga as condições.
        await CancelAsync(offer);
        await store.DeleteByOwnerAsync(owner, Ct);

        Assert.False(await store.TrySetWeeklySlotsAsync(offer, owner, [Monday], Now, Ct));

        Assert.Empty(await store.ListByOwnerAsync(owner, Ct));
    }
}
