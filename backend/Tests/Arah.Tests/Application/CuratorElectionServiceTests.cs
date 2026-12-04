using Arah.Application.Services;
using Arah.Domain.Governance;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Eleição de curadoria: os mais votados (até as vagas, com voto e morando no território) viram
/// curadores; na fundação, a curadoria provisória da fundadora cai se ela não for eleita; sem votos, nada muda.
/// </summary>
public sealed class CuratorElectionServiceTests
{
    private sealed record Fixture(
        CuratorElectionService Service,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemoryTerritoryFoundingRepository Foundings,
        Guid TerritoryId);

    private static Fixture Create(int seats = 2)
    {
        var shared = new InMemorySharedStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var foundings = new InMemoryTerritoryFoundingRepository(shared);
        var service = new CuratorElectionService(memberships, capabilities, foundings,
            new InMemoryAuditLogger(new InMemoryDataStore()), new InMemoryUnitOfWork(),
            new TerritoryFoundingOptions { CuratorSeats = seats });
        return new Fixture(service, memberships, capabilities, foundings, Guid.NewGuid());
    }

    private static async Task<(Guid UserId, Guid MembershipId)> ResidentAsync(Fixture f, MembershipRole role = MembershipRole.Resident)
    {
        var membership = new TerritoryMembership(Guid.NewGuid(), Guid.NewGuid(), f.TerritoryId, role, ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow);
        await f.Memberships.AddAsync(membership, CancellationToken.None);
        return (membership.UserId, membership.Id);
    }

    private static Voting Election(Fixture f, params (string Name, Guid UserId)[] candidates) =>
        new(Guid.NewGuid(), f.TerritoryId, Guid.NewGuid(), VotingType.CuratorElection, "Curadoria 2027", "Quem cuida",
            candidates.Select(c => c.Name).ToList(), VotingVisibility.ResidentsOnly, VotingStatus.Closed, null, null,
            DateTime.UtcNow, DateTime.UtcNow, candidates.Select(c => new VotingCandidate(c.Name, c.UserId, null)).ToList());

    private static async Task<Guid> FoundAsync(Fixture f, (Guid UserId, Guid MembershipId) founder)
    {
        var capabilityId = Guid.NewGuid();
        await f.Capabilities.AddAsync(new MembershipCapability(capabilityId, founder.MembershipId, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, TerritoryFoundingService.FounderCapabilityReason), CancellationToken.None);
        await f.Foundings.TryAddAsync(new TerritoryFounding(f.TerritoryId, founder.UserId, capabilityId, 10,
            DateTime.UtcNow.AddDays(-100), DateTime.UtcNow.AddDays(-10), null), CancellationToken.None);
        return capabilityId;
    }

    [Fact]
    public async Task TopVoted_BecomeCurators_UpToTheSeats_AndTheFounderLosesProvisionalCuration_IfNotElected()
    {
        var f = Create(seats: 2);
        var ct = CancellationToken.None;
        var founder = await ResidentAsync(f);
        await FoundAsync(f, founder);
        var ana = await ResidentAsync(f);
        var bruno = await ResidentAsync(f);
        var carla = await ResidentAsync(f);
        var moved = await ResidentAsync(f, MembershipRole.Visitor);
        var voting = Election(f, ("Fundadora", founder.UserId), ("Ana", ana.UserId), ("Bruno", bruno.UserId),
            ("Carla", carla.UserId), ("Mudou", moved.UserId));

        var elected = await f.Service.ApplyAsync(voting,
            new Dictionary<string, int> { ["Mudou"] = 9, ["Ana"] = 5, ["Bruno"] = 3, ["Fundadora"] = 1, ["Carla"] = 0 }, ct);

        Assert.Equal(new[] { ana.UserId, bruno.UserId }, elected);
        Assert.True(await f.Capabilities.HasCapabilityAsync(ana.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.True(await f.Capabilities.HasCapabilityAsync(bruno.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.False(await f.Capabilities.HasCapabilityAsync(carla.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.False(await f.Capabilities.HasCapabilityAsync(founder.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.NotNull((await f.Foundings.GetAsync(f.TerritoryId, ct))!.EstablishedAtUtc);
    }

    [Fact]
    public async Task ElectedFounder_KeepsCuration_AndNoVotes_ChangesNothing()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var founder = await ResidentAsync(f);
        await FoundAsync(f, founder);
        var ana = await ResidentAsync(f);
        var voting = Election(f, ("Fundadora", founder.UserId), ("Ana", ana.UserId));

        Assert.Empty(await f.Service.ApplyAsync(voting, new Dictionary<string, int>(), ct));
        Assert.True(await f.Capabilities.HasCapabilityAsync(founder.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.Null((await f.Foundings.GetAsync(f.TerritoryId, ct))!.EstablishedAtUtc);

        await f.Service.ApplyAsync(voting, new Dictionary<string, int> { ["Fundadora"] = 4, ["Ana"] = 2 }, ct);
        Assert.True(await f.Capabilities.HasCapabilityAsync(founder.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.True(await f.Capabilities.HasCapabilityAsync(ana.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.NotNull((await f.Foundings.GetAsync(f.TerritoryId, ct))!.EstablishedAtUtc);

        Assert.True(VotingType.CuratorElection.IsElection());
        Assert.False(VotingType.CommunityPolicy.IsElection());
    }

    // AC-F14E-2
    [Fact]
    public async Task WhenEveryVotedCandidateLeft_TheFounderKeepsProvisionalCuration_AndTheFoundingGoesOn()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var founder = await ResidentAsync(f);
        await FoundAsync(f, founder);
        var moved = await ResidentAsync(f, MembershipRole.Visitor);
        var voting = Election(f, ("Fundadora", founder.UserId), ("Mudou", moved.UserId));

        Assert.Empty(await f.Service.ApplyAsync(voting, new Dictionary<string, int> { ["Mudou"] = 7 }, ct));
        Assert.True(await f.Capabilities.HasCapabilityAsync(founder.MembershipId, MembershipCapabilityType.Curator, ct));
        Assert.Null((await f.Foundings.GetAsync(f.TerritoryId, ct))!.EstablishedAtUtc);
    }
}
