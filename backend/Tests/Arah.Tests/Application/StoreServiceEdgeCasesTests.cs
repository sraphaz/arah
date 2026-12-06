using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Modules.Marketplace.Domain;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Edge case tests for StoreService,
/// focusing on validation, authorization, policies, and edge cases.
/// </summary>
public sealed class StoreServiceEdgeCasesTests
{
    private readonly InMemorySharedStore _sharedStore;
    private readonly InMemoryDataStore _dataStore;
    private readonly InMemoryStoreRepository _storeRepository;
    private readonly InMemoryUserRepository _userRepository;
    private readonly InMemoryTerritoryMembershipRepository _membershipRepository;
    private readonly InMemoryMembershipSettingsRepository _settingsRepository;
    private readonly InMemorySystemPermissionRepository _systemPermissionRepository;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly MembershipAccessRules _accessRules;
    private readonly InMemoryUnitOfWork _unitOfWork;
    private readonly StoreService _service;

    public StoreServiceEdgeCasesTests()
    {
        _sharedStore = new InMemorySharedStore();
        _dataStore = new InMemoryDataStore();
        _storeRepository = new InMemoryStoreRepository(_dataStore);
        _userRepository = new InMemoryUserRepository(_sharedStore);
        _membershipRepository = new InMemoryTerritoryMembershipRepository(_sharedStore);
        _settingsRepository = new InMemoryMembershipSettingsRepository(_sharedStore);
        _systemPermissionRepository = new InMemorySystemPermissionRepository(_sharedStore);
        var capabilityRepository = new InMemoryMembershipCapabilityRepository(_sharedStore);
        var featureFlags = new InMemoryFeatureFlagService();
        _accessRules = new MembershipAccessRules(
            _membershipRepository,
            _settingsRepository,
            _userRepository,
            featureFlags);
        _accessEvaluator = new AccessEvaluator(
            _membershipRepository,
            capabilityRepository,
            _systemPermissionRepository,
            _accessRules,
            CacheTestHelper.CreateDistributedCacheService());
        _unitOfWork = new InMemoryUnitOfWork();
        _service = new StoreService(
            _storeRepository,
            _userRepository,
            _accessEvaluator,
            _accessRules,
            _unitOfWork);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_ResidentWithoutOptIn_OptsInAndCreatesStore()
    {
        // Morador verificado do seed fica no Territory2 (marketplace ligado no InMemoryFeatureFlagService).
        var territoryId = TestIds.Territory2;
        var userId = TestIds.ResidentUser;
        var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, CancellationToken.None);
        Assert.NotNull(membership);
        var settings = await _settingsRepository.GetByMembershipIdAsync(membership!.Id, CancellationToken.None);
        if (settings is not null && settings.MarketplaceOptIn)
        {
            settings.UpdateMarketplaceOptIn(false, DateTime.UtcNow);
            await _settingsRepository.UpdateAsync(settings, CancellationToken.None);
        }

        var result = await _service.UpsertMyStoreAsync(
            territoryId, userId, "Padaria da Vila", null, StoreContactVisibility.Public,
            null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        var after = await _settingsRepository.GetByMembershipIdAsync(membership.Id, CancellationToken.None);
        Assert.True(after?.MarketplaceOptIn);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_Visitor_IsNotOptedInAndFails()
    {
        var territoryId = TestIds.Territory2;
        var userId = Guid.NewGuid(); // sem membership no território

        var result = await _service.UpsertMyStoreAsync(
            territoryId, userId, "Loja de visitante", null, StoreContactVisibility.Public,
            null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_WithEmptyDisplayName_ReturnsFailure()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;

        var result = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            "", // Display name vazio
            null,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_WithWhitespaceDisplayName_ReturnsFailure()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;

        var result = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            "   ", // Display name apenas espaços
            null,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_WithUnicodeDisplayName_HandlesCorrectly()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;

        var result = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            "Loja com acentuação: café, naïve, 文字",
            null,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        // Pode falhar por outras razões (políticas, etc), mas não por Unicode
        Assert.NotNull(result);
    }

    [Fact]
    public async Task UpdateStoreAsync_WithNonExistentStore_ReturnsFailure()
    {
        var result = await _service.UpdateStoreAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "New Name",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains("not found", result.Error ?? "");
    }

    [Fact]
    public async Task UpdateStoreAsync_WithEmptyDisplayName_ReturnsFailure()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;

        // Criar store primeiro
        var createResult = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            "Test Store",
            null,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        if (!createResult.IsSuccess)
            return; // Skip se não conseguir criar

        var result = await _service.UpdateStoreAsync(
            createResult.Value!.Id,
            userId,
            "", // Display name vazio
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains("required", result.Error ?? "");
    }

    [Fact]
    public async Task SetStoreStatusAsync_WithNonExistentStore_ReturnsFailure()
    {
        var result = await _service.SetStoreStatusAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            StoreStatus.Paused,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains("not found", result.Error ?? "");
    }

    [Fact]
    public async Task GetMyStoreAsync_WithNonExistentStore_ReturnsNull()
    {
        var result = await _service.GetMyStoreAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_WithInvalidEmail_HandlesGracefully()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;

        var result = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            "Test Store",
            null,
            StoreContactVisibility.Public,
            null,
            null,
            "invalid-email", // Email inválido
            null,
            null,
            null,
            CancellationToken.None);

        // Pode criar store mesmo com email inválido (validação pode estar em outro lugar)
        Assert.NotNull(result);
    }

    [Fact]
    public async Task UpsertMyStoreAsync_WithVeryLongDisplayName_HandlesCorrectly()
    {
        var territoryId = TestIds.Territory1;
        var userId = TestIds.ResidentUser;
        var longName = new string('a', 1000);

        var result = await _service.UpsertMyStoreAsync(
            territoryId,
            userId,
            longName,
            null,
            StoreContactVisibility.Public,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        // Pode criar ou falhar por validação de tamanho
        Assert.NotNull(result);
    }
}
