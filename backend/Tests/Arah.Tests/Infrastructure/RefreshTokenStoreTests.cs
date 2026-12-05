using Arah.Application.Interfaces;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Postgres;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Contrato das sessões (refresh tokens): uso único, validade e encerramento de todas as sessões da pessoa.
/// Roda em memória sempre e no Postgres quando <c>ARAH_TEST_POSTGRES</c> traz uma connection string (com a migração aplicada).
/// </summary>
public sealed class RefreshTokenStoreTests
{
    public static IEnumerable<object[]> Stores()
    {
        yield return new object[] { "memory" };
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ARAH_TEST_POSTGRES")))
        {
            yield return new object[] { "postgres" };
        }
    }

    private static IRefreshTokenStore Create(string kind, TimeSpan? validity = null)
    {
        var options = Options.Create(new RefreshTokenOptions { RefreshTokenValidity = validity ?? TimeSpan.FromDays(7) });
        return kind == "postgres"
            ? new PostgresRefreshTokenStore(Environment.GetEnvironmentVariable("ARAH_TEST_POSTGRES")!, options)
            : new InMemoryRefreshTokenStore(options);
    }

    [Theory]
    [MemberData(nameof(Stores))]
    public async Task ATokenWorksOnce(string kind)
    {
        var store = Create(kind);
        var user = Guid.NewGuid();
        var (token, _) = store.Issue(user);

        Assert.Equal(user, await store.ConsumeAsync(token));
        Assert.Null(await store.ConsumeAsync(token));
        Assert.Null(await store.ConsumeAsync("unknown"));
        Assert.Null(await store.ConsumeAsync(""));
    }

    [Theory]
    [MemberData(nameof(Stores))]
    public async Task RevokeAll_EndsEverySessionOfThatPersonOnly(string kind)
    {
        var store = Create(kind);
        var ana = Guid.NewGuid();
        var bia = Guid.NewGuid();
        var (phone, _) = store.Issue(ana);
        var (laptop, _) = store.Issue(ana);
        var (other, _) = store.Issue(bia);

        store.RevokeAll(ana);

        Assert.Null(await store.ConsumeAsync(phone));
        Assert.Null(await store.ConsumeAsync(laptop));
        Assert.Equal(bia, await store.ConsumeAsync(other));
    }

    [Theory]
    [MemberData(nameof(Stores))]
    public async Task AnExpiredTokenIsRefused(string kind)
    {
        var store = Create(kind, TimeSpan.FromMilliseconds(-1));
        var (token, _) = store.Issue(Guid.NewGuid());

        Assert.Null(await store.ConsumeAsync(token));
    }
}
