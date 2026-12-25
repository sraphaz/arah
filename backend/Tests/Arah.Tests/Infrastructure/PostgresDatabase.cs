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
/// Banco dos testes que precisam de um Postgres de verdade. Eles rodam quando <c>ARAH_TEST_POSTGRES</c> traz uma
/// connection string (no CI, o passo "Testes com Postgres"); as migrações são aplicadas uma vez, antes do primeiro.
/// </summary>
[CollectionDefinition(PostgresDatabase.Collection)]
public sealed class PostgresDatabase : ICollectionFixture<PostgresDatabase.Migrated>
{
    public const string Collection = "Postgres";

    public static readonly string? ConnectionString = Environment.GetEnvironmentVariable("ARAH_TEST_POSTGRES");

    public sealed class Migrated : IAsyncLifetime
    {
        public async Task InitializeAsync()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return;
            await using var context = CreateArahContext();
            await context.Database.MigrateAsync();
        }

        public Task DisposeAsync() => Task.CompletedTask;
    }

    /// <summary>
    /// O banco grava, mas a confirmação se perde uma vez: a estratégia de repetição tenta de novo. O que vier em
    /// <paramref name="meanwhile"/> acontece entre uma tentativa e outra.
    /// </summary>
    public sealed class CommitReplyLostOnce(Func<Task>? meanwhile = null) : DbTransactionInterceptor
    {
        public int Commits { get; private set; }

        public override async Task TransactionCommittedAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            if (++Commits > 1) return;
            if (meanwhile is not null) await meanwhile();
            throw new TimeoutException("resposta perdida");
        }
    }

    public static void SkipIfMissing() => Skip.If(string.IsNullOrWhiteSpace(ConnectionString), "Sem ARAH_TEST_POSTGRES.");

    // Com repetição, como na API: transação aberta fora da estratégia seria recusada.
    public static SharedDbContext CreateSharedContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<SharedDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure())
            .AddInterceptors(interceptors)
            .Options);

    public static ArahDbContext CreateArahContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<ArahDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure())
            .AddInterceptors(interceptors)
            .Options);

    /// <summary>Um pedido aberto com duas ofertas de R$ 40, "hoje".</summary>
    public static async Task<(Demand Demand, DemandOffer Offer, DemandOffer Other)> AddDemandWithTwoOffersAsync()
    {
        SkipIfMissing();
        var now = DateTime.UtcNow;
        await using var context = CreateSharedContext();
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
        return (demand, offer, other);
    }
}
