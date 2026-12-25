using Arah.Application.Interfaces;
using Arah.Domain.Stays;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ArahDbContext = Arah.Infrastructure.Postgres.ArahDbContext;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Agenda da hospedagem (AC-F18-11 e AC-F18-12) num Postgres de verdade: bloqueio e reserva nunca ficam com as
/// mesmas noites. Roda quando <c>ARAH_TEST_POSTGRES</c> traz uma connection string (no CI, o passo "Agenda da
/// hospedagem com Postgres"); as migrações são aplicadas aqui.
/// </summary>
public sealed class PostgresStayRepositoryTests : IClassFixture<PostgresStayRepositoryTests.MigratedDatabase>
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("ARAH_TEST_POSTGRES");
    private static readonly DateOnly From = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    public sealed class MigratedDatabase : IAsyncLifetime
    {
        public async Task InitializeAsync()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return;
            await using var context = new ArahDbContext(
                new DbContextOptionsBuilder<ArahDbContext>().UseNpgsql(ConnectionString).Options);
            await context.Database.MigrateAsync();
        }

        public Task DisposeAsync() => Task.CompletedTask;
    }

    private static SharedDbContext CreateContext() =>
        // Com repetição, como na API: transação aberta fora da estratégia seria recusada.
        new(new DbContextOptionsBuilder<SharedDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure())
            .Options);

    /// <summary>Uma hospedagem no ar e uma pessoa que pode se hospedar.</summary>
    private static async Task<(StayListing Listing, Guid GuestId)> ArrangeAsync()
    {
        Skip.If(string.IsNullOrWhiteSpace(ConnectionString), "Sem ARAH_TEST_POSTGRES.");
        var now = DateTime.UtcNow;
        await using var context = CreateContext();

        Guid Person()
        {
            var id = Guid.NewGuid();
            context.Users.Add(new UserRecord
            {
                Id = id,
                DisplayName = "Pessoa Teste",
                AuthProvider = "teste",
                ExternalId = id.ToString(),
                IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
                CreatedAtUtc = now
            });
            return id;
        }

        var (host, guest) = (Person(), Person());
        await context.SaveChangesAsync();
        var listing = new StayListing(Guid.NewGuid(), Guid.NewGuid(), host, "Casa caiçara", "", StayKind.WholeHome, 4, 18_000, 1, "",
            StayListingStatus.Active, now, now, instantBook: true);
        await new PostgresStayRepository(context).AddListingAsync(listing, CancellationToken.None);
        await context.SaveChangesAsync();
        return (listing, guest);
    }

    private static async Task<StayChangeOutcome> BlockAsync(StayListing listing, DateOnly from, DateOnly to)
    {
        await using var context = CreateContext();
        return await new PostgresStayRepository(context)
            .TryBlockAsync(new StayBlock(Guid.NewGuid(), listing.Id, from, to, DateTime.UtcNow), CancellationToken.None);
    }

    private static async Task<StayChangeOutcome> BookAsync(StayListing listing, Guid guestId, DateOnly checkIn, DateOnly checkOut)
    {
        var now = DateTime.UtcNow;
        var request = new StayRequest(Guid.NewGuid(), listing.Id, listing.TerritoryId, listing.HostUserId, guestId, checkIn, checkOut, 1, "",
            listing.NightlyPriceCents, StayRequestStatus.Accepted, now, now);
        await using var context = CreateContext();
        return (await new PostgresStayRepository(context).TryCreateRequestAsync(request, _ => null, CancellationToken.None)).Outcome;
    }

    private static async Task<IReadOnlyList<StayBlock>> BlocksAsync(StayListing listing, DateOnly? fromDate = null)
    {
        await using var context = CreateContext();
        return await new PostgresStayRepository(context).ListBlocksAsync(listing.Id, fromDate, CancellationToken.None);
    }

    [SkippableFact]
    public async Task OverlappingPeriods_BecomeOne_ThatCanBeFreed()
    {
        var (listing, guest) = await ArrangeAsync();
        await BlockAsync(listing, From, From.AddDays(3));
        await BlockAsync(listing, From.AddDays(8), From.AddDays(10));
        // Encostado no último, mas sem cruzar: continua à parte.
        await BlockAsync(listing, From.AddDays(10), From.AddDays(12));

        Assert.Equal(StayChangeOutcome.Done, await BlockAsync(listing, From.AddDays(2), From.AddDays(9)));

        var blocks = await BlocksAsync(listing);
        Assert.Equal(
            new[] { (From, From.AddDays(10)), (From.AddDays(10), From.AddDays(12)) },
            blocks.Select(b => (b.From, b.To)));
        Assert.Equal(blocks[1].Id, Assert.Single(await BlocksAsync(listing, From.AddDays(10))).Id);
        Assert.Equal(StayChangeOutcome.DatesTaken, await BookAsync(listing, guest, From.AddDays(4), From.AddDays(6)));

        await using var context = CreateContext();
        var repository = new PostgresStayRepository(context);
        Assert.Equal(StayChangeOutcome.NotAllowed, await repository.TryUnblockAsync(Guid.NewGuid(), blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.Done, await repository.TryUnblockAsync(listing.Id, blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.NotAllowed, await repository.TryUnblockAsync(listing.Id, blocks[0].Id, CancellationToken.None));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From.AddDays(4), From.AddDays(6)));
    }

    [SkippableFact]
    public async Task AcceptedStay_RefusesTheBlock_AndChangesNothing()
    {
        var (listing, guest) = await ArrangeAsync();
        await BlockAsync(listing, From, From.AddDays(2));
        Assert.Equal(StayChangeOutcome.Done, await BookAsync(listing, guest, From.AddDays(2), From.AddDays(4)));

        Assert.Equal(StayChangeOutcome.DatesTaken, await BlockAsync(listing, From.AddDays(1), From.AddDays(3)));

        var block = Assert.Single(await BlocksAsync(listing));
        Assert.Equal((From, From.AddDays(2)), (block.From, block.To));
    }

    [SkippableFact]
    public async Task BlockAndBookingAtOnce_OnlyOneTakesTheNights()
    {
        var (listing, guest) = await ArrangeAsync();
        for (var round = 0; round < 10; round++)
        {
            var from = From.AddDays(round * 5);

            var outcomes = await Task.WhenAll(
                BlockAsync(listing, from, from.AddDays(3)),
                BookAsync(listing, guest, from.AddDays(1), from.AddDays(4)));

            Assert.Equal(new[] { StayChangeOutcome.Done, StayChangeOutcome.DatesTaken }, outcomes.OrderBy(o => o));
        }
    }
}
