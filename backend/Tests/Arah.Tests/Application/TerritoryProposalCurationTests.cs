using Arah.Application.Interfaces.Geo;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Work;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Proposta de território desenhada no mapa: com território-mãe ativo vai para a fila da curadoria
/// dele, que aprova ou recusa (quem propôs é avisado); sem território-mãe, só a administração decide.
/// </summary>
public sealed class TerritoryProposalCurationTests
{
    private sealed record Fixture(
        TerritoryProposalService Service,
        InMemorySharedStore Shared,
        InMemoryDataStore Data,
        Territory Parent,
        Guid Curator);

    private static async Task<Fixture> CreateAsync()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var parent = new Territory(Guid.NewGuid(), null, "Ubatuba", "Município", TerritoryStatus.Active, "Ubatuba", "SP", -23.43, -45.07, DateTime.UtcNow, 10);
        shared.Territories.Add(parent);

        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var curator = Guid.NewGuid();
        var membership = new TerritoryMembership(Guid.NewGuid(), curator, parent.Id, MembershipRole.Resident,
            ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow);
        await memberships.AddAsync(membership, CancellationToken.None);
        await capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), membership.Id, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, "teste"), CancellationToken.None);
        var access = new AccessEvaluator(memberships, capabilities, new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());

        var territories = new InMemoryTerritoryRepository(shared);
        var service = new TerritoryProposalService(new TerritoryService(territories, new InMemoryUnitOfWork()), territories,
            NullLogger<TerritoryProposalService>.Instance, new InMemoryWorkItemRepository(data), access,
            new InMemoryOutbox(data), new InMemoryAuditLogger(data), new InMemoryUnitOfWork());
        return new Fixture(service, shared, data, parent, curator);
    }

    private static Task<TerritoryProposalResult?> ProposeAsync(Fixture f, Guid proposer, Guid? parentId, double latitude = -23.45, double longitude = -45.09) =>
        f.Service.ProposeAsync(proposer, "Praia do Lázaro", "Ubatuba", "SP", latitude, longitude, 1.5, null, parentId);

    private static Territory Territory(Fixture f, Guid id) => f.Shared.Territories.Single(t => t.Id == id);

    // AC-F14P-1
    [Fact]
    public async Task AProposalInsideAnActiveParent_GoesToItsCuration_WhichApprovesIt_AndThePersonIsTold()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;
        var proposer = Guid.NewGuid();

        var proposal = await ProposeAsync(f, proposer, f.Parent.Id);
        Assert.NotNull(proposal);
        Assert.True(proposal!.IsPending);
        var item = Assert.Single(f.Data.WorkItems, w => w.Type == WorkItemType.TerritoryProposal);
        Assert.Equal(f.Parent.Id, item.TerritoryId);
        Assert.Equal(proposal.TerritoryId, item.SubjectId);
        Assert.Equal(proposer, item.CreatedByUserId);
        Assert.Contains("Praia do L", item.PayloadJson);

        // Quem não é da curadoria do território-mãe não decide.
        Assert.Equal(TerritoryProposalDecision.Forbidden,
            await f.Service.DecideByCuratorAsync(Guid.NewGuid(), f.Parent.Id, item.Id, true, null, ct));
        Assert.Equal(TerritoryProposalDecision.NotFound,
            await f.Service.DecideByCuratorAsync(f.Curator, Guid.NewGuid(), item.Id, true, null, ct));

        Assert.Equal(TerritoryProposalDecision.Done, await f.Service.DecideByCuratorAsync(f.Curator, f.Parent.Id, item.Id, true, null, ct));
        Assert.Equal(TerritoryStatus.Active, Territory(f, proposal.TerritoryId).Status);
        Assert.Equal(WorkItemStatus.Completed, item.Status);
        Assert.Equal(WorkItemOutcome.Approved, item.Outcome);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("territory.proposal.approved") && m.PayloadJson.Contains(proposer.ToString()));
        Assert.Equal(TerritoryProposalDecision.AlreadyDecided, await f.Service.DecideByCuratorAsync(f.Curator, f.Parent.Id, item.Id, false, null, ct));
    }

    // AC-F14P-2
    [Fact]
    public async Task ARejection_DeactivatesTheProposal_WithTheReasonForThePerson()
    {
        var f = await CreateAsync();
        var proposal = await ProposeAsync(f, Guid.NewGuid(), f.Parent.Id);
        var item = Assert.Single(f.Data.WorkItems, w => w.Type == WorkItemType.TerritoryProposal);

        Assert.Equal(TerritoryProposalDecision.Done,
            await f.Service.DecideByCuratorAsync(f.Curator, f.Parent.Id, item.Id, false, "Ja existe a celula do Lazaro", CancellationToken.None));
        Assert.Equal(TerritoryStatus.Inactive, Territory(f, proposal!.TerritoryId).Status);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("territory.proposal.rejected") && m.PayloadJson.Contains("Ja existe a celula do Lazaro"));
    }

    // AC-F14P-3
    [Fact]
    public async Task WithoutAnActiveParent_OnlyAdminsDecide_AndTheirDecisionClosesTheCurationItem()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;

        // Cidade sem território-mãe: só a administração.
        var orphan = await f.Service.ProposeAsync(Guid.NewGuid(), "Trindade", "Paraty", "RJ", -23.35, -44.72, 1.5, null, null);
        Assert.DoesNotContain(f.Data.WorkItems, w => w.SubjectId == orphan!.TerritoryId);
        Assert.True(await f.Service.ReviewAsync(orphan!.TerritoryId, true, ct));
        Assert.Equal(TerritoryStatus.Active, Territory(f, orphan.TerritoryId).Status);

        // Na fila da curadoria, mas a administração decidiu antes: sai da fila e a curadoria não decide de novo.
        var proposer = Guid.NewGuid();
        var queued = await ProposeAsync(f, proposer, f.Parent.Id);
        var item = Assert.Single(f.Data.WorkItems, w => w.SubjectId == queued!.TerritoryId);
        var admin = Guid.NewGuid();
        Assert.True(await f.Service.ReviewAsync(queued!.TerritoryId, false, admin, ct));
        Assert.Equal(WorkItemStatus.Completed, item.Status);
        Assert.Equal(admin, item.CompletedByUserId);
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("territory.proposal.rejected") && m.PayloadJson.Contains(proposer.ToString()));
        Assert.Equal(TerritoryProposalDecision.AlreadyDecided, await f.Service.DecideByCuratorAsync(f.Curator, f.Parent.Id, item.Id, true, null, ct));

        // Território-mãe inativo: a proposta fica só com a administração.
        var inactiveParent = new Territory(Guid.NewGuid(), null, "Antigo", null, TerritoryStatus.Inactive, "Ubatuba", "SP", -23.4, -45.0, DateTime.UtcNow, 5);
        f.Shared.Territories.Add(inactiveParent);
        var underInactive = await ProposeAsync(f, Guid.NewGuid(), inactiveParent.Id);
        Assert.DoesNotContain(f.Data.WorkItems, w => w.SubjectId == underInactive!.TerritoryId);
    }

    // AC-F14P-3
    [Fact]
    public async Task AProposalOutsideTheChosenParent_StaysWithAdmins_AndLongNotesAreRefusedBeforeDeciding()
    {
        var f = await CreateAsync();
        var ct = CancellationToken.None;

        // O "pai" é escolhido por quem propõe: fora do território-mãe, a curadoria dele não decide.
        var far = await ProposeAsync(f, Guid.NewGuid(), f.Parent.Id, latitude: -22.9, longitude: -43.2);
        Assert.DoesNotContain(f.Data.WorkItems, w => w.SubjectId == far!.TerritoryId);

        var inside = await ProposeAsync(f, Guid.NewGuid(), f.Parent.Id);
        var item = Assert.Single(f.Data.WorkItems, w => w.SubjectId == inside!.TerritoryId);
        Assert.Equal(TerritoryProposalDecision.Invalid,
            await f.Service.DecideByCuratorAsync(f.Curator, f.Parent.Id, item.Id, true, new string('x', 2_001), ct));
        Assert.Equal(TerritoryStatus.Pending, Territory(f, inside!.TerritoryId).Status);
        Assert.Equal(WorkItemStatus.RequiresHumanReview, item.Status);
    }
}
