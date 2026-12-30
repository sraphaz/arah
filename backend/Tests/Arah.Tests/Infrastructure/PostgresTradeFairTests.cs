using Arah.Domain.Events;
using Arah.Domain.Membership;
using Arah.Modules.Events.Infrastructure.Postgres;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Feira de trocas (AC-F20-8 e AC-F20-9) num Postgres de verdade: o que fica gravado e a busca das próximas.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresTradeFairTests
{
    private static EventsDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<EventsDbContext>().UseNpgsql(PostgresDatabase.ConnectionString).Options);

    private static TerritoryEvent Event(Guid territoryId, double startsInHours, DateTime? endsAt = null, EventKind kind = EventKind.TradeFair)
    {
        var now = DateTime.UtcNow;
        return new TerritoryEvent(Guid.NewGuid(), territoryId, "Feira de trocas", null, now.AddHours(startsInHours), endsAt,
            -23.7, -45.6, null, Guid.NewGuid(), MembershipRole.Resident, EventStatus.Scheduled, now, now, kind);
    }

    [SkippableFact]
    public async Task UpcomingFairs_CountTheOneHappeningNow()
    {
        PostgresDatabase.SkipIfMissing();
        var territoryId = Guid.NewGuid();
        var happening = Event(territoryId, -1, DateTime.UtcNow.AddHours(2));
        var next = Event(territoryId, 24);
        await using (var context = CreateContext())
        {
            var repository = new PostgresTerritoryEventRepository(context);
            foreach (var evt in new[] { next, happening, Event(territoryId, -3), Event(territoryId, 24, kind: EventKind.General) })
            {
                await repository.AddAsync(evt, CancellationToken.None);
            }

            await context.SaveChangesAsync();
        }

        await using var reading = CreateContext();
        var fairs = await new PostgresTerritoryEventRepository(reading)
            .ListUpcomingByKindAsync(territoryId, EventKind.TradeFair, DateTime.UtcNow, 10, CancellationToken.None);

        Assert.Equal(new[] { happening.Id, next.Id }, fairs.Select(f => f.Id));
        Assert.All(fairs, f => Assert.Equal(EventKind.TradeFair, f.Kind));
    }

    [SkippableFact]
    public async Task Bringing_IsSaved_Changed_AndErasedWithTheAccount()
    {
        PostgresDatabase.SkipIfMissing();
        var (eventId, ana, bia, now) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        async Task SaveAsync(Guid userId, string? bringing)
        {
            await using var context = CreateContext();
            await new PostgresEventParticipationRepository(context).UpsertAsync(
                new EventParticipation(eventId, userId, EventParticipationStatus.Confirmed, now, now, bringing), CancellationToken.None);
            await context.SaveChangesAsync();
        }

        await SaveAsync(ana, "Livros");
        await SaveAsync(ana, "Mudas de pitanga");
        await SaveAsync(bia, "Mel");

        await using var reading = CreateContext();
        var repository = new PostgresEventParticipationRepository(reading);
        Assert.Equal("Mudas de pitanga", (await repository.GetAsync(eventId, ana, CancellationToken.None))!.Bringing);

        await repository.ClearBringingByUserAsync(ana, CancellationToken.None);

        var left = await repository.ListByEventIdAsync(eventId, null, CancellationToken.None);
        Assert.Equal(new[] { (ana, (string?)null), (bia, "Mel") }.OrderBy(p => p.Item1), left.Select(p => (p.UserId, p.Bringing)).OrderBy(p => p.UserId));
    }

    [SkippableFact]
    public async Task ChangingOnlyTheStatus_KeepsTheTextAnotherRequestJustSaved()
    {
        PostgresDatabase.SkipIfMissing();
        var (eventId, ana, now) = (Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        async Task SaveAsync(EventParticipation participation, bool bringingChanged)
        {
            await using var context = CreateContext();
            await new PostgresEventParticipationRepository(context).UpsertAsync(participation, CancellationToken.None, bringingChanged);
            await context.SaveChangesAsync();
        }

        await SaveAsync(new EventParticipation(eventId, ana, EventParticipationStatus.Interested, now, now, "Livros"), true);

        // O pedido de status já leu "Livros" (no mesmo contexto em que vai gravar) quando o texto novo entra.
        await using var slow = CreateContext();
        var repository = new PostgresEventParticipationRepository(slow);
        var read = (await repository.GetAsync(eventId, ana, CancellationToken.None))!;
        read.UpdateStatus(EventParticipationStatus.Confirmed, now);
        await repository.UpsertAsync(read, CancellationToken.None, bringingChanged: false);
        await SaveAsync(new EventParticipation(eventId, ana, EventParticipationStatus.Interested, now, now, "Mudas"), true);
        await slow.SaveChangesAsync();

        await using var reading = CreateContext();
        var saved = (await new PostgresEventParticipationRepository(reading).GetAsync(eventId, ana, CancellationToken.None))!;
        Assert.Equal((EventParticipationStatus.Confirmed, "Mudas"), (saved.Status, saved.Bringing));
    }
}
