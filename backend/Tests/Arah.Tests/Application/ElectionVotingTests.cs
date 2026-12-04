using Arah.Application.Services;
using Arah.Domain.Governance;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Eleição com candidatos: só curador abre, só morador concorre, e cada opção da
/// cédula é um candidato com a proposta dele.
/// </summary>
public sealed class ElectionVotingTests
{
    private sealed record Fixture(
        VotingService Service,
        InMemoryVotingRepository Votings,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        Guid TerritoryId);

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var votings = new InMemoryVotingRepository(shared);
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var userRepository = new InMemoryUserRepository(shared);
        var featureFlags = new InMemoryFeatureFlagService();
        var accessEvaluator = new AccessEvaluator(
            memberships,
            capabilities,
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), userRepository, featureFlags),
            CacheTestHelper.CreateDistributedCacheService());
        var service = new VotingService(
            votings, new InMemoryVoteRepository(shared), memberships, accessEvaluator, new InMemoryUnitOfWork());
        return new Fixture(service, votings, memberships, capabilities, shared.Territories[1].Id);
    }

    private static async Task<Guid> MemberAsync(Fixture f, MembershipRole role, bool curator = false)
    {
        var userId = Guid.NewGuid();
        var membership = new TerritoryMembership(
            Guid.NewGuid(), userId, f.TerritoryId, role, ResidencyVerification.None, null, null, DateTime.UtcNow);
        await f.Memberships.AddAsync(membership, CancellationToken.None);
        if (curator)
        {
            await f.Capabilities.AddAsync(
                new MembershipCapability(
                    Guid.NewGuid(), membership.Id, MembershipCapabilityType.Curator, DateTime.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "Teste"),
                CancellationToken.None);
        }

        return userId;
    }

    private static Task<Arah.Application.Common.Result<Voting>> CreateElectionAsync(
        Fixture f, Guid creator, IReadOnlyList<VotingCandidate> candidates, VotingType type = VotingType.Election) =>
        f.Service.CreateVotingAsync(
            f.TerritoryId,
            creator,
            type,
            "Conselho de Moradores",
            "Escolha 1 representante para o conselho.",
            type == VotingType.Election ? Array.Empty<string>() : new[] { "Sim", "Não" },
            VotingVisibility.ResidentsOnly,
            null,
            null,
            CancellationToken.None,
            candidates);

    [Fact]
    public async Task Curator_CreatesElection_WithResidentCandidates()
    {
        var f = Create();
        var curator = await MemberAsync(f, MembershipRole.Resident, curator: true);
        var marta = await MemberAsync(f, MembershipRole.Resident);
        var tiao = await MemberAsync(f, MembershipRole.Resident);

        var result = await CreateElectionAsync(f, curator, new[]
        {
            new VotingCandidate(" Dona Marta ", marta, " Pesca artesanal e feira "),
            new VotingCandidate("Seu Tião", tiao, null),
        });

        Assert.True(result.IsSuccess, result.Error);
        var stored = await f.Votings.GetByIdAsync(result.Value!.Id, CancellationToken.None);
        Assert.Equal(new[] { "Dona Marta", "Seu Tião" }, stored!.Options);
        Assert.Equal(VotingType.Election, stored.Type);
        Assert.Equal(marta, stored.Candidates[0].UserId);
        Assert.Equal("Pesca artesanal e feira", stored.Candidates[0].Pitch);
        Assert.Null(stored.Candidates[1].Pitch);
    }

    [Fact]
    public async Task Election_RejectsVisitorCandidate_AndSingleCandidate()
    {
        var f = Create();
        var curator = await MemberAsync(f, MembershipRole.Resident, curator: true);
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        var withVisitor = await CreateElectionAsync(f, curator, new[]
        {
            new VotingCandidate("Moradora", resident, null),
            new VotingCandidate("Visitante", visitor, null),
        });
        var single = await CreateElectionAsync(f, curator, new[] { new VotingCandidate("Moradora", resident, null) });
        var sameName = await CreateElectionAsync(f, curator, new[]
        {
            new VotingCandidate("Ana", resident, null),
            new VotingCandidate("ana", await MemberAsync(f, MembershipRole.Resident), null),
        });

        Assert.True(withVisitor.IsFailure);
        Assert.Contains("residents", withVisitor.Error);
        Assert.True(single.IsFailure);
        Assert.True(sameName.IsFailure);
    }

    [Fact]
    public async Task Election_NeedsCurator_AndOtherTypesHaveNoCandidates()
    {
        var f = Create();
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        var candidates = new[]
        {
            new VotingCandidate("A", resident, null),
            new VotingCandidate("B", other, null),
        };

        var byResident = await CreateElectionAsync(f, resident, candidates);
        var policyWithCandidates = await CreateElectionAsync(f, resident, candidates, VotingType.CommunityPolicy);

        Assert.True(byResident.IsFailure);
        Assert.Contains("permission", byResident.Error);
        Assert.True(policyWithCandidates.IsFailure);
    }

    [Fact]
    public void Voting_RejectsCandidateOutsideTheOptions()
    {
        Assert.Throws<ArgumentException>(() => new Voting(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), VotingType.Election, "t", "d",
            new[] { "A", "B" }, VotingVisibility.ResidentsOnly, VotingStatus.Draft, null, null,
            DateTime.UtcNow, DateTime.UtcNow,
            new[] { new VotingCandidate("C", Guid.NewGuid(), null) }));
    }
}
