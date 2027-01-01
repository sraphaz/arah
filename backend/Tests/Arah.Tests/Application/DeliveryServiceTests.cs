using Arah.Application.Events;
using Arah.Application.Services;
using Arah.Domain.Deliveries;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Entregas entre vizinhos (FASE21): quem entrega, quem pede, quem vê, aceitar (um só), retirar,
/// entregar, desistir, cancelar e os avisos.
/// </summary>
public sealed class DeliveryServiceTests
{
    private sealed class CapturingEventBus : IEventBus
    {
        public List<DeliveryNotificationEvent> Events { get; } = new();

        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is DeliveryNotificationEvent e) Events.Add(e);
            return Task.CompletedTask;
        }
    }

    private sealed record Fixture(
        DeliveryService Service,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryUserBlockRepository Blocks,
        InMemoryDeliveryRepository Deliveries,
        CapturingEventBus Bus,
        Guid TerritoryId);

    private static Fixture Create()
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var blocks = new InMemoryUserBlockRepository(data);
        var bus = new CapturingEventBus();
        var deliveries = new InMemoryDeliveryRepository(shared);
        var service = new DeliveryService(deliveries, memberships, access, users, blocks, new InMemoryUnitOfWork(), bus);
        return new Fixture(service, memberships, blocks, deliveries, bus, Guid.NewGuid());
    }

    private static async Task<Guid> MemberAsync(Fixture f, MembershipRole role)
    {
        var userId = Guid.NewGuid();
        await f.Memberships.AddAsync(
            new TerritoryMembership(
                Guid.NewGuid(), userId, f.TerritoryId, role,
                role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
                null, null, DateTime.UtcNow),
            CancellationToken.None);
        return userId;
    }

    private static async Task<Guid> CourierAsync(Fixture f, CourierVehicle vehicle = CourierVehicle.Bicycle, bool available = true)
    {
        var userId = await MemberAsync(f, MembershipRole.Resident);
        var result = await f.Service.SetCourierAsync(userId, f.TerritoryId, vehicle, available, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return userId;
    }

    private static async Task<DeliveryRequest> RequestAsync(Fixture f, Guid requester, DeliverySize size = DeliverySize.Small)
    {
        var result = await f.Service.CreateAsync(
            requester,
            new CreateDeliveryInput(f.TerritoryId, "Padaria da praça", "Rua das Flores, 12", "Duas sacolas de pão", size, 800),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Request;
    }

    [Fact]
    public async Task OnlyResidentsDeliver_MembersRequest_AndAvailableCouriersAreNotified()
    {
        var f = Create();
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var bike = await CourierAsync(f);
        var car = await CourierAsync(f, CourierVehicle.Car);
        var resting = await CourierAsync(f, available: false);

        var visitorCourier = await f.Service.SetCourierAsync(visitor, f.TerritoryId, CourierVehicle.OnFoot, true, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, visitorCourier.Error);

        var outsider = await f.Service.CreateAsync(Guid.NewGuid(),
            new CreateDeliveryInput(f.TerritoryId, "A", "B", "C", DeliverySize.Small, null), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, outsider.Error);

        var invalid = await f.Service.CreateAsync(visitor,
            new CreateDeliveryInput(f.TerritoryId, " ", "B", "C", DeliverySize.Small, null), CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, invalid.Error);

        await RequestAsync(f, visitor);
        Assert.Equal(new[] { bike, car }.OrderBy(x => x), f.Bus.Events.Select(e => e.RecipientUserId).OrderBy(x => x));
        Assert.All(f.Bus.Events, e => Assert.Equal(DeliveryNotificationKind.NewRequest, e.Kind));
        Assert.DoesNotContain(f.Bus.Events, e => e.RecipientUserId == resting);

        // Coisa grande: só quem tem carro é avisado e pode aceitar.
        f.Bus.Events.Clear();
        var large = await RequestAsync(f, visitor, DeliverySize.Large);
        Assert.Equal(car, Assert.Single(f.Bus.Events).RecipientUserId);
        var bikeOnLarge = await f.Service.AcceptAsync(bike, large.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, bikeOnLarge.Error);
    }

    [Fact]
    public async Task OneCourierTakesIt_ThenPicksUp_AndDelivers_WithNotices()
    {
        var f = Create();
        var requester = await MemberAsync(f, MembershipRole.Visitor);
        var ana = await CourierAsync(f);
        var bruno = await CourierAsync(f);
        var request = await RequestAsync(f, requester);
        f.Bus.Events.Clear();

        Assert.Equal(CommunityError.Forbidden, (await f.Service.AcceptAsync(requester, request.Id, CancellationToken.None)).Error);

        var accepted = await f.Service.AcceptAsync(ana, request.Id, CancellationToken.None);
        Assert.True(accepted.IsSuccess, accepted.Message);
        Assert.Equal(DeliveryStatus.Accepted, accepted.Value!.Request.Status);
        Assert.True(accepted.Value.IsCourier);
        Assert.Equal(CourierVehicle.Bicycle, accepted.Value.CourierVehicle);

        var late = await f.Service.AcceptAsync(bruno, request.Id, CancellationToken.None);
        Assert.Equal(CommunityError.NotFound, late.Error); // já não está aberto para ele ver

        // Só o entregador anda com a entrega, e na ordem.
        Assert.Equal(CommunityError.Forbidden, (await f.Service.PickUpAsync(requester, request.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict, (await f.Service.DeliverAsync(ana, request.Id, CancellationToken.None)).Error);
        Assert.True((await f.Service.PickUpAsync(ana, request.Id, CancellationToken.None)).IsSuccess);

        // Depois da retirada, quem pediu não cancela mais.
        Assert.Equal(CommunityError.Conflict, (await f.Service.CancelAsync(requester, request.Id, CancellationToken.None)).Error);

        var delivered = await f.Service.DeliverAsync(ana, request.Id, CancellationToken.None);
        Assert.Equal(DeliveryStatus.Delivered, delivered.Value!.Request.Status);
        Assert.NotNull(delivered.Value.Request.DeliveredAtUtc);

        Assert.Equal(
            new[] { DeliveryNotificationKind.Accepted, DeliveryNotificationKind.PickedUp, DeliveryNotificationKind.Delivered },
            f.Bus.Events.Select(e => e.Kind));
        Assert.All(f.Bus.Events, e => Assert.Equal(requester, e.RecipientUserId));

        var mine = await f.Service.ListAsync(requester, f.TerritoryId, DeliveryScope.Mine, 1, 20, CancellationToken.None);
        var anaRuns = await f.Service.ListAsync(ana, f.TerritoryId, DeliveryScope.Courier, 1, 20, CancellationToken.None);
        Assert.Single(mine.Items);
        Assert.Equal("Duas sacolas de pão", Assert.Single(anaRuns.Items).Request.Description);
    }

    /// <summary>Uma corrida aceita, com quem pediu e o entregador.</summary>
    private static async Task<(Guid Requester, Guid Courier, Guid RequestId)> UnderWayAsync(Fixture f)
    {
        var requester = await MemberAsync(f, MembershipRole.Visitor);
        var courier = await CourierAsync(f);
        var request = await RequestAsync(f, requester);
        Assert.True((await f.Service.AcceptAsync(courier, request.Id, CancellationToken.None)).IsSuccess);
        return (requester, courier, request.Id);
    }

    [Fact] // AC-F21-10
    public async Task Location_IsSharedByTheCourier_AndSeenOnlyByWhoRequested()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var (requester, courier, id) = await UnderWayAsync(f);
        var neighbor = await CourierAsync(f);
        f.Bus.Events.Clear();

        Assert.Null((await f.Service.GetCourierLocationAsync(requester, id, ct)).Value); // começa desligado

        Assert.True((await f.Service.ShareLocationAsync(courier, id, -23.761, -45.637, ct)).IsSuccess);
        Assert.True((await f.Service.ShareLocationAsync(courier, id, -23.763, -45.639, ct)).IsSuccess);

        // A exportação de quem desistiu da corrida não traz a posição de quem a pegou depois.
        Assert.NotNull(await f.Deliveries.GetOwnCourierLocationAsync(id, courier, ct));
        Assert.Null(await f.Deliveries.GetOwnCourierLocationAsync(id, neighbor, ct));

        var last = (await f.Service.GetCourierLocationAsync(requester, id, ct)).Value!;
        Assert.Equal((-23.763, -45.639), (last.Latitude, last.Longitude));
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetCourierLocationAsync(neighbor, id, ct)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetCourierLocationAsync(courier, id, ct)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.ShareLocationAsync(neighbor, id, 0, 0, ct)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.ShareLocationAsync(requester, id, 0, 0, ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.ShareLocationAsync(courier, id, 91, 0, ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.ShareLocationAsync(courier, id, 0, double.NaN, ct)).Error);
        Assert.Empty(f.Bus.Events); // mostrar onde está não avisa ninguém
    }

    [Fact] // AC-F21-11
    public async Task Location_IsErased_WhenTheCourierStops_AndWhenTheRunEnds()
    {
        var f = Create();
        var ct = CancellationToken.None;

        async Task<Guid> ErasedByAsync(Func<Guid, Guid, Guid, Task> end)
        {
            var (requester, courier, id) = await UnderWayAsync(f);
            Assert.True((await f.Service.ShareLocationAsync(courier, id, -23.761, -45.637, ct)).IsSuccess);
            await end(requester, courier, id);
            Assert.Null(await f.Deliveries.GetCourierLocationAsync(id, ct));
            return id;
        }

        await ErasedByAsync((_, courier, id) => f.Service.StopSharingLocationAsync(courier, id, ct));
        await ErasedByAsync((_, courier, id) => f.Service.ReleaseAsync(courier, id, ct));
        await ErasedByAsync((requester, _, id) => f.Service.CancelAsync(requester, id, ct));

        // Retirar não apaga; entregar apaga, e depois disso não entra outra posição.
        var (who, runner, run) = await UnderWayAsync(f);
        await f.Service.ShareLocationAsync(runner, run, -23.761, -45.637, ct);
        await f.Service.PickUpAsync(runner, run, ct);
        Assert.NotNull((await f.Service.GetCourierLocationAsync(who, run, ct)).Value);
        await f.Service.DeliverAsync(runner, run, ct);
        Assert.Null(await f.Deliveries.GetCourierLocationAsync(run, ct));
        Assert.Equal(CommunityError.Conflict, (await f.Service.ShareLocationAsync(runner, run, -23.761, -45.637, ct)).Error);
    }

    [Fact]
    public async Task ReleaseReopens_CancelWarnsTheCourier_AndOpenListHidesOwnAndBlocked()
    {
        var f = Create();
        var requester = await MemberAsync(f, MembershipRole.Resident);
        var ana = await CourierAsync(f);
        var blocked = await CourierAsync(f);
        await f.Blocks.AddAsync(new UserBlock(requester, blocked, DateTime.UtcNow), CancellationToken.None);
        var request = await RequestAsync(f, requester);

        // Quem pediu bloqueou: não vê nem é avisado.
        Assert.DoesNotContain(f.Bus.Events, e => e.RecipientUserId == blocked);
        Assert.Empty((await f.Service.ListAsync(blocked, f.TerritoryId, DeliveryScope.Open, 1, 20, CancellationToken.None)).Items);
        Assert.Empty((await f.Service.ListAsync(requester, f.TerritoryId, DeliveryScope.Open, 1, 20, CancellationToken.None)).Items);
        Assert.Single((await f.Service.ListAsync(ana, f.TerritoryId, DeliveryScope.Open, 1, 20, CancellationToken.None)).Items);

        await f.Service.AcceptAsync(ana, request.Id, CancellationToken.None);
        var released = await f.Service.ReleaseAsync(ana, request.Id, CancellationToken.None);
        Assert.Equal(DeliveryStatus.Open, released.Value!.Request.Status);
        Assert.Null(released.Value.Request.CourierUserId);
        Assert.Equal(DeliveryNotificationKind.Released, f.Bus.Events.Last().Kind);

        await f.Service.AcceptAsync(ana, request.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.CancelAsync(ana, request.Id, CancellationToken.None)).Error);
        var cancelled = await f.Service.CancelAsync(requester, request.Id, CancellationToken.None);
        Assert.Equal(DeliveryStatus.Cancelled, cancelled.Value!.Request.Status);
        var notice = f.Bus.Events.Last();
        Assert.Equal(DeliveryNotificationKind.Cancelled, notice.Kind);
        Assert.Equal(ana, notice.RecipientUserId);
    }

    [Fact]
    public async Task CourierWhoIsNoLongerResident_IsNotNotified_NorCanAccept()
    {
        var f = Create();
        var requester = await MemberAsync(f, MembershipRole.Visitor);
        // Cadastro de entregador antigo de quem hoje é só visitante (mudou de território).
        var former = await MemberAsync(f, MembershipRole.Visitor);
        await f.Deliveries.AddCourierAsync(
            new CourierProfile(Guid.NewGuid(), f.TerritoryId, former, CourierVehicle.Bicycle, true, DateTime.UtcNow, DateTime.UtcNow),
            CancellationToken.None);

        var request = await RequestAsync(f, requester);

        Assert.DoesNotContain(f.Bus.Events, e => e.RecipientUserId == former);
        var accept = await f.Service.AcceptAsync(former, request.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, accept.Error);
    }

    [Fact]
    public async Task OpenList_SkipsBlockedRequestsBeforePaging()
    {
        var f = Create();
        var courier = await CourierAsync(f);
        var blocker = await MemberAsync(f, MembershipRole.Resident);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        await f.Blocks.AddAsync(new UserBlock(blocker, courier, DateTime.UtcNow), CancellationToken.None);

        // Os pedidos de quem bloqueou não ocupam lugar na página nem empurram os outros para fora.
        for (var i = 0; i < 3; i++) await RequestAsync(f, blocker);
        for (var i = 0; i < 3; i++) await RequestAsync(f, neighbor);

        var first = await f.Service.ListAsync(courier, f.TerritoryId, DeliveryScope.Open, 1, 2, CancellationToken.None);
        var second = await f.Service.ListAsync(courier, f.TerritoryId, DeliveryScope.Open, 2, 2, CancellationToken.None);

        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.Single(second.Items);
        Assert.False(second.HasMore);
        Assert.All(first.Items.Concat(second.Items), v => Assert.Equal(neighbor, v.Request.RequesterUserId));
        Assert.Equal(3, first.Items.Concat(second.Items).Select(v => v.Request.Id).Distinct().Count());
    }

    [Fact]
    public void Notices_HaveTheRouteInTheText()
    {
        var (kind, title, body) = DeliveryNotificationHandler.BuildMessage(new DeliveryNotificationEvent(
            Guid.NewGuid(), DeliveryNotificationKind.PickedUp, Guid.NewGuid(), Guid.NewGuid(), "Padaria", "Rua 12", DateTime.UtcNow));
        Assert.Equal("delivery.pickedup", kind);
        Assert.Equal("A caminho", title);
        Assert.Contains("Padaria → Rua 12", body);
    }

    [Fact]
    public async Task TwoCouriersAcceptAtOnce_OnlyOneGetsTheDelivery()
    {
        var f = Create();
        var requester = await MemberAsync(f, MembershipRole.Visitor);
        var couriers = new List<Guid>();
        for (var i = 0; i < 6; i++) couriers.Add(await CourierAsync(f));
        var request = await RequestAsync(f, requester);
        f.Bus.Events.Clear();

        var results = await Task.WhenAll(couriers.Select(c =>
            Task.Run(() => f.Service.AcceptAsync(c, request.Id, CancellationToken.None))));

        var winner = Assert.Single(results, r => r.IsSuccess);
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.True(r.Error is CommunityError.Conflict or CommunityError.NotFound));
        var stored = await f.Deliveries.GetRequestAsync(request.Id, CancellationToken.None);
        Assert.Equal(winner.Value!.Request.CourierUserId, stored!.CourierUserId);
        // Quem pediu recebe um só aviso de aceite.
        Assert.Single(f.Bus.Events, e => e.Kind == DeliveryNotificationKind.Accepted && e.RecipientUserId == requester);
    }

    [Fact]
    public async Task OnlyTheCourierMovesTheDelivery_AndCanceledCannotBeAccepted()
    {
        var f = Create();
        var requester = await MemberAsync(f, MembershipRole.Visitor);
        var ana = await CourierAsync(f);
        var bruno = await CourierAsync(f);
        var request = await RequestAsync(f, requester);
        Assert.True((await f.Service.AcceptAsync(ana, request.Id, CancellationToken.None)).IsSuccess);

        // Outra pessoa não retira nem entrega o que não é dela.
        Assert.False((await f.Service.PickUpAsync(bruno, request.Id, CancellationToken.None)).IsSuccess);
        Assert.False((await f.Service.DeliverAsync(requester, request.Id, CancellationToken.None)).IsSuccess);
        // Entregar antes de retirar não pula etapa.
        Assert.False((await f.Service.DeliverAsync(ana, request.Id, CancellationToken.None)).IsSuccess);

        var other = await RequestAsync(f, requester);
        Assert.True((await f.Service.CancelAsync(requester, other.Id, CancellationToken.None)).IsSuccess);
        Assert.False((await f.Service.AcceptAsync(bruno, other.Id, CancellationToken.None)).IsSuccess);
    }
}
