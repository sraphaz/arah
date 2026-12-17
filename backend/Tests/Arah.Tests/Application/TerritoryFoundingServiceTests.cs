using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Geo;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Fundação de territórios novos: conferência pelo contorno, a primeira pessoa funda (moradora
/// verificada e curadora provisória), só uma funda, fases até a eleição e o aviso à plataforma.
/// Também o município do IBGE que não vira dois territórios.
/// </summary>
public sealed class TerritoryFoundingServiceTests
{
    // Um quadrado de ~20 km de lado: o centro fica longe dos cantos (mais de 5 km).
    private static readonly IReadOnlyList<TerritoryBoundaryPoint> Square = new[]
    {
        new TerritoryBoundaryPoint(-23.0, -45.0),
        new TerritoryBoundaryPoint(-23.0, -44.8),
        new TerritoryBoundaryPoint(-23.2, -44.8),
        new TerritoryBoundaryPoint(-23.2, -45.0)
    };

    private const double InsideFarFromCenterLat = -23.01;
    private const double InsideFarFromCenterLng = -44.81;

    private sealed record Fixture(
        TerritoryFoundingService Service,
        InMemorySharedStore Shared,
        InMemoryDataStore Data,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        Territory Territory,
        InMemoryFeatureFlagService Flags);

    private static Fixture Create(TerritoryFoundingOptions? options = null)
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var territory = new Territory(Guid.NewGuid(), null, "Ubatuba", "Município", TerritoryStatus.Active, "Ubatuba", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, Square);
        shared.Territories.Add(territory);
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var flags = new InMemoryFeatureFlagService();
        var service = new TerritoryFoundingService(
            new InMemoryTerritoryFoundingRepository(shared),
            new InMemoryTerritoryRepository(shared),
            memberships,
            new InMemoryMembershipSettingsRepository(shared),
            capabilities,
            new InMemorySystemPermissionRepository(shared),
            new InMemoryUserRepository(shared),
            new InMemoryAuditLogger(data),
            new InMemoryOutbox(data),
            new InMemoryUnitOfWork(),
            options ?? new TerritoryFoundingOptions { ResidentGoal = 2, MaxDays = 90 },
            featureFlags: flags);
        return new Fixture(service, shared, data, memberships, capabilities, territory, flags);
    }

    private static async Task AddVerifiedResidentAsync(Fixture f, Guid userId)
    {
        var m = new TerritoryMembership(Guid.NewGuid(), userId, f.Territory.Id, MembershipRole.Resident,
            ResidencyVerification.None, null, null, DateTime.UtcNow);
        m.AddGeoVerification(DateTime.UtcNow);
        await f.Memberships.AddAsync(m, CancellationToken.None);
    }

    [Fact]
    public void Geometry_UsesTheBoundary_WhenThereIsOne_AndTheRadiusOtherwise()
    {
        var withBoundary = new Territory(Guid.NewGuid(), null, "U", null, TerritoryStatus.Active, "U", "SP", -23.1, -44.9, DateTime.UtcNow, null, Square);
        // Dentro do contorno, a mais de 5 km do centro: antes era recusado.
        Assert.True(TerritoryGeometry.Contains(withBoundary, InsideFarFromCenterLat, InsideFarFromCenterLng, 5));
        Assert.False(TerritoryGeometry.Contains(withBoundary, -23.25, -44.9, 5));

        var withoutBoundary = new Territory(Guid.NewGuid(), null, "V", null, TerritoryStatus.Active, "V", "SP", -23.1, -44.9, DateTime.UtcNow);
        Assert.True(TerritoryGeometry.Contains(withoutBoundary, -23.11, -44.9, 5));
        Assert.False(TerritoryGeometry.Contains(withoutBoundary, InsideFarFromCenterLat, InsideFarFromCenterLng, 5));
        Assert.True(TerritoryGeometry.Contains(withoutBoundary, InsideFarFromCenterLat, InsideFarFromCenterLng, 20));
    }

    [Fact]
    public async Task FirstPersonInside_Founds_AsVerifiedResidentAndProvisionalCurator_AndOnlyOneCanFound()
    {
        var f = Create();
        var admin = Guid.NewGuid();
        await new InMemorySystemPermissionRepository(f.Shared).AddAsync(
            new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, null, null, null), CancellationToken.None);
        var ana = Guid.NewGuid();
        var ct = CancellationToken.None;

        var open = await f.Service.GetStatusAsync(ana, f.Territory.Id, ct);
        Assert.Equal(TerritoryFoundingPhase.Open, open.Value!.Phase);
        Assert.True(open.Value.CanFound);

        var outside = await f.Service.FoundAsync(ana, f.Territory.Id, -23.25, -44.9, ct);
        Assert.Equal(CommunityError.Invalid, outside.Error);

        var founded = await f.Service.FoundAsync(ana, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct);
        Assert.True(founded.IsSuccess, founded.Message);
        Assert.Equal(TerritoryFoundingPhase.Founding, founded.Value!.Phase);
        Assert.True(founded.Value.IsFounder);
        Assert.Equal(1, founded.Value.ResidentCount);

        var membership = await f.Memberships.GetByUserAndTerritoryAsync(ana, f.Territory.Id, ct);
        Assert.Equal(MembershipRole.Resident, membership!.Role);
        Assert.True(membership.ResidencyVerification.HasFlag(ResidencyVerification.GeoVerified));
        Assert.True(await f.Capabilities.HasCapabilityAsync(membership.Id, MembershipCapabilityType.Curator, ct));

        // Só uma pessoa funda.
        var bruno = Guid.NewGuid();
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.FoundAsync(bruno, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).Error);
        var seenByBruno = (await f.Service.GetStatusAsync(bruno, f.Territory.Id, ct)).Value!;
        Assert.False(seenByBruno.CanFound);
        Assert.False(seenByBruno.IsFounder);

        // A plataforma é avisada.
        Assert.Contains(f.Data.OutboxMessages, m => m.PayloadJson.Contains("territory.founded") && m.PayloadJson.Contains(admin.ToString()));
    }

    [Fact]
    public async Task ProvisionalCurator_HasNoPowersOverOtherPeople_UntilTheElection()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var foundings = new InMemoryTerritoryFoundingRepository(f.Shared);
        var users = new InMemoryUserRepository(f.Shared);
        var evaluator = new AccessEvaluator(
            f.Memberships,
            f.Capabilities,
            new InMemorySystemPermissionRepository(f.Shared),
            new MembershipAccessRules(f.Memberships, new InMemoryMembershipSettingsRepository(f.Shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService(),
            foundings: foundings);

        var ana = Guid.NewGuid();
        Assert.True((await f.Service.FoundAsync(ana, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).IsSuccess);

        // Curadora (para ligar recursos, validar lugares), mas não plena: a localização que fundou
        // vem do app e pode ser forjada.
        Assert.True(await evaluator.HasCapabilityAsync(ana, f.Territory.Id, MembershipCapabilityType.Curator, ct));
        Assert.True(await evaluator.IsProvisionalCuratorAsync(ana, f.Territory.Id, ct));
        Assert.False(await evaluator.HasFullCapabilityAsync(ana, f.Territory.Id, MembershipCapabilityType.Curator, ct));

        // Curadoria dada por outro caminho (ex.: eleição) é plena.
        var bruno = Guid.NewGuid();
        await AddVerifiedResidentAsync(f, bruno);
        var brunoMembership = await f.Memberships.GetByUserAndTerritoryAsync(bruno, f.Territory.Id, ct);
        await f.Capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), brunoMembership!.Id, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, "Eleição de curadoria"), ct);
        Assert.True(await evaluator.HasFullCapabilityAsync(bruno, f.Territory.Id, MembershipCapabilityType.Curator, ct));

        // Eleição concluída: a fundadora passa a ter os poderes plenos.
        await foundings.MarkEstablishedAsync(f.Territory.Id, DateTime.UtcNow, ct);
        Assert.False(await evaluator.IsProvisionalCuratorAsync(ana, f.Territory.Id, ct));
        Assert.True(await evaluator.HasFullCapabilityAsync(ana, f.Territory.Id, MembershipCapabilityType.Curator, ct));
    }

    private static async Task<Guid> UserAsync(Fixture f, string name)
    {
        var id = Guid.NewGuid();
        await new InMemoryUserRepository(f.Shared).AddAsync(new User(id, name, $"{id:N}@example.com", null, $"DOC-{id:N}", null, null,
            "google", id.ToString("N"), DateTime.UtcNow), CancellationToken.None);
        return id;
    }

    private static AccessEvaluator Evaluator(Fixture f, InMemoryTerritoryFoundingRepository foundings) =>
        new(
            f.Memberships,
            f.Capabilities,
            new InMemorySystemPermissionRepository(f.Shared),
            new MembershipAccessRules(f.Memberships, new InMemoryMembershipSettingsRepository(f.Shared), new InMemoryUserRepository(f.Shared), new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService(),
            foundings: foundings);

    [Fact]
    public async Task ProvisionalCurator_CannotDecideResidencyRequests_ButAdminsAndElectedCuratorsCan()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var foundings = new InMemoryTerritoryFoundingRepository(f.Shared);
        var evaluator = Evaluator(f, foundings);
        var joinRequests = new InMemoryTerritoryJoinRequestRepository(f.Shared);
        var joins = new JoinRequestService(joinRequests, f.Memberships, new InMemoryMembershipSettingsRepository(f.Shared),
            new InMemoryUserRepository(f.Shared), evaluator, new InMemoryUnitOfWork());
        var residency = new ResidencyRequestService(joins, f.Memberships, f.Capabilities, new InMemorySystemPermissionRepository(f.Shared),
            joinRequests, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()), evaluator);

        var ana = await UserAsync(f, "Ana");
        Assert.True((await f.Service.FoundAsync(ana, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).IsSuccess);
        var admin = await UserAsync(f, "Administração");
        await new InMemorySystemPermissionRepository(f.Shared).AddAsync(
            new SystemPermission(Guid.NewGuid(), admin, SystemPermissionType.SystemAdmin, DateTime.UtcNow, null, null, null), ct);

        // Pedido aberto: vai para a administração, não para a fundadora provisória.
        var carla = Guid.NewGuid();
        var open = await residency.RequestAsync(carla, f.Territory.Id, null, "Moro aqui", ct);
        Assert.True(open.IsSuccess, open.Error);
        var openId = open.Value!.JoinRequest.Id;
        Assert.False(await joinRequests.IsRecipientAsync(openId, ana, ct));
        Assert.True(await joinRequests.IsRecipientAsync(openId, admin, ct));

        // Pedido antigo que já tinha a fundadora como destinatária: ela não decide.
        var dani = Guid.NewGuid();
        var (_, _, old) = await joins.CreateAsync(dani, f.Territory.Id, new[] { ana }, null, ct);
        Assert.True((await joins.ApproveAsync(old!.Id, ana, isCurator: false, ct)).Forbidden);
        Assert.True((await joins.RejectAsync(old.Id, ana, isCurator: false, ct)).Forbidden);
        Assert.False(await evaluator.HasFullCapabilityAsync(ana, f.Territory.Id, MembershipCapabilityType.Curator, ct));

        // A administração decide (o controller passa isCurator pela capacidade plena).
        Assert.True(await evaluator.HasFullCapabilityAsync(admin, f.Territory.Id, MembershipCapabilityType.Curator, ct));
        Assert.True((await joins.ApproveAsync(old.Id, admin, isCurator: true, ct)).Updated);

        // Curadoria eleita também.
        var bruno = Guid.NewGuid();
        await AddVerifiedResidentAsync(f, bruno);
        var brunoMembership = await f.Memberships.GetByUserAndTerritoryAsync(bruno, f.Territory.Id, ct);
        await f.Capabilities.AddAsync(new MembershipCapability(Guid.NewGuid(), brunoMembership!.Id, MembershipCapabilityType.Curator,
            DateTime.UtcNow, null, null, "Eleição de curadoria"), ct);
        Assert.True(await evaluator.HasFullCapabilityAsync(bruno, f.Territory.Id, MembershipCapabilityType.Curator, ct));
        Assert.True((await joins.RejectAsync(openId, bruno, isCurator: true, ct)).Updated);
    }

    [Fact]
    public async Task FounderWhoseCuratorshipWasRevoked_HasNoCapabilityAtAll()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var foundings = new InMemoryTerritoryFoundingRepository(f.Shared);
        var evaluator = Evaluator(f, foundings);
        var ana = Guid.NewGuid();
        Assert.True((await f.Service.FoundAsync(ana, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).IsSuccess);

        // A eleição não escolheu a fundadora: a curadoria provisória é revogada antes de o território se firmar.
        var membership = await f.Memberships.GetByUserAndTerritoryAsync(ana, f.Territory.Id, ct);
        var capability = (await f.Capabilities.GetActiveByMembershipIdAsync(membership!.Id, ct)).Single(c => c.CapabilityType == MembershipCapabilityType.Curator);
        capability.Revoke(DateTime.UtcNow);
        await f.Capabilities.UpdateAsync(capability, ct);

        Assert.False(await evaluator.HasFullCapabilityAsync(ana, f.Territory.Id, MembershipCapabilityType.Curator, ct));
        Assert.False(await evaluator.IsProvisionalCuratorAsync(ana, f.Territory.Id, ct));
    }

    [Fact]
    public async Task Founding_EndsAtTheResidentGoal_OrTheDeadline()
    {
        var f = Create(new TerritoryFoundingOptions { ResidentGoal = 2, MaxDays = 30 });
        var ana = Guid.NewGuid();
        var ct = CancellationToken.None;
        Assert.True((await f.Service.FoundAsync(ana, f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).IsSuccess);

        await AddVerifiedResidentAsync(f, Guid.NewGuid());
        var status = (await f.Service.GetStatusAsync(ana, f.Territory.Id, ct)).Value!;
        Assert.Equal(TerritoryFoundingPhase.ElectionDue, status.Phase);
        Assert.Equal(2, status.ResidentGoal);

        var founding = new TerritoryFounding(Guid.NewGuid(), ana, Guid.NewGuid(), 10, DateTime.UtcNow.AddDays(-31), DateTime.UtcNow.AddDays(-1), null);
        Assert.Equal(TerritoryFoundingPhase.ElectionDue, founding.PhaseAt(DateTime.UtcNow, 1));
        founding.MarkEstablished(DateTime.UtcNow);
        Assert.Equal(TerritoryFoundingPhase.Established, founding.PhaseAt(DateTime.UtcNow, 1));
    }

    [Fact]
    public async Task NoFounding_WhenDisabled_AlreadyAlive_OrLivingElsewhere()
    {
        var ct = CancellationToken.None;

        var disabled = Create(new TerritoryFoundingOptions { Enabled = false });
        Assert.Equal(CommunityError.Forbidden,
            (await disabled.Service.FoundAsync(Guid.NewGuid(), disabled.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).Error);
        Assert.False((await disabled.Service.GetStatusAsync(Guid.NewGuid(), disabled.Territory.Id, ct)).Value!.CanFound);

        var alive = Create();
        await AddVerifiedResidentAsync(alive, Guid.NewGuid());
        Assert.Equal(TerritoryFoundingPhase.Established, (await alive.Service.GetStatusAsync(Guid.NewGuid(), alive.Territory.Id, ct)).Value!.Phase);
        Assert.Equal(CommunityError.Conflict,
            (await alive.Service.FoundAsync(Guid.NewGuid(), alive.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).Error);

        var elsewhere = Create();
        var carla = Guid.NewGuid();
        await elsewhere.Memberships.AddAsync(
            new TerritoryMembership(Guid.NewGuid(), carla, Guid.NewGuid(), MembershipRole.Resident, ResidencyVerification.None, null, null, DateTime.UtcNow), ct);
        Assert.False((await elsewhere.Service.GetStatusAsync(carla, elsewhere.Territory.Id, ct)).Value!.CanFound);
        Assert.Equal(CommunityError.Conflict,
            (await elsewhere.Service.FoundAsync(carla, elsewhere.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).Error);
    }

    private sealed class FixedIbge : IIbgeBoundaryResolver
    {
        public Task<IbgeMunicipalityBoundary?> ResolveByCityAsync(string city, string stateCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<IbgeMunicipalityBoundary?>(new IbgeMunicipalityBoundary(3555406, "Ubatuba", "Ubatuba", "SP", -23.1, -44.9, Square));
    }

    private sealed class FixedReverse : IReverseGeocodingService
    {
        public Task<ReverseGeocodeResult?> ReverseAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReverseGeocodeResult?>(new ReverseGeocodeResult("Ubatuba", "SP"));
    }

    [Fact]
    public async Task SameMunicipality_NeverBecomesTwoTerritories()
    {
        var shared = new InMemorySharedStore();
        var territories = new InMemoryTerritoryRepository(shared);
        var municipalities = new InMemoryTerritoryFoundingRepository(shared);
        var service = new MunicipalityTerritoryProvisioningService(
            new TerritoryService(territories, new InMemoryUnitOfWork()),
            new FixedIbge(),
            new FixedReverse(),
            NullLogger<MunicipalityTerritoryProvisioningService>.Instance,
            municipalities);
        var ct = CancellationToken.None;

        // Outro cadastro ganhou a corrida: o código do IBGE já está ligado a um território.
        var winner = new Territory(Guid.NewGuid(), null, "Ubatuba (outro nome)", "Criado antes", TerritoryStatus.Active, "Ubatuba", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, Square);
        await territories.AddAsync(winner, ct);
        await municipalities.ClaimAsync(3555406, winner.Id, DateTime.UtcNow, ct);

        var result = await service.SuggestOrCreateAsync(-23.05, -44.85, null, null, ct);

        Assert.NotNull(result);
        Assert.Equal(winner.Id, result!.TerritoryId);
        Assert.False(result.Created);
    }

    [Fact]
    public async Task InactiveMappedTerritory_IsNotSuggested_NorDuplicated()
    {
        var shared = new InMemorySharedStore();
        var territories = new InMemoryTerritoryRepository(shared);
        var municipalities = new InMemoryTerritoryFoundingRepository(shared);
        var service = new MunicipalityTerritoryProvisioningService(
            new TerritoryService(territories, new InMemoryUnitOfWork()),
            new FixedIbge(),
            new FixedReverse(),
            NullLogger<MunicipalityTerritoryProvisioningService>.Instance,
            municipalities);
        var ct = CancellationToken.None;
        var inactive = new Territory(Guid.NewGuid(), null, "Ubatuba antigo", "Desativado", TerritoryStatus.Inactive, "Ubatuba", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, Square);
        await territories.AddAsync(inactive, ct);
        await municipalities.ClaimAsync(3555406, inactive.Id, DateTime.UtcNow, ct);
        var before = shared.Territories.Count;

        Assert.Null(await service.SuggestOrCreateAsync(-23.05, -44.85, null, null, ct));
        Assert.Equal(before, shared.Territories.Count);
    }

    [Fact]
    public async Task HalfDoneFounding_WithoutTheCuration_DoesNotBlockTheTerritory()
    {
        var f = Create();
        var ct = CancellationToken.None;
        // Registro de fundação sem a curadoria (o passo caiu no meio).
        await new InMemoryTerritoryFoundingRepository(f.Shared).TryAddAsync(
            new TerritoryFounding(f.Territory.Id, Guid.NewGuid(), Guid.NewGuid(), 10, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddDays(90), null), ct);

        var status = (await f.Service.GetStatusAsync(Guid.NewGuid(), f.Territory.Id, ct)).Value!;
        Assert.Equal(TerritoryFoundingPhase.Open, status.Phase);
        Assert.True((await f.Service.FoundAsync(Guid.NewGuid(), f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct)).IsSuccess);
    }

    /// <summary>Simula a corrida do cadastro: o código do IBGE é ligado por outro no meio do caminho.</summary>
    private sealed class RacingMunicipalities : IMunicipalityTerritoryRepository
    {
        public Guid? Winner { get; init; }
        public bool Throw { get; init; }

        public Task<Guid?> GetTerritoryIdAsync(int ibgeCode, CancellationToken cancellationToken) => Task.FromResult<Guid?>(null);

        public Task<Guid> ClaimAsync(int ibgeCode, Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken) =>
            Throw ? throw new OperationCanceledException() : Task.FromResult(Winner ?? territoryId);
    }

    private static MunicipalityTerritoryProvisioningService Provisioning(InMemoryTerritoryRepository territories, IMunicipalityTerritoryRepository municipalities) =>
        new(new TerritoryService(territories, new InMemoryUnitOfWork()), new FixedIbge(), new FixedReverse(),
            NullLogger<MunicipalityTerritoryProvisioningService>.Instance, municipalities);

    // AC-F14F-5
    [Fact]
    public async Task LosingTheMunicipalityRace_ToAnInactiveTerritory_SuggestsNothing_AndLeavesNoActiveDuplicate()
    {
        var shared = new InMemorySharedStore();
        var territories = new InMemoryTerritoryRepository(shared);
        var ct = CancellationToken.None;
        var inactive = new Territory(Guid.NewGuid(), null, "Ubatuba antigo", "Desativado", TerritoryStatus.Inactive, "Ubatuba", "SP",
            -23.1, -44.9, DateTime.UtcNow, null, Square);
        await territories.AddAsync(inactive, ct);
        var before = shared.Territories.Select(t => t.Id).ToHashSet();

        Assert.Null(await Provisioning(territories, new RacingMunicipalities { Winner = inactive.Id }).SuggestOrCreateAsync(-23.05, -44.85, null, null, ct));
        var created = Assert.Single(shared.Territories, t => !before.Contains(t.Id));
        Assert.NotEqual(TerritoryStatus.Active, created.Status);
    }

    // AC-F14F-5
    [Fact]
    public async Task AFailedMunicipalityClaim_DeactivatesTheNewTerritory()
    {
        var shared = new InMemorySharedStore();
        var territories = new InMemoryTerritoryRepository(shared);
        var before = shared.Territories.Select(t => t.Id).ToHashSet();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            Provisioning(territories, new RacingMunicipalities { Throw = true }).SuggestOrCreateAsync(-23.05, -44.85, null, null, CancellationToken.None));
        var created = Assert.Single(shared.Territories, t => !before.Contains(t.Id));
        Assert.NotEqual(TerritoryStatus.Active, created.Status);
    }

    // AC-F14F-2
    [Fact]
    public async Task UndoingAFounding_NeverRemovesTheFoundingOfSomeoneElse()
    {
        var shared = new InMemorySharedStore();
        var repo = new InMemoryTerritoryFoundingRepository(shared);
        var territoryId = Guid.NewGuid();
        var successorCapability = Guid.NewGuid();
        var ct = CancellationToken.None;
        await repo.TryAddAsync(new TerritoryFounding(territoryId, Guid.NewGuid(), successorCapability, 10, DateTime.UtcNow, DateTime.UtcNow.AddDays(90), null), ct);

        // Quem viu uma fundação velha (outra curadoria) não apaga a atual.
        await repo.RemoveAsync(territoryId, Guid.NewGuid(), ct);
        Assert.NotNull(await repo.GetAsync(territoryId, ct));

        await repo.RemoveAsync(territoryId, successorCapability, ct);
        Assert.Null(await repo.GetAsync(territoryId, ct));
    }

    [Fact]
    public async Task Founding_TurnsOnTheBasics_SoNewcomersDontHitSwitchedOffScreens()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var other = Guid.NewGuid();
        f.Flags.SetEnabledFlags(other, new[] { FeatureFlag.ChatEnabled });

        // Recusada (fora do território): nada muda.
        await f.Service.FoundAsync(Guid.NewGuid(), f.Territory.Id, -23.25, -44.9, ct);
        Assert.Empty(f.Flags.GetEnabledFlags(f.Territory.Id));

        var founded = await f.Service.FoundAsync(Guid.NewGuid(), f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, ct);
        Assert.True(founded.IsSuccess, founded.Message);

        var on = f.Flags.GetEnabledFlags(f.Territory.Id);
        Assert.Equal(TerritoryFoundingOptions.BuiltInDefaultFeatures.OrderBy(x => x), on);
        Assert.Contains(FeatureFlag.MarketplaceEnabled, on);
        Assert.DoesNotContain(FeatureFlag.ChatEnabled, on); // chat fica a critério da curadoria
        Assert.Equal(new[] { FeatureFlag.ChatEnabled }, f.Flags.GetEnabledFlags(other)); // outro território intacto
    }

    [Fact]
    public async Task Founding_UsesTheDeployList_AndKeepsWhatWasAlreadyOn()
    {
        var f = Create(new TerritoryFoundingOptions
        {
            ResidentGoal = 2,
            DefaultFeatures = new[] { FeatureFlag.MarketplaceEnabled, FeatureFlag.ChatEnabled },
        });
        f.Flags.SetEnabledFlags(f.Territory.Id, new[] { FeatureFlag.RemoteAccessToTerritoryEnabled });

        var founded = await f.Service.FoundAsync(Guid.NewGuid(), f.Territory.Id, InsideFarFromCenterLat, InsideFarFromCenterLng, CancellationToken.None);
        Assert.True(founded.IsSuccess, founded.Message);

        Assert.Equal(
            new[] { FeatureFlag.MarketplaceEnabled, FeatureFlag.ChatEnabled, FeatureFlag.RemoteAccessToTerritoryEnabled }.OrderBy(x => x),
            f.Flags.GetEnabledFlags(f.Territory.Id));
    }
}
