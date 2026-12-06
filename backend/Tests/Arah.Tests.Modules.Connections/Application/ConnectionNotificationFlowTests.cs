using System.Text.Json;
using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services.Connections;
using Arah.Domain.Connections;
using Arah.Domain.Users;
using Arah.Infrastructure.Eventing;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Modules.Connections.Application;

/// <summary>
/// Testes de integração do fluxo de notificações de conexões:
/// RequestConnection → ConnectionRequestedEvent → notification.dispatch (connection.request)
/// AcceptConnection → ConnectionAcceptedEvent → notification.dispatch (connection.accepted)
/// </summary>
public sealed class ConnectionNotificationFlowTests
{
    [Fact]
    public async Task RequestConnectionAsync_EnqueuesConnectionRequestNotification()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var serviceProvider = BuildServiceProvider(dataStore);
        var eventBus = new InMemoryEventBus(serviceProvider);
        var connectionService = CreateConnectionService(dataStore, sharedStore, eventBus);

        var requesterId = TestIds.TestUserId1;
        var targetId = TestIds.TestUserId2FA;
        EnsureUsersExist(sharedStore, requesterId, targetId);

        var result = await connectionService.RequestConnectionAsync(
            requesterId,
            targetId,
            null,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(dataStore.OutboxMessages);

        var message = dataStore.OutboxMessages[0];
        Assert.Equal("notification.dispatch", message.Type);

        var payload = JsonSerializer.Deserialize<NotificationDispatchPayload>(
            message.PayloadJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(payload);
        Assert.Equal("connection.request", payload!.Kind);
        Assert.Single(payload.Recipients);
        Assert.Equal(targetId, payload.Recipients.First());
        Assert.Equal("Nova solicitação de conexão", payload.Title);
        Assert.True(payload.Data?.ContainsKey("connectionId") == true);
        Assert.True(payload.Data?.ContainsKey("requesterUserId") == true);
    }

    [Fact]
    public async Task AcceptConnectionAsync_EnqueuesConnectionAcceptedNotification()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var serviceProvider = BuildServiceProvider(dataStore);
        var eventBus = new InMemoryEventBus(serviceProvider);
        var connectionService = CreateConnectionService(dataStore, sharedStore, eventBus);

        var requesterId = TestIds.TestUserId1;
        var targetId = TestIds.TestUserId2FA;
        EnsureUsersExist(sharedStore, requesterId, targetId);

        var requestResult = await connectionService.RequestConnectionAsync(
            requesterId,
            targetId,
            null,
            CancellationToken.None);
        Assert.True(requestResult.IsSuccess);
        var connectionId = requestResult.Value!.Id;

        dataStore.OutboxMessages.Clear();

        var acceptResult = await connectionService.AcceptConnectionAsync(
            connectionId,
            targetId,
            CancellationToken.None);

        Assert.True(acceptResult.IsSuccess);
        Assert.Single(dataStore.OutboxMessages);

        var message = dataStore.OutboxMessages[0];
        Assert.Equal("notification.dispatch", message.Type);

        var payload = JsonSerializer.Deserialize<NotificationDispatchPayload>(
            message.PayloadJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(payload);
        Assert.Equal("connection.accepted", payload!.Kind);
        Assert.Single(payload.Recipients);
        Assert.Equal(requesterId, payload.Recipients.First());
        Assert.Equal("Solicitação de conexão aceita", payload.Title);
        Assert.True(payload.Data?.ContainsKey("connectionId") == true);
        Assert.True(payload.Data?.ContainsKey("acceptorUserId") == true);
    }

    /// <summary>Garante usuários no Shared store (arquitetura modular: User em Shared).</summary>
    /// <summary>Anota quantas mensagens o outbox tinha a cada commit (no Postgres, só o commit grava o outbox).</summary>
    private sealed class OutboxCountingUnitOfWork(InMemoryDataStore dataStore) : IUnitOfWork
    {
        public List<int> OutboxCountAtCommit { get; } = new();
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            OutboxCountAtCommit.Add(dataStore.OutboxMessages.Count);
            return Task.CompletedTask;
        }

        public Task BeginTransactionAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> HasActiveTransactionAsync(CancellationToken cancellationToken) => Task.FromResult(false);
    }

    [Fact]
    public async Task RequestAndAccept_EnqueueTheNoticeBeforeTheCommit()
    {
        var dataStore = new InMemoryDataStore();
        var sharedStore = new InMemorySharedStore();
        var eventBus = new InMemoryEventBus(BuildServiceProvider(dataStore));
        var unitOfWork = new OutboxCountingUnitOfWork(dataStore);
        var connectionService = CreateConnectionService(dataStore, sharedStore, eventBus, unitOfWork);
        var requesterId = TestIds.TestUserId1;
        var targetId = TestIds.TestUserId2FA;
        EnsureUsersExist(sharedStore, requesterId, targetId);

        var request = await connectionService.RequestConnectionAsync(requesterId, targetId, null, CancellationToken.None);
        Assert.True(request.IsSuccess);
        Assert.Equal(1, unitOfWork.OutboxCountAtCommit[^1]);

        var accept = await connectionService.AcceptConnectionAsync(request.Value!.Id, targetId, CancellationToken.None);
        Assert.True(accept.IsSuccess);
        Assert.Equal(2, unitOfWork.OutboxCountAtCommit[^1]);
    }

    private static void EnsureUsersExist(InMemorySharedStore sharedStore, Guid user1, Guid user2)
    {
        if (sharedStore.Users.All(u => u.Id != user1))
        {
            sharedStore.Users.Add(new User(
                user1,
                "User One",
                "u1@test.com",
                "123.456.789-01",
                null,
                null,
                null,
                "google",
                "ext-1",
                DateTime.UtcNow));
        }
        if (sharedStore.Users.All(u => u.Id != user2))
        {
            sharedStore.Users.Add(new User(
                user2,
                "User Two",
                "u2@test.com",
                "123.456.789-02",
                null,
                null,
                null,
                "google",
                "ext-2",
                DateTime.UtcNow));
        }
    }

    private static ServiceProvider BuildServiceProvider(InMemoryDataStore dataStore)
    {
        var services = new ServiceCollection();
        services.AddSingleton(dataStore);
        services.AddSingleton<IOutbox, InMemoryOutbox>();
        services.AddSingleton<IEventHandler<ConnectionRequestedEvent>, ConnectionRequestedNotificationHandler>();
        services.AddSingleton<IEventHandler<ConnectionAcceptedEvent>, ConnectionAcceptedNotificationHandler>();
        return services.BuildServiceProvider();
    }

    /// <summary>Arquitetura modular: conexões no dataStore; User/Membership no sharedStore (Shared).</summary>
    private static ConnectionService CreateConnectionService(
        InMemoryDataStore dataStore,
        InMemorySharedStore sharedStore,
        InMemoryEventBus eventBus,
        IUnitOfWork? unitOfWork = null)
    {
        var connectionRepo = new InMemoryUserConnectionRepository(dataStore);
        var privacyRepo = new InMemoryConnectionPrivacySettingsRepository(dataStore);
        var blockRepo = new InMemoryUserBlockRepository(dataStore);
        var userRepo = new InMemoryUserRepository(sharedStore);
        var membershipRepo = new InMemoryTerritoryMembershipRepository(sharedStore);
        unitOfWork ??= new InMemoryUnitOfWork();
        return new ConnectionService(
            connectionRepo,
            privacyRepo,
            blockRepo,
            userRepo,
            membershipRepo,
            unitOfWork,
            eventBus);
    }
}
