using System.Data.Common;
using Arah.Domain.Demands;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;
using ArahDbContext = Arah.Infrastructure.Postgres.ArahDbContext;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Escolher uma oferta (FASE19) num Postgres de verdade: pedido e oferta mudam juntos ou não mudam, com
/// recusa, falha no meio, duas escolhas ao mesmo tempo e confirmação perdida.
/// Roda quando <c>ARAH_TEST_POSTGRES</c> traz uma connection string (no CI, o passo "Testes com Postgres");
/// as migrações são aplicadas aqui.
/// </summary>
public sealed class PostgresDemandRepositoryTests : IClassFixture<PostgresDemandRepositoryTests.MigratedDatabase>
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("ARAH_TEST_POSTGRES");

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

    /// <summary>A segunda gravação da escolha (o pedido) falha.</summary>
    private sealed class DemandUpdateFails : DbCommandInterceptor
    {
        public const string Message = "falha provocada pelo teste";

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.StartsWith("UPDATE demands ", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(Message);
            }

            return ValueTask.FromResult(result);
        }
    }

    /// <summary>O banco grava, mas a confirmação se perde uma vez: a estratégia de repetição tenta de novo.</summary>
    private sealed class CommitReplyLostOnce : DbTransactionInterceptor
    {
        public int Commits { get; private set; }

        public override Task TransactionCommittedAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            Commits++;
            return Commits == 1 ? throw new TimeoutException("resposta perdida") : Task.CompletedTask;
        }
    }

    private sealed record Scenario(Guid DemandId, Guid OfferId, Guid CounterId, Guid OtherOfferId);

    private static SharedDbContext CreateContext(params IInterceptor[] interceptors) =>
        // Com repetição, como na API: transação aberta fora da estratégia seria recusada.
        new(new DbContextOptionsBuilder<SharedDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure())
            .AddInterceptors(interceptors)
            .Options);

    private static async Task<bool> SelectAsync(Guid demandId, Guid offerId, Guid? counterId, params IInterceptor[] interceptors)
    {
        await using var context = CreateContext(interceptors);
        return await new PostgresDemandRepository(context)
            .TrySelectOfferAsync(demandId, offerId, counterId, DateTime.UtcNow, CancellationToken.None);
    }

    private static async Task<(Demand Demand, DemandOffer Offer, DemandOffer Other)> ReadAsync(Scenario scenario)
    {
        await using var context = CreateContext();
        var repository = new PostgresDemandRepository(context);
        return ((await repository.GetByIdAsync(scenario.DemandId, CancellationToken.None))!,
            (await repository.GetOfferAsync(scenario.OfferId, CancellationToken.None))!,
            (await repository.GetOfferAsync(scenario.OtherOfferId, CancellationToken.None))!);
    }

    /// <summary>Um pedido aberto com duas ofertas de R$ 40, "hoje"; na primeira, uma contraproposta de R$ 30.</summary>
    private static async Task<Scenario> ArrangeAsync()
    {
        Skip.If(string.IsNullOrWhiteSpace(ConnectionString), "Sem ARAH_TEST_POSTGRES.");
        var now = DateTime.UtcNow;
        await using var context = CreateContext();
        var repository = new PostgresDemandRepository(context);

        UserRecord Person()
        {
            var id = Guid.NewGuid();
            var person = new UserRecord
            {
                Id = id,
                DisplayName = "Pessoa Teste",
                AuthProvider = "teste",
                ExternalId = id.ToString(),
                IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
                CreatedAtUtc = now
            };
            context.Users.Add(person);
            return person;
        }

        var (creator, offerer, otherOfferer) = (Person(), Person(), Person());
        await context.SaveChangesAsync();

        var demand = new Demand(Guid.NewGuid(), Guid.NewGuid(), creator.Id, DemandKind.Service, "Conserto de bicicleta", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, now, now);
        await repository.AddAsync(demand, CancellationToken.None);
        await context.SaveChangesAsync();

        DemandOffer OfferFrom(UserRecord person) => new(
            Guid.NewGuid(), demand.Id, person.Id, "Conserto hoje", 4_000, "hoje", DemandOfferStatus.Pending, now, now);
        var (offer, other) = (OfferFrom(offerer), OfferFrom(otherOfferer));
        Assert.True(await repository.TryAddOfferAsync(offer, CancellationToken.None));
        Assert.True(await repository.TryAddOfferAsync(other, CancellationToken.None));

        var counter = new DemandCounterProposal(Guid.NewGuid(), 3_000, null);
        Assert.True(await repository.TryProposeCounterAsync(offer.Id, counter, now, CancellationToken.None));
        // Uma por vez.
        Assert.False(await repository.TryProposeCounterAsync(
            offer.Id, new DemandCounterProposal(Guid.NewGuid(), 2_000, null), now, CancellationToken.None));
        return new Scenario(demand.Id, offer.Id, counter.Id, other.Id);
    }

    private static void AssertOfferUntouched(Scenario scenario, DemandOffer offer)
    {
        Assert.Equal((DemandOfferStatus.Pending, 4_000L, "hoje"), (offer.Status, offer.PriceCents!.Value, offer.Availability));
        Assert.Equal((scenario.CounterId, 3_000L), (offer.OpenCounter!.Id, offer.OpenCounter.PriceCents!.Value));
    }

    [SkippableFact]
    public async Task AcceptedCounter_ClosesTheDemand_WithTheNewTerms()
    {
        var scenario = await ArrangeAsync();

        // Uma contraproposta que não é a que espera resposta não fecha nada.
        Assert.False(await SelectAsync(scenario.DemandId, scenario.OfferId, Guid.NewGuid()));
        AssertOfferUntouched(scenario, (await ReadAsync(scenario)).Offer);

        Assert.True(await SelectAsync(scenario.DemandId, scenario.OfferId, scenario.CounterId));

        var (demand, offer, other) = await ReadAsync(scenario);
        Assert.Equal((DemandStatus.Accepted, scenario.OfferId), (demand.Status, demand.AcceptedOfferId!.Value));
        // O "quando" não estava na contraproposta e continua o da oferta.
        Assert.Equal((DemandOfferStatus.Accepted, 3_000L, "hoje"), (offer.Status, offer.PriceCents!.Value, offer.Availability));
        Assert.Equal(DemandOfferStatus.Pending, other.Status);
    }

    [SkippableFact]
    public async Task PlainSelection_KeepsTheOriginalTerms()
    {
        var scenario = await ArrangeAsync();

        Assert.True(await SelectAsync(scenario.DemandId, scenario.OfferId, null));

        var (demand, offer, _) = await ReadAsync(scenario);
        Assert.Equal((DemandStatus.Accepted, scenario.OfferId), (demand.Status, demand.AcceptedOfferId!.Value));
        Assert.Equal((DemandOfferStatus.Accepted, 4_000L), (offer.Status, offer.PriceCents!.Value));
    }

    [SkippableFact]
    public async Task DeclinedCounter_LeavesTheOfferOpen_ForAnother()
    {
        var scenario = await ArrangeAsync();
        await using var context = CreateContext();
        var repository = new PostgresDemandRepository(context);
        var now = DateTime.UtcNow;

        Assert.False(await repository.TryDeclineCounterAsync(scenario.OfferId, Guid.NewGuid(), now, CancellationToken.None));
        Assert.True(await repository.TryDeclineCounterAsync(scenario.OfferId, scenario.CounterId, now, CancellationToken.None));

        var offer = (await ReadAsync(scenario)).Offer;
        Assert.Equal((DemandOfferStatus.Pending, 4_000L), (offer.Status, offer.PriceCents!.Value));
        Assert.Null(offer.OpenCounter);
        Assert.True(await repository.TryProposeCounterAsync(
            scenario.OfferId, new DemandCounterProposal(Guid.NewGuid(), null, "sábado"), now, CancellationToken.None));
    }

    [SkippableFact]
    public async Task ClosedDemand_UndoesTheOfferWrite()
    {
        var scenario = await ArrangeAsync();
        await using (var context = CreateContext())
        {
            Assert.True(await new PostgresDemandRepository(context).TryChangeStatusAsync(
                scenario.DemandId, new[] { DemandStatus.Active }, DemandStatus.Cancelled, null, DateTime.UtcNow, CancellationToken.None));
        }

        Assert.False(await SelectAsync(scenario.DemandId, scenario.OfferId, scenario.CounterId));

        var (demand, offer, _) = await ReadAsync(scenario);
        Assert.Equal((DemandStatus.Cancelled, (Guid?)null), (demand.Status, demand.AcceptedOfferId));
        AssertOfferUntouched(scenario, offer);
    }

    [SkippableFact]
    public async Task FailureBetweenTheTwoWrites_ChangesNothing()
    {
        var scenario = await ArrangeAsync();

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => SelectAsync(scenario.DemandId, scenario.OfferId, scenario.CounterId, new DemandUpdateFails()));

        Assert.Equal(DemandUpdateFails.Message, failure.Message);
        var (demand, offer, _) = await ReadAsync(scenario);
        Assert.Equal((DemandStatus.Active, (Guid?)null), (demand.Status, demand.AcceptedOfferId));
        AssertOfferUntouched(scenario, offer);
    }

    [SkippableFact]
    public async Task TwoSelectionsAtOnce_OnlyOneCloses_AndTheOtherOfferStaysPending()
    {
        var scenario = await ArrangeAsync();

        var results = await Task.WhenAll(
            SelectAsync(scenario.DemandId, scenario.OfferId, scenario.CounterId),
            SelectAsync(scenario.DemandId, scenario.OtherOfferId, null));

        Assert.Single(results, closed => closed);
        var (demand, offer, other) = await ReadAsync(scenario);
        Assert.Equal(DemandStatus.Accepted, demand.Status);
        var (chosen, left) = demand.AcceptedOfferId == offer.Id ? (offer, other) : (other, offer);
        Assert.Equal(demand.AcceptedOfferId, chosen.Id);
        Assert.Equal((DemandOfferStatus.Accepted, DemandOfferStatus.Pending), (chosen.Status, left.Status));
    }

    [SkippableFact]
    public async Task LostCommitReply_IsRecognizedOnRetry_OnlyByWhoCommitted()
    {
        var scenario = await ArrangeAsync();
        var lost = new CommitReplyLostOnce();

        Assert.True(await SelectAsync(scenario.DemandId, scenario.OfferId, scenario.CounterId, lost));

        Assert.Equal(1, lost.Commits);
        var (demand, offer, _) = await ReadAsync(scenario);
        Assert.Equal((DemandStatus.Accepted, scenario.OfferId), (demand.Status, demand.AcceptedOfferId!.Value));
        Assert.Equal((DemandOfferStatus.Accepted, 3_000L), (offer.Status, offer.PriceCents!.Value));
        // Outra chamada para a mesma oferta não fechou nada e não se diz vencedora.
        Assert.False(await SelectAsync(scenario.DemandId, scenario.OfferId, null));
    }
}
