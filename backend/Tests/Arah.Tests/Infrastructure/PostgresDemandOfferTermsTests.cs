using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Infrastructure.Postgres;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Dias e horários das ofertas de serviço (AC-F65-6) num Postgres de verdade.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresDemandOfferTermsTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly WeeklySlot Monday = new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 30));

    private readonly (Guid Demand, Guid Owner) _offer = (Guid.NewGuid(), Guid.NewGuid());

    private static PostgresDemandOfferTermsStore Store()
    {
        PostgresDatabase.SkipIfMissing();
        return new PostgresDemandOfferTermsStore(PostgresDatabase.ConnectionString!);
    }

    private async Task<DemandOfferTerms> ReadAsync(PostgresDemandOfferTermsStore store) =>
        (await store.GetManyAsync([_offer.Demand], Ct))[_offer.Demand];

    [SkippableFact]
    public async Task ChangingTheSlots_KeepsModeAndConditions_AndAnEmptyWeekRemovesThem()
    {
        var store = Store();
        await store.UpsertAsync(new DemandOfferTerms(_offer.Demand, _offer.Owner, OfferMode.Donate, "Traga o violão", Now, []), Ct);

        await store.SetWeeklySlotsAsync(_offer.Demand, _offer.Owner, [Monday], Now, Ct);
        var changed = await ReadAsync(store);
        await store.SetWeeklySlotsAsync(_offer.Demand, _offer.Owner, [], Now, Ct);
        var cleared = await ReadAsync(store);

        Assert.Equal((OfferMode.Donate, "Traga o violão"), (changed.Mode, changed.Conditions));
        Assert.Equal(Monday, Assert.Single(changed.WeeklySlots));
        Assert.Empty(cleared.WeeklySlots);
    }

    [SkippableFact]
    public async Task OfferWithoutTerms_GetsTheSlotsAsASale()
    {
        var store = Store();

        await store.SetWeeklySlotsAsync(_offer.Demand, _offer.Owner, [Monday], Now, Ct);

        var mine = Assert.Single(await store.ListByOwnerAsync(_offer.Owner, Ct));
        Assert.Equal((OfferMode.Sell, null), (mine.Mode, mine.Conditions));
        Assert.Equal(Monday, Assert.Single(mine.WeeklySlots));
    }
}
