using Arah.Application.Events;
using Arah.Application.Services.Connections;
using Arah.Domain.Connections;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.Shared;
using Xunit;

namespace Arah.Tests.Modules.Connections.Application;

public sealed class ConnectionServiceTests
{
    /// <summary>Arquitetura modular: conexões no Infrastructure (dataStore); User/Membership no Shared (sharedStore).</summary>
    private static ConnectionService CreateService(InMemoryDataStore dataStore, InMemorySharedStore sharedStore)
    {
        var connectionRepo = new InMemoryUserConnectionRepository(dataStore);
        var privacyRepo = new InMemoryConnectionPrivacySettingsRepository(dataStore);
        var blockRepo = new InMemoryUserBlockRepository(dataStore);
        var userRepo = new InMemoryUserRepository(sharedStore);
        var membershipRepo = new InMemoryTerritoryMembershipRepository(sharedStore);
        var unitOfWork = new InMemoryUnitOfWork();
        var eventBus = new NoOpEventBus();
        return new ConnectionService(connectionRepo, privacyRepo, blockRepo, userRepo, membershipRepo, unitOfWork, eventBus);
    }

    [Fact]
    public async Task RequestConnectionAsync_SameUser_ReturnsFailure()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var userId = TestIds.TestUserId1;

        var result = await service.RequestConnectionAsync(userId, userId, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("si mesmo", result.Error);
    }

    [Fact]
    public async Task RequestConnectionAsync_WhenNoExistingConnection_CreatesPending()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var requester = TestIds.TestUserId1;
        var target = TestIds.ResidentUser;

        var result = await service.RequestConnectionAsync(requester, target, TestIds.Territory1, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(ConnectionStatus.Pending, result.Value.Status);
        Assert.Equal(requester, result.Value.RequesterUserId);
        Assert.Equal(target, result.Value.TargetUserId);
        var list = await service.GetConnectionsAsync(requester, null, CancellationToken.None);
        Assert.Single(list);
    }

    [Fact]
    public async Task RequestConnectionAsync_WhenAlreadyExists_ReturnsFailure()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var requester = TestIds.TestUserId1;
        var target = TestIds.ResidentUser;
        await service.RequestConnectionAsync(requester, target, null, CancellationToken.None);

        var result = await service.RequestConnectionAsync(requester, target, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("existe", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AcceptConnectionAsync_WhenTargetUser_Accepts()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var requester = TestIds.TestUserId1;
        var target = TestIds.ResidentUser;
        var requestResult = await service.RequestConnectionAsync(requester, target, null, CancellationToken.None);
        var connectionId = requestResult.Value!.Id;

        var result = await service.AcceptConnectionAsync(connectionId, target, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ConnectionStatus.Accepted, result.Value!.Status);
        var accepted = await service.GetConnectionsAsync(requester, ConnectionStatus.Accepted, CancellationToken.None);
        Assert.Single(accepted);
    }

    [Fact]
    public async Task AcceptConnectionAsync_WhenNotTarget_ReturnsFailure()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var requester = TestIds.TestUserId1;
        var target = TestIds.ResidentUser;
        var requestResult = await service.RequestConnectionAsync(requester, target, null, CancellationToken.None);
        var connectionId = requestResult.Value!.Id;

        var result = await service.AcceptConnectionAsync(connectionId, requester, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("destinatário", result.Error);
    }

    [Fact]
    public async Task RemoveConnectionAsync_WhenAccepted_Removes()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var requester = TestIds.TestUserId1;
        var target = TestIds.ResidentUser;
        await service.RequestConnectionAsync(requester, target, null, CancellationToken.None);
        var acceptResult = await service.AcceptConnectionAsync(
            (await service.GetPendingRequestsAsync(target, CancellationToken.None))[0].Id,
            target,
            CancellationToken.None);
        var connectionId = acceptResult.Value!.Id;

        var result = await service.RemoveConnectionAsync(connectionId, requester, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var accepted = await service.GetConnectionsAsync(requester, ConnectionStatus.Accepted, CancellationToken.None);
        Assert.Empty(accepted);
    }

    [Fact]
    public async Task SearchUsersAsync_DirectoryMode_IncludesSelfAndConnections()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var memberships = new InMemoryTerritoryMembershipRepository(sharedStore);
        var territoryId = Guid.NewGuid();
        var me = sharedStore.Users[0];
        var friend = sharedStore.Users[1];
        foreach (var user in new[] { me, friend })
        {
            await memberships.AddAsync(
                new Arah.Domain.Membership.TerritoryMembership(
                    Guid.NewGuid(), user.Id, territoryId, Arah.Domain.Membership.MembershipRole.Resident,
                    Arah.Domain.Membership.ResidencyVerification.None, null, null, DateTime.UtcNow),
                CancellationToken.None);
        }
        await service.RequestConnectionAsync(me.Id, friend.Id, null, CancellationToken.None);

        var asConnection = await service.SearchUsersAsync(
            me.Id, friend.DisplayName, territoryId, Arah.Domain.Membership.MembershipRole.Resident, 20, CancellationToken.None);
        var asDirectory = await service.SearchUsersAsync(
            me.Id, friend.DisplayName, territoryId, Arah.Domain.Membership.MembershipRole.Resident, 20, CancellationToken.None,
            excludeConnections: false);
        var self = await service.SearchUsersAsync(
            me.Id, me.DisplayName, territoryId, Arah.Domain.Membership.MembershipRole.Resident, 20, CancellationToken.None,
            excludeConnections: false);

        Assert.DoesNotContain(asConnection, u => u.Id == friend.Id);
        Assert.Contains(asDirectory, u => u.Id == friend.Id);
        Assert.Contains(self, u => u.Id == me.Id);
    }

    private static async Task<Guid> ConnectAsync(ConnectionService service, Guid a, Guid b)
    {
        var req = await service.RequestConnectionAsync(a, b, null, CancellationToken.None);
        Assert.True(req.IsSuccess, req.Error);
        var acc = await service.AcceptConnectionAsync(req.Value!.Id, b, CancellationToken.None);
        Assert.True(acc.IsSuccess, acc.Error);
        return req.Value.Id;
    }

    [Fact]
    public async Task ConnectionsOnly_AllowsFriendsOfFriends_AndRefusesStrangers()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var target = sharedStore.Users[0].Id;
        var mutual = sharedStore.Users[1].Id;
        var stranger = sharedStore.Users[2].Id;
        var friendOfFriend = TestIds.TestUserId1;

        // A rede existe antes de a pessoa restringir quem pode pedir.
        await ConnectAsync(service, mutual, target);
        await ConnectAsync(service, friendOfFriend, mutual);

        var settings = ConnectionPrivacySettings.CreateDefault(target, DateTime.UtcNow);
        settings.Update(whoCanAddMe: ConnectionRequestPolicy.ConnectionsOnly);
        dataStore.ConnectionPrivacySettings.Add(settings);

        var refused = await service.RequestConnectionAsync(stranger, target, null, CancellationToken.None);
        var allowed = await service.RequestConnectionAsync(friendOfFriend, target, null, CancellationToken.None);

        Assert.False(refused.IsSuccess);
        Assert.Contains("amigos de amigos", refused.Error);
        Assert.True(allowed.IsSuccess, allowed.Error);
    }

    [Fact]
    public async Task CrossedRequests_AcceptingOneEndsTheOther()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var a = sharedStore.Users[0].Id;
        var b = sharedStore.Users[1].Id;

        var first = await service.RequestConnectionAsync(a, b, null, CancellationToken.None);
        // Pedido no sentido contrário com um já pendente: avisa para aceitar em vez de duplicar.
        var crossed = await service.RequestConnectionAsync(b, a, null, CancellationToken.None);
        Assert.False(crossed.IsSuccess);
        Assert.Contains("Aceite", crossed.Error);

        await service.AcceptConnectionAsync(first.Value!.Id, b, CancellationToken.None);
        var list = await service.GetConnectionsAsync(a, null, CancellationToken.None);
        Assert.Single(list);
    }

    [Fact]
    public async Task VisibleConnectionCount_FollowsProfileSettings()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var owner = sharedStore.Users[0].Id;
        var friend = sharedStore.Users[1].Id;
        var stranger = sharedStore.Users[2].Id;
        await ConnectAsync(service, friend, owner);

        // Padrão: só conexões veem.
        Assert.Equal(1, await service.GetVisibleConnectionCountAsync(owner, owner, CancellationToken.None));
        Assert.Equal(1, await service.GetVisibleConnectionCountAsync(owner, friend, CancellationToken.None));
        Assert.Null(await service.GetVisibleConnectionCountAsync(owner, stranger, CancellationToken.None));
        Assert.Null(await service.GetVisibleConnectionCountAsync(owner, null, CancellationToken.None));

        var settings = ConnectionPrivacySettings.CreateDefault(owner, DateTime.UtcNow);
        settings.Update(whoCanSeeMyConnections: ConnectionVisibility.Everyone);
        dataStore.ConnectionPrivacySettings.Add(settings);
        Assert.Equal(1, await service.GetVisibleConnectionCountAsync(owner, stranger, CancellationToken.None));

        settings.Update(showConnectionsInProfile: false);
        Assert.Null(await service.GetVisibleConnectionCountAsync(owner, friend, CancellationToken.None));
        Assert.Equal(1, await service.GetVisibleConnectionCountAsync(owner, owner, CancellationToken.None));
    }

    [Fact]
    public async Task UserBlockService_Block_EndsConnectionAndHidesFromSuggestions()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var connectionRepo = new InMemoryUserConnectionRepository(dataStore);
        var blockService = new Arah.Application.Services.UserBlockService(
            new InMemoryUserBlockRepository(dataStore),
            new InMemoryUserRepository(sharedStore),
            new InMemoryAuditLogger(dataStore),
            new InMemoryUnitOfWork(),
            cacheService: null,
            connectionRepository: connectionRepo);
        var me = sharedStore.Users[0];
        var other = sharedStore.Users[1];
        await ConnectAsync(service, me.Id, other.Id);

        var (created, error, _) = await blockService.BlockAsync(other.Id, me.Id, CancellationToken.None);
        Assert.True(created, error);

        Assert.Empty(await service.GetConnectionsAsync(me.Id, null, CancellationToken.None));
        Assert.Empty(await service.GetConnectionsAsync(other.Id, null, CancellationToken.None));

        var listed = await blockService.ListBlockedAsync(other.Id, CancellationToken.None);
        var entry = Assert.Single(listed);
        Assert.Equal(me.Id, entry.UserId);
        Assert.Equal(me.DisplayName, entry.DisplayName);
    }

    [Fact]
    public async Task UserBlockService_BlockingAgain_EndsConnectionLeftFromOldBlock()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var service = CreateService(dataStore, sharedStore);
        var me = sharedStore.Users[0];
        var other = sharedStore.Users[1];
        await ConnectAsync(service, me.Id, other.Id);
        // Bloqueio gravado do jeito antigo, sem desfazer a conexão.
        dataStore.UserBlocks.Add(new Arah.Modules.Moderation.Domain.Moderation.UserBlock(other.Id, me.Id, DateTime.UtcNow));

        var blockService = new Arah.Application.Services.UserBlockService(
            new InMemoryUserBlockRepository(dataStore),
            new InMemoryUserRepository(sharedStore),
            new InMemoryAuditLogger(dataStore),
            new InMemoryUnitOfWork(),
            cacheService: null,
            connectionRepository: new InMemoryUserConnectionRepository(dataStore));
        await blockService.BlockAsync(other.Id, me.Id, CancellationToken.None);

        Assert.Empty(await service.GetConnectionsAsync(me.Id, null, CancellationToken.None));
    }
}
