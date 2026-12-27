using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Stays;
using Arah.Domain.Users;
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
        InMemoryUserRepository Users,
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
        return new Fixture(service, repo, memberships, blocks, data, users, Guid.NewGuid());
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

    // AC-F18-11
    [Fact]
    public async Task BlockedDates_LookTaken_AndReceiveNoRequest_UntilFreed()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host, Input(instant: true));
        var from = Today.AddDays(10);

        var blocked = await f.Service.BlockDatesAsync(host, listing.Id, from, from.AddDays(5), CancellationToken.None);

        Assert.True(blocked.IsSuccess, blocked.Message);
        var block = Assert.Single(blocked.Value!.Blocks!);
        Assert.Equal((from, from.AddDays(5)), (block.From, block.To));

        // Quem se hospeda vê as noites ocupadas, sem saber que foi bloqueio.
        var seen = (await f.Service.GetListingAsync(ana, listing.Id, CancellationToken.None)).Value!;
        Assert.Equal(new StayBookedRange(from, from.AddDays(5)), Assert.Single(seen.Booked));
        Assert.Null(seen.Blocks);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.RequestAsync(ana, listing.Id, from.AddDays(4), from.AddDays(7), 1, null, CancellationToken.None)).Error);

        var freed = await f.Service.UnblockDatesAsync(host, listing.Id, block.Id, CancellationToken.None);
        Assert.Empty(freed.Value!.Booked);
        Assert.Equal(CommunityError.NotFound, (await f.Service.UnblockDatesAsync(host, listing.Id, block.Id, CancellationToken.None)).Error);
        Assert.True((await f.Service.RequestAsync(ana, listing.Id, from.AddDays(4), from.AddDays(7), 1, null, CancellationToken.None)).IsSuccess);
    }

    // AC-F18-11
    [Fact]
    public async Task BlockedDates_NeighborNightsStayFree_AndOverlappingPeriodsBecomeOne()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host, Input(instant: true));
        var from = Today.AddDays(10);

        await f.Service.BlockDatesAsync(host, listing.Id, from, from.AddDays(3), CancellationToken.None);
        await f.Service.BlockDatesAsync(host, listing.Id, from.AddDays(8), from.AddDays(10), CancellationToken.None);
        // Repetir não duplica; esticar por cima dos dois junta tudo num período só.
        var repeated = await f.Service.BlockDatesAsync(host, listing.Id, from, from.AddDays(3), CancellationToken.None);
        Assert.Equal(2, repeated.Value!.Blocks!.Count);
        var merged = await f.Service.BlockDatesAsync(host, listing.Id, from.AddDays(2), from.AddDays(9), CancellationToken.None);
        var block = Assert.Single(merged.Value!.Blocks!);
        Assert.Equal((from, from.AddDays(10)), (block.From, block.To));

        // Sair no dia em que o bloqueio começa e entrar no dia em que ele termina não cruza.
        Assert.True((await f.Service.RequestAsync(ana, listing.Id, from.AddDays(-2), from, 1, null, CancellationToken.None)).IsSuccess);
        Assert.True((await f.Service.RequestAsync(ana, listing.Id, from.AddDays(10), from.AddDays(12), 1, null, CancellationToken.None)).IsSuccess);
    }

    // AC-F18-12
    [Fact]
    public async Task BlockingDates_KeepsAcceptedStays_AndHoldsPendingRequests()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);
        var from = Today.AddDays(10);
        var accepted = await f.Service.RequestAsync(ana, listing.Id, from, from.AddDays(3), 1, null, CancellationToken.None);
        await f.Service.AcceptAsync(host, accepted.Value!.Request.Id, CancellationToken.None);
        var waiting = await f.Service.RequestAsync(bia, listing.Id, from.AddDays(5), from.AddDays(8), 1, null, CancellationToken.None);

        // Noites de uma estadia aceita: primeiro se resolve com o hóspede.
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.BlockDatesAsync(host, listing.Id, from.AddDays(2), from.AddDays(6), CancellationToken.None)).Error);

        var blocked = await f.Service.BlockDatesAsync(host, listing.Id, from.AddDays(3), from.AddDays(6), CancellationToken.None);
        Assert.Equal(
            new[] { new StayBookedRange(from, from.AddDays(3)), new StayBookedRange(from.AddDays(3), from.AddDays(6)) },
            blocked.Value!.Booked);

        // O pedido que esperava continua esperando, mas só pode ser aceito depois de liberar.
        Assert.Equal(CommunityError.Conflict, (await f.Service.AcceptAsync(host, waiting.Value!.Request.Id, CancellationToken.None)).Error);
        Assert.Equal(StayRequestStatus.Pending,
            (await f.Service.GetRequestAsync(bia, waiting.Value.Request.Id, CancellationToken.None)).Value!.Request.Status);
        await f.Service.UnblockDatesAsync(host, listing.Id, Assert.Single(blocked.Value.Blocks!).Id, CancellationToken.None);
        Assert.True((await f.Service.AcceptAsync(host, waiting.Value.Request.Id, CancellationToken.None)).IsSuccess);
    }

    // AC-F18-12
    [Fact]
    public async Task OnlyTheHost_BlocksDates_WithinTheCalendar()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host);
        var other = await HostAsync(f, ana);
        var from = Today.AddDays(10);
        Task<CommunityResult<StayListingView>> Block(Guid who, DateOnly start, DateOnly end) =>
            f.Service.BlockDatesAsync(who, listing.Id, start, end, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, (await Block(ana, from, from.AddDays(2))).Error);
        Assert.Equal(CommunityError.NotFound, (await Block(Guid.NewGuid(), from, from.AddDays(2))).Error);
        Assert.Equal(CommunityError.Invalid, (await Block(host, from, from)).Error);
        Assert.Equal(CommunityError.Invalid, (await Block(host, from, from.AddDays(-1))).Error);
        Assert.Equal(CommunityError.Invalid, (await Block(host, Today.AddDays(-5), from)).Error);
        Assert.Equal(CommunityError.Invalid, (await Block(host, Today.AddDays(StayService.MaxDaysAhead + 5), Today.AddDays(StayService.MaxDaysAhead + 6))).Error);
        Assert.Equal(CommunityError.Invalid, (await Block(host, from, from.AddDays(StayService.MaxBlockedNights + 1))).Error);

        // Nem quem hospeda em outro lugar libera, nem o bloqueio de uma hospedagem sai pela outra.
        var block = Assert.Single((await Block(host, from, from.AddDays(StayService.MaxBlockedNights))).Value!.Blocks!);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.UnblockDatesAsync(ana, listing.Id, block.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.UnblockDatesAsync(ana, other.Id, block.Id, CancellationToken.None)).Error);
        Assert.Single((await f.Service.GetListingAsync(host, listing.Id, CancellationToken.None)).Value!.Blocks!);
    }

    // AC-F18-14
    [Fact]
    public async Task ExactPoint_IsForTheHostAndTheAcceptedGuest_UntilCheckOut()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var listing = await HostAsync(f, host);
        var point = new StayPointInput(-23.7628, -45.6369, 800);

        var marked = await f.Service.SetLocationAsync(host, listing.Id, point, CancellationToken.None);

        Assert.True(marked.IsSuccess, marked.Message);
        Assert.Equal((-23.7628, -45.6369, 800), (marked.Value!.Listing.Location!.Latitude, marked.Value.Listing.Location.Longitude, marked.Value.Listing.Location.RadiusMeters));
        var asked = await f.Service.RequestAsync(ana, listing.Id, Today, Today.AddDays(2), 1, null, CancellationToken.None);
        Assert.Null(asked.Value!.ExactLocation);
        await f.Service.AcceptAsync(host, asked.Value.Request.Id, CancellationToken.None);
        async Task<StayLocation?> SeenByGuestAsync() =>
            (await f.Service.GetRequestAsync(ana, asked.Value.Request.Id, CancellationToken.None)).Value!.ExactLocation;
        Assert.Equal(-23.7628, (await SeenByGuestAsync())!.Latitude);
        await f.Service.CheckInAsync(ana, asked.Value.Request.Id, CancellationToken.None);
        await f.Service.CheckOutAsync(ana, asked.Value.Request.Id, CancellationToken.None);
        Assert.Null(await SeenByGuestAsync());
    }

    // AC-F18-14
    [Fact]
    public void ExactPoint_ExpiresOnTheDayAfterCheckOut_EvenIfNobodyRecordsIt()
    {
        var now = DateTime.UtcNow;
        var request = new StayRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Today, Today.AddDays(2), 1, "", 18_000, StayRequestStatus.Accepted, now, now);

        Assert.True(request.CanSeeExactLocation(Today.AddDays(2)));
        Assert.False(request.CanSeeExactLocation(Today.AddDays(3)));
    }

    // AC-F18-14
    [Fact]
    public async Task Location_IsOnlyTheHosts_SurvivesEdits_AndTheRegionIsNotDrawnAgain()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host);
        var point = new StayPointInput(-23.7628, -45.6369, 500);
        Task<CommunityResult<StayListingView>> Mark(Guid who, StayPointInput? p) => f.Service.SetLocationAsync(who, listing.Id, p, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, (await Mark(ana, point)).Error);
        Assert.Equal(CommunityError.Invalid, (await Mark(host, point with { Latitude = 95 })).Error);
        Assert.Equal(CommunityError.Invalid, (await Mark(host, point with { Latitude = double.NaN })).Error);
        Assert.Equal(CommunityError.Invalid, (await Mark(host, point with { RadiusMeters = 100 })).Error);
        Assert.Equal(CommunityError.Invalid, (await Mark(host, point with { RadiusMeters = 5_000 })).Error);

        var first = (await Mark(host, point)).Value!.Listing.Location;
        Assert.Equal(first, (await Mark(host, point)).Value!.Listing.Location);
        var edited = await f.Service.UpdateListingAsync(host, listing.Id, Input(price: 30_000), CancellationToken.None);
        Assert.Equal(first, edited.Value!.Listing.Location);
        Assert.NotEqual(first, (await Mark(host, point with { RadiusMeters = 1_000 })).Value!.Listing.Location);
        Assert.Null((await Mark(host, null)).Value!.Listing.Location);
    }

    // AC-F18-14
    [Fact]
    public async Task Location_ReadBeforeTheAccountLeft_IsNotWrittenBack()
    {
        var f = Create();
        var listing = await HostAsync(f, await MemberAsync(f, MembershipRole.Resident));
        var seen = listing.UpdatedAtUtc;

        // Mesmo sem ponto para tirar, a saída da conta invalida o que foi lido antes.
        await f.Repo.ClearLocationAsync(listing.Id, seen.AddSeconds(1), CancellationToken.None);

        Assert.False(await f.Repo.TrySetLocationAsync(
            listing.Id, StayLocation.Mark(-23.76, -45.63, 500), seen, seen.AddSeconds(2), CancellationToken.None));
        Assert.Null((await f.Repo.GetListingAsync(listing.Id, CancellationToken.None))!.Location);
    }

    // AC-F18-15
    [Fact]
    public async Task SearchByArea_UsesTheRegion_NeverTheExactPoint()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var near = await HostAsync(f, host);
        var far = await HostAsync(f, host);
        await HostAsync(f, host); // sem ponto: só na lista
        // Região sorteada longe do ponto de propósito.
        var region = new StayLocation(-23.7600, -45.6300, 500, -23.7640, -45.6300);
        await f.Repo.TrySetLocationAsync(near.Id, region, near.UpdatedAtUtc, DateTime.UtcNow, CancellationToken.None);
        await f.Repo.TrySetLocationAsync(far.Id, StayLocation.Mark(-22.59, -46.52, 500), far.UpdatedAtUtc, DateTime.UtcNow, CancellationToken.None);
        async Task<IEnumerable<Guid>> SearchAsync(StayArea? area) =>
            (await f.Service.ListListingsAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None, new StaySearch(area))).Items.Select(i => i.Listing.Id);

        Assert.Equal(near.Id, Assert.Single(await SearchAsync(new StayArea(-23.7650, -45.64, -23.7630, -45.62))));
        Assert.Empty(await SearchAsync(new StayArea(-23.7610, -45.64, -23.7590, -45.62)));
        Assert.Equal(3, (await SearchAsync(null)).Count());
    }

    // AC-F18-17
    [Fact]
    public async Task SearchByDatesAndGuests_BringsOnlyWhatCanBeBooked()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Visitor);
        var free = await HostAsync(f, host);
        var taken = await HostAsync(f, host);
        var blocked = await HostAsync(f, host);
        var (from, to) = (Today.AddDays(20), Today.AddDays(23));
        var asked = await f.Service.RequestAsync(ana, taken.Id, from.AddDays(2), from.AddDays(5), 1, null, CancellationToken.None);
        async Task<Guid[]> SearchAsync(DateOnly? checkIn, DateOnly? checkOut, int? guests = null) =>
            (await f.Service.ListListingsAsync(bia, f.TerritoryId, false, 1, 20, CancellationToken.None,
                new StaySearch(null, checkIn, checkOut, guests))).Items.Select(i => i.Listing.Id).ToArray();

        // Pedido que ainda espera resposta não ocupa as noites.
        Assert.Equal(3, (await SearchAsync(from, to)).Length);
        await f.Service.AcceptAsync(host, asked.Value!.Request.Id, CancellationToken.None);
        await f.Service.BlockDatesAsync(host, blocked.Id, from, from.AddDays(1), CancellationToken.None);

        Assert.Equal(free.Id, Assert.Single(await SearchAsync(from, to)));
        Assert.Equal(3, (await SearchAsync(null, null)).Length);
        Assert.Equal(3, (await SearchAsync(null, null, free.MaxGuests)).Length);
        Assert.Empty(await SearchAsync(null, null, free.MaxGuests + 1));
        Assert.Empty(await SearchAsync(from, from.AddDays(1)));
    }

    // AC-F18-17
    [Fact]
    public void Search_RefusesHalfDatesTooManyNightsAndImpossibleGroups()
    {
        Assert.Null(StaySearch.Create(null, null, null, null, Today).Error);
        Assert.Null(StaySearch.Create(null, Today, Today.AddDays(60), 30, Today).Error);
        Assert.NotNull(StaySearch.Create(null, Today, null, null, Today).Error);
        Assert.Null(StaySearch.Create(null, Today.AddDays(-1), Today.AddDays(1), null, Today).Error);
        Assert.NotNull(StaySearch.Create(null, Today.AddDays(-2), Today.AddDays(1), null, Today).Error);
        Assert.NotNull(StaySearch.Create(null, null, Today, null, Today).Error);
        Assert.NotNull(StaySearch.Create(null, Today, Today, null, Today).Error);
        Assert.NotNull(StaySearch.Create(null, Today, Today.AddDays(61), null, Today).Error);
        Assert.NotNull(StaySearch.Create(null, null, null, 0, Today).Error);
        Assert.NotNull(StaySearch.Create(null, null, null, 31, Today).Error);
    }

    // AC-F18-19
    [Fact]
    public async Task SearchByAmenities_BringsOnlyStaysThatHaveAllOfThem()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var both = await HostAsync(f, host, Input() with { Amenities = StayAmenities.Wifi | StayAmenities.PetsAllowed });
        var wifi = await HostAsync(f, host, Input() with { Amenities = StayAmenities.Wifi });
        var none = await HostAsync(f, host);
        async Task<Guid[]> SearchAsync(StayAmenities wanted) =>
            (await f.Service.ListListingsAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None,
                new StaySearch(Amenities: wanted))).Items.Select(i => i.Listing.Id).ToArray();

        Assert.Equal(StayAmenities.None, none.Amenities);
        Assert.Equal(both.Id, Assert.Single(await SearchAsync(StayAmenities.Wifi | StayAmenities.PetsAllowed)));
        Assert.Equal(new[] { both.Id, wifi.Id }.Order(), (await SearchAsync(StayAmenities.Wifi)).Order());
        Assert.Empty(await SearchAsync(StayAmenities.Kitchen));
        Assert.Equal(3, (await SearchAsync(StayAmenities.None)).Length);
    }

    // AC-F18-19
    [Fact]
    public async Task EditingWithoutAmenities_KeepsThem_AndNoneClearsThem()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host, Input() with { Amenities = StayAmenities.Kitchen | StayAmenities.Parking });
        async Task<CommunityResult<StayListingView>> EditAsync(StayAmenities? amenities) =>
            await f.Service.UpdateListingAsync(host, listing.Id, Input(price: 20_000) with { Amenities = amenities }, CancellationToken.None);

        var kept = (await EditAsync(null)).Value!.Listing;
        Assert.Equal((20_000L, StayAmenities.Kitchen | StayAmenities.Parking), (kept.NightlyPriceCents, kept.Amenities));
        Assert.Equal(StayAmenities.Wifi, (await EditAsync(StayAmenities.Wifi)).Value!.Listing.Amenities);
        Assert.Equal(CommunityError.Invalid, (await EditAsync((StayAmenities)1024)).Error);
        Assert.Equal(StayAmenities.None, (await EditAsync(StayAmenities.None)).Value!.Listing.Amenities);
    }

    // AC-F18-27
    [Fact]
    public async Task InstantRules_OnlyAcceptWhatMeetsThem_AndTheRestWaitsForTheHost()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var listing = await HostAsync(f, host, Input(instant: true) with { InstantMaxNights = 5, InstantMinNoticeDays = 3 });
        async Task<StayRequestStatus> AskAsync(int inDays, int nights, Guid? guest = null) => (await f.Service.RequestAsync(
            guest ?? await MemberAsync(f, MembershipRole.Visitor), listing.Id, Today.AddDays(inDays), Today.AddDays(inDays + nights), 1, null,
            CancellationToken.None)).Value!.Request.Status;

        Assert.Equal(StayRequestStatus.Accepted, await AskAsync(inDays: 10, nights: 5));
        Assert.Equal(StayRequestStatus.Pending, await AskAsync(inDays: 20, nights: 6));
        Assert.Equal(StayRequestStatus.Pending, await AskAsync(inDays: 1, nights: 2));
        Assert.Equal(1, f.Dispatched.Count(d => d.Kind == "stay.booked"));
        Assert.Equal(2, f.Dispatched.Count(d => d.Kind == "stay.requested"));

        // Um app antigo edita sem mandar as regras: ficam. Depois, só quem tem a identidade verificada.
        async Task<StayInstantRules> EditAsync(StayListingInput input) =>
            (await f.Service.UpdateListingAsync(host, listing.Id, input, CancellationToken.None)).Value!.Listing.InstantRules;
        Assert.Equal(new StayInstantRules(5, 3, false), await EditAsync(Input(instant: true)));
        await EditAsync(Input(instant: true) with { InstantMaxNights = 0, InstantMinNoticeDays = 0, InstantVerifiedGuestsOnly = true });
        var verified = await MemberAsync(f, MembershipRole.Visitor);
        var person = new User(verified, "Ana", "ana@example.com", "123.456.789-00", null, null, null, "teste", "ana", DateTime.UtcNow);
        person.UpdateIdentityVerification(UserIdentityVerificationStatus.Verified, DateTime.UtcNow);
        await f.Users.AddAsync(person, CancellationToken.None);

        Assert.Equal(StayRequestStatus.Pending, await AskAsync(inDays: 30, nights: 2));
        Assert.Equal(StayRequestStatus.Accepted, await AskAsync(inDays: 30, nights: 2, verified));
        Assert.Equal(CommunityError.Invalid, (await f.Service.UpdateListingAsync(
            host, listing.Id, Input(instant: true) with { InstantMaxNights = 61 }, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task LongestInstantNotice_StillLeavesDaysToBook()
    {
        var f = Create();
        var listing = await HostAsync(f, await MemberAsync(f, MembershipRole.Resident),
            Input(instant: true) with { InstantMinNoticeDays = StayInstantRules.MaxNoticeDays });
        var checkIn = Today.AddDays(StayInstantRules.MaxNoticeDays);

        var asked = await f.Service.RequestAsync(
            await MemberAsync(f, MembershipRole.Visitor), listing.Id, checkIn, checkIn.AddDays(2), 1, null, CancellationToken.None);

        Assert.Equal(StayRequestStatus.Accepted, asked.Value!.Request.Status);
    }

    // AC-F18-25
    [Fact]
    public async Task LongStay_IsAskedAtItsPrice_AndKeepsItWhenTheListingChanges()
    {
        var f = Create();
        var host = await MemberAsync(f, MembershipRole.Resident);
        var (ana, bia) = (await MemberAsync(f, MembershipRole.Visitor), await MemberAsync(f, MembershipRole.Visitor));
        var listing = await HostAsync(f, host, Input() with { WeekNightlyPriceCents = 15_000, MonthNightlyPriceCents = 11_000 });
        async Task<StayRequest> AskAsync(Guid guest, int inDays, int nights) => (await f.Service.RequestAsync(
            guest, listing.Id, Today.AddDays(inDays), Today.AddDays(inDays + nights), 1, null, CancellationToken.None)).Value!.Request;

        Assert.Equal(7 * 15_000, (await AskAsync(ana, 10, 7)).TotalCents);
        var month = await AskAsync(bia, 30, 28);
        Assert.Equal(11_000, month.NightlyPriceCents);

        // Um app antigo edita sem mandar os preços: ficam. Zero tira só aquele.
        async Task<StayListing> EditAsync(long? week, long? month) => (await f.Service.UpdateListingAsync(host, listing.Id,
            Input() with { WeekNightlyPriceCents = week, MonthNightlyPriceCents = month }, CancellationToken.None)).Value!.Listing;
        Assert.Equal(new StayLongStayPrices(15_000, 11_000), (await EditAsync(null, null)).LongStayPrices);
        Assert.Equal(new StayLongStayPrices(15_000, null), (await EditAsync(null, 0)).LongStayPrices);
        Assert.Equal(11_000, (await f.Service.GetRequestAsync(bia, month.Id, CancellationToken.None)).Value!.Request.NightlyPriceCents);

        foreach (var price in new[] { 18_000L, 20_000L, -1L })
        {
            var wrong = Input() with { WeekNightlyPriceCents = price };
            Assert.Equal(CommunityError.Invalid, (await f.Service.UpdateListingAsync(host, listing.Id, wrong, CancellationToken.None)).Error);
            Assert.Equal(CommunityError.Invalid, (await f.Service.CreateListingAsync(host, f.TerritoryId, wrong, CancellationToken.None)).Error);
        }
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
