using Arah.Application.Services;
using Arah.Infrastructure.Shared.InMemory;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Auditoria 08/12, M4: no máximo 3 bairros novos por pessoa em 24 h. Conferir o limite e reservar o bairro
/// é uma operação só: pedidos simultâneos da mesma pessoa não passam juntos do limite.
/// </summary>
public sealed class NeighborhoodQuotaTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheLimit_IsThreePerDay()
    {
        Assert.Equal(3, new TerritoryEntryOptions().MaxNewNeighborhoodsPerUserPerDay);
    }

    [Fact]
    public async Task ConcurrentClaims_FromOnePerson_StopAtTheLimit()
    {
        var repo = new InMemoryTerritoryFoundingRepository(new InMemorySharedStore());
        var person = Guid.NewGuid();
        var parent = Guid.NewGuid();

        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => Task.Run(() =>
            repo.ClaimNeighborhoodWithinQuotaAsync(parent, $"bairro-{i}", Guid.NewGuid(), Now, person, Now.AddDays(-1), 3, CancellationToken.None))));

        Assert.Equal(3, results.Count(r => r is not null));
        Assert.Equal(3, await repo.CountCreatedByAsync(person, Now.AddDays(-1), CancellationToken.None));
    }

    [Fact]
    public async Task OnlyTheLast24Hours_Count()
    {
        var repo = new InMemoryTerritoryFoundingRepository(new InMemorySharedStore());
        var person = Guid.NewGuid();
        var parent = Guid.NewGuid();
        var yesterday = Now.AddHours(-25);
        for (var i = 0; i < 3; i++)
        {
            Assert.NotNull(await repo.ClaimNeighborhoodWithinQuotaAsync(parent, $"antigo-{i}", Guid.NewGuid(), yesterday, person, yesterday.AddDays(-1), 3, CancellationToken.None));
        }

        // Os de ontem já não contam: hoje cabem mais três.
        for (var i = 0; i < 3; i++)
        {
            Assert.NotNull(await repo.ClaimNeighborhoodWithinQuotaAsync(parent, $"novo-{i}", Guid.NewGuid(), Now, person, Now.AddDays(-1), 3, CancellationToken.None));
        }

        Assert.Null(await repo.ClaimNeighborhoodWithinQuotaAsync(parent, "demais", Guid.NewGuid(), Now, person, Now.AddDays(-1), 3, CancellationToken.None));
    }

    [Fact]
    public async Task NeighborhoodAlreadyClaimed_IsReturned_EvenAtTheLimit()
    {
        var repo = new InMemoryTerritoryFoundingRepository(new InMemorySharedStore());
        var parent = Guid.NewGuid();
        var first = Guid.NewGuid();
        await repo.ClaimNeighborhoodWithinQuotaAsync(parent, "centro", first, Now, Guid.NewGuid(), Now.AddDays(-1), 3, CancellationToken.None);

        // Quem está no limite (0 permitidos) ainda entra no bairro que já existe.
        var owner = await repo.ClaimNeighborhoodWithinQuotaAsync(parent, "centro", Guid.NewGuid(), Now, Guid.NewGuid(), Now.AddDays(-1), 0, CancellationToken.None);
        Assert.Equal(first, owner);
    }
}
