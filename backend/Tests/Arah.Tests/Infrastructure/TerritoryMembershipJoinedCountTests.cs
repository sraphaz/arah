using Arah.Domain.Membership;
using Arah.Infrastructure.Shared.InMemory;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Quem entrou no território num período (métrica "novos membros").
/// </summary>
public sealed class TerritoryMembershipJoinedCountTests
{
    [Fact]
    public async Task CountJoinedAsync_CountsOnlyThisTerritoryInsideThePeriod()
    {
        var store = new InMemorySharedStore();
        var repo = new InMemoryTerritoryMembershipRepository(store);
        var territory = Guid.NewGuid();
        var other = Guid.NewGuid();
        var now = DateTime.UtcNow;

        TerritoryMembership Joined(Guid t, DateTime at, MembershipRole role = MembershipRole.Visitor) =>
            new(Guid.NewGuid(), Guid.NewGuid(), t, role, ResidencyVerification.None, null, null, at);

        await repo.AddAsync(Joined(territory, now.AddDays(-2)), CancellationToken.None);
        await repo.AddAsync(Joined(territory, now.AddDays(-29), MembershipRole.Resident), CancellationToken.None);
        await repo.AddAsync(Joined(territory, now.AddDays(-40)), CancellationToken.None);
        await repo.AddAsync(Joined(other, now.AddDays(-1)), CancellationToken.None);

        var count = await repo.CountJoinedAsync(territory, now.AddDays(-30), now, CancellationToken.None);

        Assert.Equal(2, count);
    }
}
