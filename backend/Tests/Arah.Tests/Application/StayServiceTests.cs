using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Hospedagem (FASE18): quem anuncia, quem vê, pedir estadia, datas ocupadas, aceitar, recusar,
/// cancelar e os avisos.
/// </summary>
public sealed class StayServiceTests
{
    private sealed record Fixture(
        StayService Service,
        InMemoryStayRepository Repo,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryUserBlockRepository Blocks,
        InMemoryDataStore Data,
        Guid TerritoryId)
    {
        public IReadOnlyList<NotificationDispatchPayload> Dispatched =>
            Data.OutboxMessages
                .Where(m => m.Type == "notification.dispatch")
                .Select(m => JsonSerializer.Deserialize<NotificationDispatchPayload>(m.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
                .ToList();
    }

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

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
        var repo = new InMemoryStayRepository(shared);
        var service = new StayService(repo, memberships, access, users, blocks, new InMemoryUnitOfWork(), new InMemoryOutbox(data));
        return new Fixture(service, repo, memberships, blocks, data, Guid.NewGuid());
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

    private static StayListingInput Input(long price = 18_000, int maxGuests = 4, int minNights = 2,
        StayListingStatus status = StayListingStatus.Active, long cleaning = 0, bool instant = false, string? instructions = null) =>
        new("Casa caiçara à beira-mar", "Varanda de frente para o mar.", StayKind.WholeHome, maxGuests, price, minNights,
            "Sem festas.", status, cleaning, instant, instructions);

    private static async Task<StayListing> HostAsync(Fixture f, Guid host, StayListingInput? input = null)
    {
        var result = await f.Service.CreateListingAsync(host, f.TerritoryId, input ?? Input(), CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Listing;
    }

    [Fact]
    public async Task OnlyResidents_Host_AndInputIsValidated()
    {
        var f = Create();
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.CreateListingAsync(visitor, f.TerritoryId, Input(), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateListingAsync(resident, f.TerritoryId, Input(maxGuests: 0), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateListingAsync(resident, f.TerritoryId, Input(price: -1), CancellationToken.None)).Error);

        var listing = await HostAsync(f, resident);
        Assert.Equal(18_000, listing.NightlyPriceCents);

        // Visitante vê a lista e o detalhe; quem não é membro não vê nada.
        var outsider = Guid.NewGuid();
        Assert.Single((await f.Service.ListListingsAsync(visitor, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Empty((await f.Service.ListListingsAsync(outsider, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetListingAsync(outsider, listing.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Request_Accept_BooksTheNights_AndNotifiesBothSides()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host);
        var checkIn = Today.AddDays(10);

        // Regras do pedido: mínimo de noites, capacidade, a própria hospedagem.
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(ana, listing.Id, checkIn, checkIn.AddDays(1), 2, null, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(ana, listing.Id, checkIn, checkIn.AddDays(3), 5, null, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(host, listing.Id, checkIn, checkIn.AddDays(3), 2, null, CancellationToken.None)).Error);

        var asked = await f.Service.RequestAsync(ana, listing.Id, checkIn, checkIn.AddDays(3), 2, "Chegamos à tarde.", CancellationToken.None);
        Assert.True(asked.IsSuccess, asked.Message);
        Assert.Equal(54_000, asked.Value!.Request.TotalCents);
        Assert.Equal(new[] { host }, f.Dispatched.Single(d => d.Kind == "stay.requested").Recipients);

        // Um pedido esperando resposta por pessoa e hospedagem.
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.RequestAsync(ana, listing.Id, checkIn.AddDays(20), checkIn.AddDays(23), 2, null, CancellationToken.None)).Error);

        // Bia pede noites que cruzam; só quem hospeda responde.
        var other = await f.Service.RequestAsync(bia, listing.Id, checkIn.AddDays(2), checkIn.AddDays(5), 1, null, CancellationToken.None);
        Assert.True(other.IsSuccess, other.Message);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.AcceptAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);

        var accepted = await f.Service.AcceptAsync(host, asked.Value.Request.Id, CancellationToken.None);
        Assert.Equal(StayRequestStatus.Accepted, accepted.Value!.Request.Status);
        Assert.Equal(new[] { ana }, f.Dispatched.Single(d => d.Kind == "stay.accepted").Recipients);

        // As noites ficam ocupadas: aceitar o outro pedido e pedir de novo as mesmas datas dá 409.
        Assert.Equal(CommunityError.Conflict, (await f.Service.AcceptAsync(host, other.Value!.Request.Id, CancellationToken.None)).Error);
        var booked = (await f.Service.GetListingAsync(bia, listing.Id, CancellationToken.None)).Value!.Booked;
        Assert.Equal(new StayBookedRange(checkIn, checkIn.AddDays(3)), Assert.Single(booked));
        // A saída de um é a entrada do outro: não cruza.
        var next = await f.Service.RequestAsync(bia, listing.Id, checkIn.AddDays(3), checkIn.AddDays(5), 1, null, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, next.Error); // Bia ainda tem um pedido esperando.

        var declined = await f.Service.DeclineAsync(host, other.Value.Request.Id, CancellationToken.None);
        Assert.Equal(StayRequestStatus.Declined, declined.Value!.Request.Status);
        Assert.True((await f.Service.RequestAsync(bia, listing.Id, checkIn.AddDays(3), checkIn.AddDays(5), 1, null, CancellationToken.None)).IsSuccess);

        // Listas de cada lado.
        Assert.Single((await f.Service.ListRequestsAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Equal(3, (await f.Service.ListRequestsAsync(host, f.TerritoryId, true, 1, 20, CancellationToken.None)).Items.Count);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetRequestAsync(bia, asked.Value.Request.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Cancel_FreesTheNights_AndTellsTheOtherSide()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);
        var checkIn = Today.AddDays(5);

        var asked = await f.Service.RequestAsync(ana, listing.Id, checkIn, checkIn.AddDays(2), 2, null, CancellationToken.None);
        await f.Service.AcceptAsync(host, asked.Value!.Request.Id, CancellationToken.None);

        var cancelled = await f.Service.CancelAsync(ana, asked.Value.Request.Id, CancellationToken.None);
        Assert.Equal(StayRequestStatus.Cancelled, cancelled.Value!.Request.Status);
        Assert.Equal(new[] { host }, f.Dispatched.Single(d => d.Kind == "stay.cancelled").Recipients);
        Assert.Empty((await f.Service.GetListingAsync(host, listing.Id, CancellationToken.None)).Value!.Booked);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CancelAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict, (await f.Service.AcceptAsync(host, asked.Value.Request.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Paused_And_Blocked_HideTheStay()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var blocked = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);
        await f.Blocks.AddAsync(new UserBlock(host, blocked, DateTime.UtcNow), CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden,
            (await f.Service.RequestAsync(blocked, listing.Id, Today.AddDays(3), Today.AddDays(6), 1, null, CancellationToken.None)).Error);

        // Quem a pessoa bloqueou some da lista dela, antes de paginar.
        await f.Blocks.AddAsync(new UserBlock(ana, host, DateTime.UtcNow), CancellationToken.None);
        Assert.Empty((await f.Service.ListListingsAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);

        var other = await MemberAsync(f, MembershipRole.Visitor);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.UpdateListingAsync(other, listing.Id, Input(), CancellationToken.None)).Error);
        var paused = await f.Service.UpdateListingAsync(host, listing.Id, Input(status: StayListingStatus.Paused), CancellationToken.None);
        Assert.Equal(StayListingStatus.Paused, paused.Value!.Listing.Status);
        Assert.Equal(CommunityError.NotFound, (await f.Service.UpdateListingAsync(other, listing.Id, Input(), CancellationToken.None)).Error);
        Assert.Empty((await f.Service.ListListingsAsync(other, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Single((await f.Service.ListListingsAsync(host, f.TerritoryId, true, 1, 20, CancellationToken.None)).Items);
        Assert.Equal(CommunityError.NotFound,
            (await f.Service.RequestAsync(other, listing.Id, Today.AddDays(3), Today.AddDays(6), 1, null, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task EndedStay_CannotBeAccepted_AndStatusChangeKeepsTheContent()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);

        // Pedido que ficou esperando até depois da saída.
        var now = DateTime.UtcNow;
        var old = new StayRequest(Guid.NewGuid(), listing.Id, f.TerritoryId, host, ana, Today.AddDays(-5), Today.AddDays(-2), 2,
            "", listing.NightlyPriceCents, StayRequestStatus.Pending, now, now);
        await f.Repo.TryCreateRequestAsync(old, _ => null, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, (await f.Service.AcceptAsync(host, old.Id, CancellationToken.None)).Error);
        Assert.Equal(StayRequestStatus.Declined, (await f.Service.DeclineAsync(host, old.Id, CancellationToken.None)).Value!.Request.Status);

        // Edição feita em outro aparelho continua depois de pausar e reativar.
        await f.Service.UpdateListingAsync(host, listing.Id, Input(price: 25_000), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden,
            (await f.Service.SetListingStatusAsync(ana, listing.Id, StayListingStatus.Paused, CancellationToken.None)).Error);
        var paused = await f.Service.SetListingStatusAsync(host, listing.Id, StayListingStatus.Paused, CancellationToken.None);
        Assert.Equal(StayListingStatus.Paused, paused.Value!.Listing.Status);
        Assert.Equal(25_000, paused.Value.Listing.NightlyPriceCents);
        var resumed = await f.Service.SetListingStatusAsync(host, listing.Id, StayListingStatus.Active, CancellationToken.None);
        Assert.Equal(StayListingStatus.Active, resumed.Value!.Listing.Status);
    }

    [Fact]
    public async Task InstantBook_ConfirmsRightAway_WithTheCleaningFee()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host, Input(cleaning: 6_000, instant: true));
        var checkIn = Today.AddDays(7);

        var booked = await f.Service.RequestAsync(ana, listing.Id, checkIn, checkIn.AddDays(2), 2, null, CancellationToken.None);

        Assert.Equal(StayRequestStatus.Accepted, booked.Value!.Request.Status);
        Assert.Equal(6_000, booked.Value.Request.CleaningFeeCents);
        Assert.Equal(2 * 18_000 + 6_000, booked.Value.Request.TotalCents);
        Assert.Equal(new[] { host }, f.Dispatched.Single(d => d.Kind == "stay.booked").Recipients);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.RequestAsync(bia, listing.Id, checkIn.AddDays(1), checkIn.AddDays(3), 1, null, CancellationToken.None)).Error);

        // Mudar a taxa depois não muda o que já foi combinado.
        await f.Service.UpdateListingAsync(host, listing.Id, Input(cleaning: 9_000, instant: true), CancellationToken.None);
        Assert.Equal(6_000, (await f.Service.GetRequestAsync(ana, booked.Value.Request.Id, CancellationToken.None)).Value!.Request.CleaningFeeCents);
    }

    [Fact]
    public async Task CheckInAndOut_ThroughTheApp_WithPrivateInstructions()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host, Input(instructions: "Chave no vaso azul. Wi-Fi: maresia2026"));

        // Estadia que começa hoje; antes de aceitar, o hóspede não vê as instruções nem faz check-in.
        var asked = await f.Service.RequestAsync(ana, listing.Id, Today, Today.AddDays(2), 2, null, CancellationToken.None);
        Assert.Null(asked.Value!.CheckInInstructions);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CheckInAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);

        var accepted = await f.Service.AcceptAsync(host, asked.Value.Request.Id, CancellationToken.None);
        Assert.Equal("Chave no vaso azul. Wi-Fi: maresia2026", (await f.Service.GetRequestAsync(ana, accepted.Value!.Request.Id, CancellationToken.None)).Value!.CheckInInstructions);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CheckOutAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.CheckInAsync(host, asked.Value.Request.Id, CancellationToken.None)).Error);

        var inStay = await f.Service.CheckInAsync(ana, asked.Value.Request.Id, CancellationToken.None);
        Assert.NotNull(inStay.Value!.Request.CheckedInAtUtc);
        Assert.Equal(new[] { host }, f.Dispatched.Single(d => d.Kind == "stay.checkedin").Recipients);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CheckInAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CancelAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);

        var done = await f.Service.CheckOutAsync(host, asked.Value.Request.Id, CancellationToken.None);
        Assert.NotNull(done.Value!.Request.CheckedOutAtUtc);
        Assert.Equal(new[] { ana }, f.Dispatched.Single(d => d.Kind == "stay.checkedout").Recipients);
        Assert.Null(done.Value.Request.CanSeeCheckInInstructions(Today) ? "visible" : null);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CheckOutAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task InstantBookingsForTheSameNightsAtOnce_OnlyOneIsConfirmed()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var guests = new List<Guid>();
        for (var i = 0; i < 6; i++) guests.Add(await MemberAsync(f, MembershipRole.Visitor));
        var listing = await HostAsync(f, host, Input(instant: true));
        var checkIn = Today.AddDays(14);

        var results = await Task.WhenAll(guests.Select(g =>
            Task.Run(() => f.Service.RequestAsync(g, listing.Id, checkIn, checkIn.AddDays(2), 1, null, CancellationToken.None))));

        Assert.Single(results, r => r.IsSuccess && r.Value!.Request.Status == StayRequestStatus.Accepted);
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal(CommunityError.Conflict, r.Error));
        var booked = (await f.Service.GetListingAsync(host, listing.Id, CancellationToken.None)).Value!.Booked;
        Assert.Single(booked);
    }

    [Fact]
    public async Task HostAcceptsOverlappingRequestsAtOnce_OnlyOneHoldsTheNights()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host);
        var checkIn = Today.AddDays(20);
        var requests = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var guest = await MemberAsync(f, MembershipRole.Visitor);
            var asked = await f.Service.RequestAsync(guest, listing.Id, checkIn.AddDays(i % 2), checkIn.AddDays(3 + i % 2), 1, null, CancellationToken.None);
            Assert.True(asked.IsSuccess, asked.Message);
            requests.Add(asked.Value!.Request.Id);
        }

        var results = await Task.WhenAll(requests.Select(id =>
            Task.Run(() => f.Service.AcceptAsync(host, id, CancellationToken.None))));

        Assert.Single(results, r => r.IsSuccess);
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal(CommunityError.Conflict, r.Error));
    }

    [Fact]
    public async Task Requests_AreRefusedForThePastTooFarAheadOrAPausedStay()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);

        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(ana, listing.Id, Today.AddDays(-5), Today.AddDays(-2), 1, null, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(ana, listing.Id, Today.AddDays(3000), Today.AddDays(3003), 1, null, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.RequestAsync(ana, listing.Id, Today.AddDays(5), Today.AddDays(5), 1, null, CancellationToken.None)).Error);

        await f.Service.SetListingStatusAsync(host, listing.Id, StayListingStatus.Paused, CancellationToken.None);
        Assert.False((await f.Service.RequestAsync(ana, listing.Id, Today.AddDays(5), Today.AddDays(8), 1, null, CancellationToken.None)).IsSuccess);
    }
}
