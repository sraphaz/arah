using Arah.Application.Events;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Demands;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Demandas e ofertas (FASE19): quem pode pedir, quem vê, quem oferece,
/// e o que acontece ao aceitar, recusar, desistir, cancelar e concluir.
/// </summary>
public sealed class DemandServiceTests
{
    private sealed class CapturingEventBus : IEventBus
    {
        public List<DemandNotificationEvent> Events { get; } = new();

        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is DemandNotificationEvent e) Events.Add(e);
            return Task.CompletedTask;
        }
    }

    private sealed record Fixture(
        DemandService Service,
        InMemoryDemandRepository Repository,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryUserBlockRepository Blocks,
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
        var repository = new InMemoryDemandRepository(shared);
        var service = new DemandService(
            repository, memberships, access, users, blocks, new InMemoryUnitOfWork(), bus);
        return new Fixture(service, repository, memberships, blocks, bus, Guid.NewGuid());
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

    private static async Task<Demand> DemandAsync(Fixture f, Guid creator, DemandVisibility visibility = DemandVisibility.Public)
    {
        var result = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Service, "Conserto de bicicleta", "Pneu furado", "Consertos",
                5_000, null, visibility),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    private static Task<CommunityResult<DemandOffer>> OfferAsync(Fixture f, Guid userId, Guid demandId, long? price = 4_000) =>
        f.Service.OfferAsync(userId, demandId, new CreateOfferInput("Conserto hoje à tarde", price, "hoje"), CancellationToken.None);

    private static async Task<Demand> PostAsync(Fixture f, Guid creator, DemandDirection direction, string title,
        DemandVisibility visibility = DemandVisibility.Public)
    {
        var result = await f.Service.CreateAsync(creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Service, title, null, null, null, null, visibility, direction),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    [Fact]
    public async Task NewNeed_TellsWhoOffersSomethingSimilar_OnceEach()
    {
        var f = Create();
        var (asks, repairs, bakes) = (await MemberAsync(f, MembershipRole.Resident), await MemberAsync(f, MembershipRole.Resident),
            await MemberAsync(f, MembershipRole.Resident));
        await PostAsync(f, repairs, DemandDirection.Offer, "Faço conserto de bicicletas");
        await PostAsync(f, repairs, DemandDirection.Offer, "Conserto de eletrodomésticos");
        await PostAsync(f, bakes, DemandDirection.Offer, "Pão de fermentação natural");
        await PostAsync(f, asks, DemandDirection.Offer, "Bicicleta usada");

        var need = await PostAsync(f, asks, DemandDirection.Need, "Preciso de conserto de bicicleta");

        var notice = Assert.Single(f.Bus.Events, e => e.Kind == DemandNotificationKind.NeedMatchesOffer);
        Assert.Equal(repairs, notice.RecipientUserId);
        Assert.Equal(need.Id, notice.DemandId);
    }

    [Fact]
    public void NewNeed_StopsAtThreeNoticesADay()
    {
        var now = DateTime.UtcNow;
        UserNotification Notice(string kind, double hoursAgo) =>
            new(Guid.NewGuid(), Guid.NewGuid(), "t", null, kind, null, now.AddHours(-hoursAgo), null, null);
        const string match = DemandNotificationHandler.NeedMatchKind;

        Assert.False(DemandNotificationHandler.ReachedDailyMatchLimit(
            new[] { Notice(match, 1), Notice(match, 2), Notice(match, 30), Notice("demand.offer.received", 1) }, now));
        Assert.True(DemandNotificationHandler.ReachedDailyMatchLimit(
            new[] { Notice(match, 1), Notice(match, 2), Notice(match, 23) }, now));
    }

    [Fact]
    public async Task NewNeed_DoesNotTellBlockedPeople()
    {
        var f = Create();
        var (asks, blocked, blocks) = (await MemberAsync(f, MembershipRole.Resident), await MemberAsync(f, MembershipRole.Resident),
            await MemberAsync(f, MembershipRole.Resident));
        await PostAsync(f, blocked, DemandDirection.Offer, "Conserto de bicicletas");
        await PostAsync(f, blocks, DemandDirection.Offer, "Conserto de bicicletas");
        await f.Blocks.AddAsync(new UserBlock(asks, blocked, DateTime.UtcNow), CancellationToken.None);
        await f.Blocks.AddAsync(new UserBlock(blocks, asks, DateTime.UtcNow), CancellationToken.None);

        await PostAsync(f, asks, DemandDirection.Need, "Conserto de bicicleta");

        Assert.DoesNotContain(f.Bus.Events, e => e.Kind == DemandNotificationKind.NeedMatchesOffer);
    }

    [Fact]
    public async Task OnlyVerifiedResidents_CreateDemands()
    {
        var f = Create();
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        var result = await f.Service.CreateAsync(
            visitor,
            new CreateDemandInput(f.TerritoryId, DemandKind.Item, "Escada", null, null, null, null, DemandVisibility.Public),
            CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, result.Error);
    }

    [Fact]
    public async Task ResidentsOnly_AndBlockedCreators_AreHiddenFromTheList()
    {
        var f = Create();
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var publicDemand = await DemandAsync(f, resident);
        var residentsOnly = await DemandAsync(f, resident, DemandVisibility.ResidentsOnly);
        var fromOther = await DemandAsync(f, other);
        await f.Blocks.AddAsync(new UserBlock(visitor, other, DateTime.UtcNow), CancellationToken.None);

        var visitorView = await f.Service.ListAsync(visitor, f.TerritoryId, false, null, 1, 20, CancellationToken.None);
        var residentView = await f.Service.ListAsync(other, f.TerritoryId, false, null, 1, 20, CancellationToken.None);

        Assert.Equal(new[] { publicDemand.Id }, visitorView.Items.Select(i => i.Demand.Id));
        Assert.Equal(3, residentView.Items.Count);
        Assert.Contains(residentView.Items, i => i.Demand.Id == residentsOnly.Id);
        Assert.True(residentView.Items.Single(i => i.Demand.Id == fromOther.Id).IsMine);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetAsync(visitor, residentsOnly.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Offers_NeedMembership_NotOwnDemand_AndOneOpenPerPerson()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var stranger = Guid.NewGuid();
        var demand = await DemandAsync(f, creator);

        Assert.Equal(CommunityError.Forbidden, (await OfferAsync(f, creator, demand.Id)).Error);
        // Quem não é membro nem vê o pedido.
        Assert.Equal(CommunityError.NotFound, (await OfferAsync(f, stranger, demand.Id)).Error);
        Assert.True((await OfferAsync(f, visitor, demand.Id)).IsSuccess);
        Assert.Equal(CommunityError.Conflict, (await OfferAsync(f, visitor, demand.Id)).Error);

        var received = Assert.Single(f.Bus.Events);
        Assert.Equal(creator, received.RecipientUserId);
        Assert.Equal(DemandNotificationKind.OfferReceived, received.Kind);
    }

    [Fact]
    public async Task OnlyCreatorAndOfferer_SeeEachOffer()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        await OfferAsync(f, ana, demand.Id);
        await OfferAsync(f, bia, demand.Id, price: null);

        var asCreator = await f.Service.GetAsync(creator, demand.Id, CancellationToken.None);
        var asAna = await f.Service.GetAsync(ana, demand.Id, CancellationToken.None);

        Assert.Equal(2, asCreator.Value!.Offers.Count);
        Assert.Equal(2, asCreator.Value.Summary.OpenOfferCount);
        var own = Assert.Single(asAna.Value!.Offers);
        Assert.Equal(ana, own.Offer.OfferedByUserId);
        Assert.True(own.IsMine);
        Assert.Equal(DemandOfferStatus.Pending, asAna.Value.Summary.MyOfferStatus);
    }

    [Fact]
    public async Task Accept_DeclinesTheOthers_AndThenFulfill()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var anaOffer = (await OfferAsync(f, ana, demand.Id)).Value!;
        var biaOffer = (await OfferAsync(f, bia, demand.Id)).Value!;
        f.Bus.Events.Clear();

        Assert.Equal(CommunityError.Forbidden,
            (await f.Service.AcceptOfferAsync(ana, demand.Id, anaOffer.Id, CancellationToken.None)).Error);
        var accepted = await f.Service.AcceptOfferAsync(creator, demand.Id, anaOffer.Id, CancellationToken.None);

        Assert.True(accepted.IsSuccess, accepted.Message);
        Assert.Equal(DemandStatus.Accepted, accepted.Value!.Summary.Demand.Status);
        Assert.Equal(anaOffer.Id, accepted.Value.Summary.Demand.AcceptedOfferId);
        Assert.Equal(DemandOfferStatus.Declined, accepted.Value.Offers.Single(o => o.Offer.Id == biaOffer.Id).Offer.Status);
        Assert.Contains(f.Bus.Events, e => e.RecipientUserId == ana && e.Kind == DemandNotificationKind.OfferAccepted);
        Assert.Contains(f.Bus.Events, e => e.RecipientUserId == bia && e.Kind == DemandNotificationKind.OfferDeclined);

        // Aceito sai da lista de abertos e não recebe mais ofertas.
        var open = await f.Service.ListAsync(bia, f.TerritoryId, false, null, 1, 20, CancellationToken.None);
        Assert.Empty(open.Items);
        Assert.Equal(CommunityError.Conflict, (await OfferAsync(f, await MemberAsync(f, MembershipRole.Resident), demand.Id)).Error);

        var done = await f.Service.FulfillAsync(creator, demand.Id, CancellationToken.None);
        Assert.Equal(DemandStatus.Fulfilled, done.Value!.Summary.Demand.Status);
        Assert.Equal(CommunityError.Conflict, (await f.Service.FulfillAsync(creator, demand.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Withdraw_Decline_AndCancel()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var cris = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var anaOffer = (await OfferAsync(f, ana, demand.Id)).Value!;
        var biaOffer = (await OfferAsync(f, bia, demand.Id)).Value!;
        var crisOffer = (await OfferAsync(f, cris, demand.Id)).Value!;

        Assert.Equal(CommunityError.NotFound,
            (await f.Service.WithdrawOfferAsync(bia, demand.Id, anaOffer.Id, CancellationToken.None)).Error);
        var withdrawn = await f.Service.WithdrawOfferAsync(ana, demand.Id, anaOffer.Id, CancellationToken.None);
        Assert.Equal(DemandOfferStatus.Withdrawn, Assert.Single(withdrawn.Value!.Offers).Offer.Status);
        // Quem desistiu pode oferecer de novo.
        Assert.True((await OfferAsync(f, ana, demand.Id)).IsSuccess);

        var declined = await f.Service.DeclineOfferAsync(creator, demand.Id, biaOffer.Id, CancellationToken.None);
        Assert.Equal(DemandOfferStatus.Declined, declined.Value!.Offers.Single(o => o.Offer.Id == biaOffer.Id).Offer.Status);

        f.Bus.Events.Clear();
        var cancelled = await f.Service.CancelAsync(creator, demand.Id, CancellationToken.None);
        Assert.Equal(DemandStatus.Cancelled, cancelled.Value!.Summary.Demand.Status);
        Assert.Equal(DemandOfferStatus.Declined, cancelled.Value.Offers.Single(o => o.Offer.Id == crisOffer.Id).Offer.Status);
        Assert.Contains(f.Bus.Events, e => e.RecipientUserId == cris && e.Kind == DemandNotificationKind.DemandCancelled);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.CancelAsync(ana, demand.Id, CancellationToken.None)).Error);

        // Cancelado some para os outros, mas continua nos meus pedidos.
        var mine = await f.Service.ListAsync(creator, f.TerritoryId, true, null, 1, 20, CancellationToken.None);
        Assert.Equal(DemandStatus.Cancelled, Assert.Single(mine.Items).Demand.Status);
    }

    [Fact]
    public void Domain_ValidatesFields()
    {
        var now = DateTime.UtcNow;
        Assert.Throws<ArgumentException>(() => new Demand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DemandKind.Item,
            " ", "", null, null, null, DemandVisibility.Public, DemandStatus.Active, null, now, now));
        Assert.Throws<ArgumentException>(() => new Demand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DemandKind.Item,
            "Escada", "", null, -1, null, DemandVisibility.Public, DemandStatus.Active, null, now, now));
        Assert.Throws<ArgumentException>(() => new DemandOffer(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('x', DemandOffer.MaxMessageLength + 1), null, null, DemandOfferStatus.Pending, now, now));
    }

    [Fact]
    public async Task CancelAfterAccept_NotifiesTheChosenOfferer()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var offer = (await OfferAsync(f, ana, demand.Id)).Value!;
        await f.Service.AcceptOfferAsync(creator, demand.Id, offer.Id, CancellationToken.None);
        f.Bus.Events.Clear();

        var cancelled = await f.Service.CancelAsync(creator, demand.Id, CancellationToken.None);

        Assert.True(cancelled.IsSuccess, cancelled.Message);
        var notice = Assert.Single(f.Bus.Events);
        Assert.Equal(ana, notice.RecipientUserId);
        Assert.Equal(DemandNotificationKind.DemandCancelled, notice.Kind);
    }

    [Fact]
    public async Task AtomicTransitions_OnlyTheFirstWins()
    {
        var shared = new InMemorySharedStore();
        var repo = new InMemoryDemandRepository(shared);
        var now = DateTime.UtcNow;
        var demand = new Demand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DemandKind.Item, "Escada", "", null, null, null,
            DemandVisibility.Public, DemandStatus.Active, null, now, now);
        await repo.AddAsync(demand, CancellationToken.None);
        var first = Guid.NewGuid();
        var active = new[] { DemandStatus.Active };

        Assert.True(await repo.TryChangeStatusAsync(demand.Id, active, DemandStatus.Accepted, first, now, CancellationToken.None));
        Assert.False(await repo.TryChangeStatusAsync(demand.Id, active, DemandStatus.Accepted, Guid.NewGuid(), now, CancellationToken.None));
        Assert.Equal(first, (await repo.GetByIdAsync(demand.Id, CancellationToken.None))!.AcceptedOfferId);

        var offerer = Guid.NewGuid();
        var offer = new DemandOffer(Guid.NewGuid(), demand.Id, offerer, "Empresto", null, null, DemandOfferStatus.Pending, now, now);
        Assert.True(await repo.TryAddOfferAsync(offer, CancellationToken.None));
        // Segunda oferta em aberto da mesma pessoa não entra.
        Assert.False(await repo.TryAddOfferAsync(
            new DemandOffer(Guid.NewGuid(), demand.Id, offerer, "De novo", null, null, DemandOfferStatus.Pending, now, now),
            CancellationToken.None));
        // Desistência e aceite ao mesmo tempo: só um muda a oferta pendente.
        Assert.True(await repo.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Withdrawn, now, CancellationToken.None));
        Assert.False(await repo.TryChangeOfferStatusAsync(offer.Id, DemandOfferStatus.Pending, DemandOfferStatus.Accepted, now, CancellationToken.None));
    }

    [Fact]
    public async Task SelectOffer_ChangesDemandAndOfferTogether_OrNothing()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var ana = (await OfferAsync(f, await MemberAsync(f, MembershipRole.Resident), demand.Id)).Value!;
        var bia = (await OfferAsync(f, await MemberAsync(f, MembershipRole.Resident), demand.Id)).Value!;
        var now = DateTime.UtcNow;

        // Contraproposta que não é a que espera resposta: nem a oferta nem o pedido mudam.
        Assert.False(await f.Repository.TrySelectOfferAsync(demand.Id, ana.Id, Guid.NewGuid(), now, CancellationToken.None));
        Assert.Equal((DemandStatus.Active, DemandOfferStatus.Pending), (demand.Status, ana.Status));

        Assert.True(await f.Repository.TrySelectOfferAsync(demand.Id, ana.Id, null, now, CancellationToken.None));
        // O pedido já fechou: a segunda oferta continua como estava, sem passar por escolhida.
        Assert.False(await f.Repository.TrySelectOfferAsync(demand.Id, bia.Id, null, now, CancellationToken.None));
        Assert.Equal((DemandStatus.Accepted, ana.Id), (demand.Status, demand.AcceptedOfferId!.Value));
        Assert.Equal((DemandOfferStatus.Accepted, DemandOfferStatus.Pending), (ana.Status, bia.Status));
    }

    [Fact]
    public async Task NonMembers_SeeNothing_AndBlockedPeople_CannotOffer()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var blockedNeighbor = await MemberAsync(f, MembershipRole.Resident);
        var outsider = Guid.NewGuid();
        var demand = await DemandAsync(f, creator);

        var outsiderList = await f.Service.ListAsync(outsider, f.TerritoryId, false, null, 1, 20, CancellationToken.None);
        Assert.Empty(outsiderList.Items);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetAsync(outsider, demand.Id, CancellationToken.None)).Error);

        await f.Blocks.AddAsync(new UserBlock(creator, blockedNeighbor, DateTime.UtcNow), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await OfferAsync(f, blockedNeighbor, demand.Id)).Error);
        Assert.Empty(f.Bus.Events);
    }

    private static Task<CommunityResult<DemandDetail>> CounterAsync(
        Fixture f, Guid userId, DemandOffer offer, long? price = 3_000, string? availability = null) =>
        f.Service.ProposeCounterAsync(userId, offer.DemandId, offer.Id, new CounterOfferInput(price, availability), CancellationToken.None);

    [Fact] // AC-F19-12
    public async Task Counter_OnlyWhoAsked_OneAtATime_AndOffererIsNotified()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var offer = (await OfferAsync(f, ana, demand.Id)).Value!;
        f.Bus.Events.Clear();

        Assert.Equal(CommunityError.Forbidden, (await CounterAsync(f, ana, offer)).Error);
        // Nada a mudar, valor negativo ou texto longo demais não é contraproposta.
        Assert.Equal(CommunityError.Invalid, (await CounterAsync(f, creator, offer, price: null, availability: " ")).Error);
        Assert.Equal(CommunityError.Invalid, (await CounterAsync(f, creator, offer, price: 4_000, availability: "hoje")).Error);
        Assert.Equal(CommunityError.Invalid, (await CounterAsync(f, creator, offer, price: -1)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await CounterAsync(f, creator, offer, availability: new string('x', DemandOffer.MaxAvailabilityLength + 1))).Error);
        Assert.Empty(f.Bus.Events);

        var proposed = await CounterAsync(f, creator, offer);

        Assert.True(proposed.IsSuccess, proposed.Message);
        var seen = Assert.Single((await f.Service.GetAsync(ana, demand.Id, CancellationToken.None)).Value!.Offers).Offer;
        Assert.Equal(3_000, seen.OpenCounter!.PriceCents);
        // A oferta só muda quando quem ofereceu aceita.
        Assert.Equal((4_000L, DemandOfferStatus.Pending), (seen.PriceCents!.Value, seen.Status));
        var notice = Assert.Single(f.Bus.Events);
        Assert.Equal((ana, DemandNotificationKind.CounterProposed), (notice.RecipientUserId, notice.Kind));
        Assert.Equal(CommunityError.Conflict, (await CounterAsync(f, creator, offer, price: 2_000)).Error);
    }

    [Fact] // AC-F19-12
    public async Task Counter_Accepted_ClosesTheDealWithTheNewTerms()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var offer = (await OfferAsync(f, ana, demand.Id)).Value!;
        var other = (await OfferAsync(f, bia, demand.Id)).Value!;
        await CounterAsync(f, creator, offer);
        f.Bus.Events.Clear();

        Assert.Equal(CommunityError.NotFound,
            (await f.Service.AcceptCounterAsync(creator, demand.Id, offer.Id, offer.OpenCounter!.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.AcceptCounterAsync(bia, demand.Id, other.Id, offer.OpenCounter!.Id, CancellationToken.None)).Error);
        var accepted = await f.Service.AcceptCounterAsync(ana, demand.Id, offer.Id, offer.OpenCounter!.Id, CancellationToken.None);

        Assert.True(accepted.IsSuccess, accepted.Message);
        Assert.Equal(DemandStatus.Accepted, accepted.Value!.Summary.Demand.Status);
        Assert.Equal(offer.Id, accepted.Value.Summary.Demand.AcceptedOfferId);
        var final = Assert.Single(accepted.Value.Offers).Offer;
        // O "quando" não estava na contraproposta e continua o da oferta.
        Assert.Equal((3_000L, "hoje", DemandOfferStatus.Accepted), (final.PriceCents!.Value, final.Availability, final.Status));
        Assert.Null(final.OpenCounter);
        Assert.Contains(f.Bus.Events, e => e.RecipientUserId == creator && e.Kind == DemandNotificationKind.CounterAccepted);
        Assert.Contains(f.Bus.Events, e => e.RecipientUserId == bia && e.Kind == DemandNotificationKind.OfferDeclined);
        Assert.Equal(2, f.Bus.Events.Count);
    }

    [Fact] // AC-F19-12
    public async Task Counter_Declined_KeepsTheOfferOpen_AndAllowsAnother()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var offer = (await OfferAsync(f, ana, demand.Id)).Value!;
        await CounterAsync(f, creator, offer);
        var firstId = offer.OpenCounter!.Id;
        f.Bus.Events.Clear();

        var declined = await f.Service.DeclineCounterAsync(ana, demand.Id, offer.Id, firstId, CancellationToken.None);

        var kept = Assert.Single(declined.Value!.Offers).Offer;
        Assert.Equal((4_000L, DemandOfferStatus.Pending), (kept.PriceCents!.Value, kept.Status));
        Assert.Null(kept.OpenCounter);
        Assert.Equal(DemandNotificationKind.CounterDeclined, Assert.Single(f.Bus.Events).Kind);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.DeclineCounterAsync(ana, demand.Id, offer.Id, firstId, CancellationToken.None)).Error);
        Assert.True((await CounterAsync(f, creator, offer, price: null, availability: "sábado")).IsSuccess);

        // Uma tela aberta desde a primeira contraproposta não responde à segunda, que a pessoa não leu.
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.AcceptCounterAsync(ana, demand.Id, offer.Id, firstId, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.DeclineCounterAsync(ana, demand.Id, offer.Id, firstId, CancellationToken.None)).Error);
        Assert.Equal("sábado", offer.OpenCounter!.Availability);
    }

    [Fact] // AC-F19-12
    public async Task Counter_CannotBeAccepted_AfterTheDemandCloses_OrABlock()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var demand = await DemandAsync(f, creator);
        var anaOffer = (await OfferAsync(f, ana, demand.Id)).Value!;
        var biaOffer = (await OfferAsync(f, bia, demand.Id)).Value!;
        await CounterAsync(f, creator, anaOffer);
        await CounterAsync(f, creator, biaOffer);
        var biaCounterId = biaOffer.OpenCounter!.Id;

        await f.Blocks.AddAsync(new UserBlock(creator, ana, DateTime.UtcNow), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden,
            (await f.Service.AcceptCounterAsync(ana, demand.Id, anaOffer.Id, anaOffer.OpenCounter!.Id, CancellationToken.None)).Error);
        // Quem pediu ainda pode escolher a oferta como estava, mesmo com contraproposta esperando.
        var chosen = await f.Service.AcceptOfferAsync(creator, demand.Id, biaOffer.Id, CancellationToken.None);
        Assert.Equal(4_000, chosen.Value!.Offers.Single(o => o.Offer.Id == biaOffer.Id).Offer.PriceCents);

        Assert.Equal(CommunityError.Conflict,
            (await f.Service.AcceptCounterAsync(bia, demand.Id, biaOffer.Id, biaCounterId, CancellationToken.None)).Error);
    }

    [Theory] // AC-F19-12
    [InlineData(DemandDirection.Offer)]
    [InlineData(DemandDirection.Trade)]
    public async Task Counter_InOffersAndTrades_NegotiatesOnlyWhen(DemandDirection direction)
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var demand = (await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Item, "Mudas nativas", null, null, null, null, DemandVisibility.Public,
                direction, direction == DemandDirection.Trade ? "Ferramentas" : null),
            CancellationToken.None)).Value!;
        var offer = (await OfferAsync(f, ana, demand.Id, price: null)).Value!;

        Assert.Equal(CommunityError.Invalid, (await CounterAsync(f, creator, offer, price: 1_000)).Error);
        Assert.True((await CounterAsync(f, creator, offer, price: null, availability: "sábado")).IsSuccess);
    }

    private static async Task PostAsync(Fixture f, Guid creator, string title, string? category, long? budgetCents, DateTime? neededByUtc)
    {
        var result = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Service, title, null, category, budgetCents, neededByUtc, DemandVisibility.Public),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
    }

    private static async Task<string[]> SearchTitlesAsync(
        Fixture f, Guid userId, bool mine = false, string? category = null, int? days = null, long? min = null, long? max = null)
    {
        var (search, error) = DemandSearch.Create(category, days, min, max, DateTime.UtcNow);
        Assert.Null(error);
        var page = await f.Service.ListAsync(userId, f.TerritoryId, mine, null, 1, 20, CancellationToken.None, search: search);
        return page.Items.Select(i => i.Demand.Title).OrderBy(t => t, StringComparer.Ordinal).ToArray();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_FiltersByCategoryDeadlineAndBudget(bool mine)
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var now = DateTime.UtcNow;
        await PostAsync(f, creator, "Bicicleta", "Consertos", 5_000, now.AddDays(3));
        await PostAsync(f, creator, "Cerca", "Consertos", 20_000, now.AddDays(20));
        await PostAsync(f, creator, "Mudas", "Horta", null, null);
        await PostAsync(f, creator, "Atrasado", "Horta", 1_000, now.AddDays(-5));

        Assert.Equal(new[] { "Bicicleta", "Cerca" }, await SearchTitlesAsync(f, creator, mine, category: " consertos "));
        Assert.Equal(new[] { "Bicicleta" }, await SearchTitlesAsync(f, creator, mine, days: 7));
        Assert.Equal(new[] { "Bicicleta", "Cerca" }, await SearchTitlesAsync(f, creator, mine, days: 30));
        Assert.Equal(new[] { "Atrasado", "Bicicleta" }, await SearchTitlesAsync(f, creator, mine, max: 5_000));
        Assert.Equal(new[] { "Cerca" }, await SearchTitlesAsync(f, creator, mine, min: 5_001));
        Assert.Equal(new[] { "Bicicleta" }, await SearchTitlesAsync(f, creator, mine, category: "Consertos", days: 7, max: 10_000));
        Assert.Equal(4, (await SearchTitlesAsync(f, creator, mine)).Length);
    }

    // AC-F19-9: prazo vencido fica de fora.
    [Fact]
    public async Task Search_ByDeadline_LeavesOutWhatIsAlreadyOverdue()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var now = DateTime.UtcNow;
        await PostAsync(f, creator, "Venceu há uma hora", null, null, now.AddHours(-1));
        await PostAsync(f, creator, "Vence daqui a uma hora", null, null, now.AddHours(1));

        Assert.Equal(new[] { "Vence daqui a uma hora" }, await SearchTitlesAsync(f, creator, days: 7));
    }

    [Fact]
    public void Search_RejectsInvalidRanges_AndNoFilterMeansNoSearch()
    {
        var now = DateTime.UtcNow;

        var (none, noError) = DemandSearch.Create("  ", null, null, null, now);
        Assert.Null(none);
        Assert.Null(noError);
        Assert.NotNull(DemandSearch.Create(new string('a', Demand.MaxCategoryLength + 1), null, null, null, now).Error);
        Assert.NotNull(DemandSearch.Create(null, 0, null, null, now).Error);
        Assert.NotNull(DemandSearch.Create(null, DemandSearch.MaxNeededWithinDays + 1, null, null, now).Error);
        Assert.NotNull(DemandSearch.Create(null, null, -1, null, now).Error);
        Assert.NotNull(DemandSearch.Create(null, null, 200, 100, now).Error);
    }

    [Fact]
    public async Task MyDemands_ArePaged()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        for (var i = 0; i < 3; i++)
        {
            await DemandAsync(f, creator);
        }

        var first = await f.Service.ListAsync(creator, f.TerritoryId, true, null, 1, 2, CancellationToken.None);
        var second = await f.Service.ListAsync(creator, f.TerritoryId, true, null, 2, 2, CancellationToken.None);

        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.Single(second.Items);
        Assert.False(second.HasMore);
    }

    [Fact]
    public async Task Offers_AreListedApart_AndInterestNotifiesWithOfferWording()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        await DemandAsync(f, creator);
        var offer = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Service, "Ofereço aulas de violão", "Sábados de manhã", "Educação",
                null, null, DemandVisibility.Public, DemandDirection.Offer),
            CancellationToken.None);
        Assert.Equal(DemandDirection.Offer, offer.Value!.Direction);

        var all = await f.Service.ListAsync(visitor, f.TerritoryId, false, null, 1, 20, CancellationToken.None);
        var onlyOffers = await f.Service.ListAsync(visitor, f.TerritoryId, false, null, 1, 20, CancellationToken.None, DemandDirection.Offer);
        var onlyNeeds = await f.Service.ListAsync(visitor, f.TerritoryId, false, null, 1, 20, CancellationToken.None, DemandDirection.Need);
        Assert.Equal(2, all.Items.Count);
        Assert.Equal("Ofereço aulas de violão", Assert.Single(onlyOffers.Items).Demand.Title);
        Assert.Equal("Conserto de bicicleta", Assert.Single(onlyNeeds.Items).Demand.Title);

        // Responder a uma oferta é dizer que tem interesse; o aviso fala de oferta.
        Assert.True((await OfferAsync(f, visitor, offer.Value.Id, price: null)).IsSuccess);
        var notice = Assert.Single(f.Bus.Events);
        Assert.True(notice.IsOfferPost);
        Assert.Equal(creator, notice.RecipientUserId);
    }

    [Fact]
    public async Task Trades_HaveTheirOwnList_NeedWhatIsWanted_AndProposalsCarryNoMoney()
    {
        var f = Create();
        var creator = await MemberAsync(f, MembershipRole.Resident);
        var neighbor = await MemberAsync(f, MembershipRole.Visitor);
        await DemandAsync(f, creator);

        var missingWants = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Item, "Bicicleta aro 26", null, null, null, null,
                DemandVisibility.Public, DemandDirection.Trade),
            CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, missingWants.Error);

        var trade = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Item, "Bicicleta aro 26", "Pneus novos", null, 15_000, null,
                DemandVisibility.Public, DemandDirection.Trade, "  ferramentas de jardim  "),
            CancellationToken.None);
        Assert.True(trade.IsSuccess, trade.Message);
        Assert.Equal("ferramentas de jardim", trade.Value!.Wants);
        Assert.Null(trade.Value.BudgetCents);

        // Sem direção: pedidos e ofertas; trocas têm a lista delas (abertas e as minhas).
        var all = await f.Service.ListAsync(neighbor, f.TerritoryId, false, null, 1, 20, CancellationToken.None);
        var trades = await f.Service.ListAsync(neighbor, f.TerritoryId, false, null, 1, 20, CancellationToken.None, DemandDirection.Trade);
        var mineAll = await f.Service.ListAsync(creator, f.TerritoryId, true, null, 1, 20, CancellationToken.None);
        var mineTrades = await f.Service.ListAsync(creator, f.TerritoryId, true, null, 1, 20, CancellationToken.None, DemandDirection.Trade);
        Assert.Equal("Conserto de bicicleta", Assert.Single(all.Items).Demand.Title);
        Assert.Equal("Bicicleta aro 26", Assert.Single(trades.Items).Demand.Title);
        Assert.Equal("Conserto de bicicleta", Assert.Single(mineAll.Items).Demand.Title);
        Assert.Equal("Bicicleta aro 26", Assert.Single(mineTrades.Items).Demand.Title);

        // A proposta de troca não leva preço, e o aviso fala de troca.
        var proposal = await OfferAsync(f, neighbor, trade.Value.Id, price: 9_000);
        Assert.True(proposal.IsSuccess, proposal.Message);
        Assert.Null(proposal.Value!.PriceCents);
        var notice = Assert.Single(f.Bus.Events);
        Assert.True(notice.IsTradePost);
        Assert.False(notice.IsOfferPost);
    }

    private static async Task<Demand> TradeAsync(
        Fixture f, Guid creator, string gives, string wants, DemandVisibility visibility = DemandVisibility.Public)
    {
        var result = await f.Service.CreateAsync(
            creator,
            new CreateDemandInput(f.TerritoryId, DemandKind.Item, gives, null, null, null, null, visibility, DemandDirection.Trade, wants),
            CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    // AC-F20-5
    [Fact]
    public async Task TradeMatches_PutTheOnesThatServeBothFirst_AndSayWhy()
    {
        var f = Create();
        var me = await MemberAsync(f, MembershipRole.Resident);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        var mine = await TradeAsync(f, me, "Hortaliças da horta", "Mel ou ovos");
        await TradeAsync(f, me, "Mel de casa", "Hortaliças"); // outra troca minha não é sugestão
        await DemandAsync(f, neighbor); // nem um pedido
        var wants = await TradeAsync(f, neighbor, "Cadeira de balanço", "hortaliça fresca");
        var gives = await TradeAsync(f, neighbor, "Ovos caipiras", "ferramentas");
        var both = await TradeAsync(f, neighbor, "Pote de mel", "Hortalicas e ervas");
        await TradeAsync(f, neighbor, "Livros usados", "qualquer coisa");

        var matches = await f.Service.ListTradeMatchesAsync(me, mine.Id, CancellationToken.None);

        Assert.True(matches.IsSuccess, matches.Message);
        Assert.Equal(
            new[] { (both.Id, TradeFit.Both), (gives.Id, TradeFit.GivesWhatIWant), (wants.Id, TradeFit.WantsWhatIGive) },
            matches.Value!.Select(m => (m.Trade.Demand.Id, m.Fit)));
    }

    // AC-F20-6
    [Fact]
    public async Task TradeMatches_LeaveOutWhatThePersonCannotSeeOrAlreadyAnswered()
    {
        var f = Create();
        var me = await MemberAsync(f, MembershipRole.Resident);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        var blockedByMe = await MemberAsync(f, MembershipRole.Resident);
        var blockedMe = await MemberAsync(f, MembershipRole.Resident);
        await f.Blocks.AddAsync(new UserBlock(me, blockedByMe, DateTime.UtcNow), CancellationToken.None);
        await f.Blocks.AddAsync(new UserBlock(blockedMe, me, DateTime.UtcNow), CancellationToken.None);
        var mine = await TradeAsync(f, me, "Enxada", "Mudas de pitanga");
        var residentsOnly = await TradeAsync(f, neighbor, "Mudas de pitanga", "adubo", DemandVisibility.ResidentsOnly);
        var answered = await TradeAsync(f, neighbor, "Mudas de pitanga", "enxada");
        var refused = await TradeAsync(f, neighbor, "Mudas de pitanga", "enxada");
        var withdrawn = await TradeAsync(f, neighbor, "Mudas de pitanga", "enxada");
        var closed = await TradeAsync(f, neighbor, "Mudas de pitanga", "enxada");
        await TradeAsync(f, blockedByMe, "Mudas de pitanga", "enxada");
        await TradeAsync(f, blockedMe, "Mudas de pitanga", "enxada");
        await OfferAsync(f, me, answered.Id);
        var no = await OfferAsync(f, me, refused.Id);
        Assert.True((await f.Service.DeclineOfferAsync(neighbor, refused.Id, no.Value!.Id, CancellationToken.None)).IsSuccess);
        var gaveUp = await OfferAsync(f, me, withdrawn.Id);
        Assert.True((await f.Service.WithdrawOfferAsync(me, withdrawn.Id, gaveUp.Value!.Id, CancellationToken.None)).IsSuccess);
        await f.Service.CancelAsync(neighbor, closed.Id, CancellationToken.None);

        var matches = await f.Service.ListTradeMatchesAsync(me, mine.Id, CancellationToken.None);

        // Desistir da própria proposta deixa propor de novo; as outras respondidas ficam de fora.
        Assert.Equal(new[] { withdrawn.Id, residentsOnly.Id }, matches.Value!.Select(m => m.Trade.Demand.Id));
    }

    // AC-F20-6
    [Fact]
    public async Task TradeMatches_AreForWhoPublished_AndOnlyWhileTheTradeIsOpen()
    {
        var f = Create();
        var me = await MemberAsync(f, MembershipRole.Resident);
        var neighbor = await MemberAsync(f, MembershipRole.Resident);
        var mine = await TradeAsync(f, me, "Enxada", "Mudas de pitanga");
        for (var i = 0; i < DemandService.MaxTradeMatches + 2; i++) await TradeAsync(f, neighbor, "Mudas de pitanga", "enxada");
        var demand = await DemandAsync(f, me);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.ListTradeMatchesAsync(neighbor, mine.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.ListTradeMatchesAsync(me, demand.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.ListTradeMatchesAsync(me, Guid.NewGuid(), CancellationToken.None)).Error);
        Assert.Equal(DemandService.MaxTradeMatches, (await f.Service.ListTradeMatchesAsync(me, mine.Id, CancellationToken.None)).Value!.Count);

        await f.Service.CancelAsync(me, mine.Id, CancellationToken.None);
        Assert.Empty((await f.Service.ListTradeMatchesAsync(me, mine.Id, CancellationToken.None)).Value!);
    }
}
