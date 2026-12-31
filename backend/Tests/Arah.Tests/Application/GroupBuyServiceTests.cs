using System.Text.Json;
using Arah.Application.Events;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.GroupBuys;
using Arah.Domain.Membership;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Marketplace.Domain;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Compra coletiva (FASE17): quem organiza, quem vê, entrar e sair, faixas de preço,
/// meta, fechar e cancelar, e os avisos.
/// </summary>
public sealed class GroupBuyServiceTests
{
    private sealed class CapturingEventBus : IEventBus
    {
        public List<GroupBuyNotificationEvent> Events { get; } = new();

        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is GroupBuyNotificationEvent e) Events.Add(e);
            return Task.CompletedTask;
        }
    }

    private sealed record Fixture(
        GroupBuyService Service,
        InMemoryGroupBuyRepository Repo,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryUserBlockRepository Blocks,
        CapturingEventBus Bus,
        InMemoryDataStore Data,
        InMemoryFeatureFlagService Flags,
        Guid TerritoryId)
    {
        /// <summary>Avisos de fechar/cancelar gravados no outbox junto com a troca de status.</summary>
        public IReadOnlyList<NotificationDispatchPayload> Dispatched =>
            Data.OutboxMessages
                .Where(m => m.Type == "notification.dispatch")
                .Select(m => JsonSerializer.Deserialize<NotificationDispatchPayload>(m.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
                .ToList();
    }

    private static readonly GroupBuyTier[] Tiers =
    {
        new(10, 350_000),
        new(20, 240_000),
        new(30, 190_000),
    };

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
        var repo = new InMemoryGroupBuyRepository(shared);
        var blocks = new InMemoryUserBlockRepository(data);
        var bus = new CapturingEventBus();
        var flags = new InMemoryFeatureFlagService();
        var producers = new ProducerCatalogService(new InMemoryStoreRepository(data), new InMemoryStoreItemRepository(data), memberships,
            new TerritoryFeatureFlagGuard(new FeatureFlagCacheService(flags, CacheTestHelper.CreateDistributedCacheService())));
        var service = new GroupBuyService(repo, memberships, access, users, blocks, new InMemoryUnitOfWork(), bus, new InMemoryOutbox(data), producers);
        return new Fixture(service, repo, memberships, blocks, bus, data, flags, Guid.NewGuid());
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

    private static CreateGroupBuyInput Input(Fixture f, IReadOnlyList<GroupBuyTier>? tiers = null, DateTime? deadline = null) =>
        new(f.TerritoryId, "Placas solares", "Negociação com o fornecedor regional.", "famílias", 30,
            tiers ?? Tiers, deadline ?? DateTime.UtcNow.AddDays(10));

    private static async Task<GroupBuy> OpenAsync(Fixture f, Guid organizer)
    {
        var result = await f.Service.CreateAsync(organizer, Input(f), CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Summary.GroupBuy;
    }

    /// <summary>Uma loja com um produto à venda, no território com o mercado ligado.</summary>
    private static (Store Store, StoreItem Item) AddProduct(Fixture f, bool produces = true, Guid? territoryId = null, ItemType type = ItemType.Product)
    {
        var (now, territory) = (DateTime.UtcNow, territoryId ?? f.TerritoryId);
        var store = new Store(Guid.NewGuid(), territory, Guid.NewGuid(), "Horta da Lúcia", null, StoreStatus.Active, false,
            StoreContactVisibility.Public, null, null, null, null, null, null, now, now, produces);
        var item = new StoreItem(Guid.NewGuid(), territory, store.Id, type, "Cesta da semana", null, null, null,
            ItemPricingType.Fixed, 38, "BRL", "cesta", null, null, ItemStatus.Active, now, now);
        f.Data.TerritoryStores.Add(store);
        f.Data.StoreItems.Add(item);
        f.Flags.SetEnabledFlags(territory, new[] { FeatureFlag.MarketplaceEnabled });
        return (store, item);
    }

    [Fact] // AC-F17-22
    public async Task Product_ComesFromTheCatalogOfTheTerritory_AndGoesToTheNextRound()
    {
        var f = Create();
        var ct = CancellationToken.None;
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var member = await MemberAsync(f, MembershipRole.Visitor);
        var (_, item) = AddProduct(f);
        async Task<CommunityError?> ErrorWithAsync(Guid itemId) =>
            (await f.Service.CreateAsync(organizer, Input(f) with { StoreItemId = itemId }, ct)).Error;

        Assert.Equal(CommunityError.Invalid, await ErrorWithAsync(Guid.NewGuid()));
        Assert.Equal(CommunityError.Invalid, await ErrorWithAsync(AddProduct(f, produces: false).Item.Id));
        Assert.Equal(CommunityError.Invalid, await ErrorWithAsync(AddProduct(f, territoryId: Guid.NewGuid()).Item.Id));
        Assert.Equal(CommunityError.Invalid, await ErrorWithAsync(AddProduct(f, type: ItemType.Service).Item.Id));

        var created = await f.Service.CreateAsync(
            organizer, Input(f) with { StoreItemId = item.Id, Recurrence = GroupBuyRecurrence.Weekly }, ct);
        Assert.Equal(("Cesta da semana", "Horta da Lúcia"),
            (created.Value!.Summary.Product!.Item.Title, created.Value.Summary.Product.Store.DisplayName));

        var id = created.Value.Summary.GroupBuy.Id;
        await f.Service.JoinAsync(member, id, 2, ct);
        await f.Service.ConfirmAsync(organizer, id, ct);
        var next = Assert.Single((await f.Service.ListAsync(member, f.TerritoryId, false, 1, 20, ct)).Items);
        Assert.NotEqual(id, next.GroupBuy.Id);
        Assert.Equal(item.Id, next.Product!.Item.Id);
    }

    [Fact] // AC-F17-22
    public async Task Product_LeavesTheGroupBuy_WhenTheStoreLeavesTheCatalog()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var (store, item) = AddProduct(f);
        var created = await f.Service.CreateAsync(organizer, Input(f) with { StoreItemId = item.Id }, CancellationToken.None);

        store.SetProducesLocally(false, DateTime.UtcNow);

        var detail = await f.Service.GetAsync(organizer, created.Value!.Summary.GroupBuy.Id, CancellationToken.None);
        Assert.True(detail.IsSuccess);
        Assert.Null(detail.Value!.Summary.Product);
    }

    [Fact]
    public async Task OnlyResidents_Organize_AndInputIsValidated()
    {
        var f = Create();
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.CreateAsync(visitor, Input(f), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.CreateAsync(resident, Input(f, deadline: DateTime.UtcNow.AddMinutes(5)), CancellationToken.None)).Error);
        // Preço que sobe com mais gente não vale.
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.CreateAsync(resident, Input(f, tiers: new[] { new GroupBuyTier(5, 100), new GroupBuyTier(10, 200) }), CancellationToken.None)).Error);
        Assert.True((await f.Service.CreateAsync(resident, Input(f), CancellationToken.None)).IsSuccess);
    }

    [Fact]
    public async Task NonMembers_SeeNothing()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);
        var outsider = Guid.NewGuid();

        Assert.Empty((await f.Service.ListAsync(outsider, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Equal(CommunityError.NotFound, (await f.Service.GetAsync(outsider, groupBuy.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.JoinAsync(outsider, groupBuy.Id, 1, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Joining_SumsQuantities_ReachesTiers_AndTellsTheOrganizerAtTheGoal()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);

        var first = await f.Service.JoinAsync(ana, groupBuy.Id, 12, CancellationToken.None);
        Assert.True(first.IsSuccess, first.Message);
        Assert.Equal(12, first.Value!.Summary.TotalQuantity);
        Assert.Equal(350_000, first.Value.Summary.ReachedTier!.PriceCents);
        Assert.Equal(20, first.Value.Summary.NextTier!.MinQuantity);
        Assert.Equal(12, first.Value.Summary.MyQuantity);
        Assert.Empty(f.Bus.Events);

        // Mudar a quantidade não duplica a adesão.
        var changed = await f.Service.JoinAsync(ana, groupBuy.Id, 14, CancellationToken.None);
        Assert.Equal(1, changed.Value!.Summary.ParticipantCount);

        var goal = await f.Service.JoinAsync(bia, groupBuy.Id, 16, CancellationToken.None);
        Assert.Equal(30, goal.Value!.Summary.TotalQuantity);
        Assert.Equal(190_000, goal.Value.Summary.ReachedTier!.PriceCents);
        Assert.Null(goal.Value.Summary.NextTier);
        var notice = Assert.Single(f.Bus.Events);
        Assert.Equal(GroupBuyNotificationKind.GoalReached, notice.Kind);
        Assert.Equal(new[] { organizer }, notice.RecipientUserIds);

        Assert.Equal(CommunityError.Invalid, (await f.Service.JoinAsync(ana, groupBuy.Id, 0, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task OnlyTheOrganizer_SeesWhoJoined()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);
        await f.Service.JoinAsync(ana, groupBuy.Id, 2, CancellationToken.None);

        Assert.Single((await f.Service.GetAsync(organizer, groupBuy.Id, CancellationToken.None)).Value!.Participants);
        Assert.Empty((await f.Service.GetAsync(ana, groupBuy.Id, CancellationToken.None)).Value!.Participants);
    }

    [Fact]
    public async Task Confirm_ClosesJoining_AndTellsParticipantsThePrice()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);

        Assert.Equal(CommunityError.Conflict, (await f.Service.ConfirmAsync(organizer, groupBuy.Id, CancellationToken.None)).Error);
        await f.Service.JoinAsync(ana, groupBuy.Id, 22, CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.ConfirmAsync(ana, groupBuy.Id, CancellationToken.None)).Error);

        var confirmed = await f.Service.ConfirmAsync(organizer, groupBuy.Id, CancellationToken.None);

        Assert.Equal(GroupBuyStatus.Confirmed, confirmed.Value!.Summary.GroupBuy.Status);
        Assert.False(confirmed.Value.Summary.IsJoinable);
        var notice = f.Dispatched.Single(d => d.Kind == "groupbuy.confirmed");
        Assert.Equal(new[] { ana }, notice.Recipients);
        Assert.Contains("2.400,00", notice.Body);
        Assert.Equal(groupBuy.Id.ToString(), notice.Data!["groupBuyId"]);
        Assert.Equal(CommunityError.Conflict, (await f.Service.JoinAsync(bia, groupBuy.Id, 1, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict, (await f.Service.LeaveAsync(ana, groupBuy.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Leave_Cancel_Deadline_AndBlocks()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var blocked = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);

        await f.Service.JoinAsync(ana, groupBuy.Id, 3, CancellationToken.None);
        var left = await f.Service.LeaveAsync(ana, groupBuy.Id, CancellationToken.None);
        Assert.Null(left.Value!.Summary.MyQuantity);
        Assert.Equal(0, left.Value.Summary.TotalQuantity);

        await f.Blocks.AddAsync(new UserBlock(organizer, blocked, DateTime.UtcNow), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.JoinAsync(blocked, groupBuy.Id, 1, CancellationToken.None)).Error);

        await f.Service.JoinAsync(ana, groupBuy.Id, 1, CancellationToken.None);
        var cancelled = await f.Service.CancelAsync(organizer, groupBuy.Id, CancellationToken.None);
        Assert.Equal(GroupBuyStatus.Cancelled, cancelled.Value!.Summary.GroupBuy.Status);
        Assert.Equal(new[] { ana }, Assert.Single(f.Dispatched, d => d.Kind == "groupbuy.cancelled").Recipients);
        Assert.Equal(CommunityError.Conflict, (await f.Service.CancelAsync(organizer, groupBuy.Id, CancellationToken.None)).Error);
        Assert.Empty((await f.Service.ListAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
        Assert.Single((await f.Service.ListAsync(ana, f.TerritoryId, true, 1, 20, CancellationToken.None)).Items);

        // Passou do prazo: não entra mais (mesmo aberta).
        var now = DateTime.UtcNow;
        var late = new GroupBuy(Guid.NewGuid(), f.TerritoryId, organizer, "Mudas", "", "kg", 10, new[] { new GroupBuyTier(1, 1000) },
            now.AddMinutes(-1), GroupBuyStatus.Open, now.AddDays(-2), now.AddDays(-2));
        await f.Repo.AddAsync(late, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, (await f.Service.JoinAsync(ana, late.Id, 1, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task List_HidesBlockedOrganizers_BeforePaging()
    {
        var f = Create();
        var viewer = await MemberAsync(f, MembershipRole.Resident);
        var blocked = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        await f.Blocks.AddAsync(new UserBlock(viewer, blocked, DateTime.UtcNow), CancellationToken.None);

        // As do bloqueado fecham antes e viriam primeiro na ordem.
        for (var i = 0; i < 2; i++)
        {
            await f.Service.CreateAsync(blocked, Input(f, deadline: DateTime.UtcNow.AddDays(2 + i)), CancellationToken.None);
        }

        for (var i = 0; i < 3; i++)
        {
            await f.Service.CreateAsync(other, Input(f, deadline: DateTime.UtcNow.AddDays(10 + i)), CancellationToken.None);
        }

        var first = await f.Service.ListAsync(viewer, f.TerritoryId, false, 1, 2, CancellationToken.None);
        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.All(first.Items, i => Assert.Equal(other, i.GroupBuy.OrganizerUserId));

        var second = await f.Service.ListAsync(viewer, f.TerritoryId, false, 2, 2, CancellationToken.None);
        Assert.Equal(other, Assert.Single(second.Items).GroupBuy.OrganizerUserId);
        Assert.False(second.HasMore);
    }

    private static async Task<GroupBuy> OpenRecurringAsync(Fixture f, Guid organizer)
    {
        var result = await f.Service.CreateAsync(organizer, Input(f) with { Recurrence = GroupBuyRecurrence.Weekly }, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Summary.GroupBuy;
    }

    [Fact]
    public async Task Confirm_OfARecurringBuy_OpensTheNextRoundEmpty_AndSaysSoInTheSameNotice()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var first = await OpenRecurringAsync(f, organizer);
        await f.Service.JoinAsync(ana, first.Id, 12, CancellationToken.None);

        var confirmed = await f.Service.ConfirmAsync(organizer, first.Id, CancellationToken.None);

        var nextId = Assert.IsType<Guid>(confirmed.Value!.Summary.GroupBuy.NextRoundId);
        var next = (await f.Service.GetAsync(ana, nextId, CancellationToken.None)).Value!.Summary;
        Assert.True(next.IsJoinable);
        Assert.Equal(0, next.TotalQuantity);
        Assert.Null(next.MyQuantity);
        Assert.Equal(first.DeadlineUtc.AddDays(7), next.GroupBuy.DeadlineUtc);
        Assert.Equal(GroupBuyRecurrence.Weekly, next.GroupBuy.Recurrence);
        Assert.Contains("próxima rodada", Assert.Single(f.Dispatched).Body);
        Assert.Equal(nextId, Assert.Single((await f.Service.ListAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items).GroupBuy.Id);
    }

    [Fact]
    public async Task NoNextRound_WhenItDoesNotRepeat_WasCancelled_OrTheOrganizerIsNoLongerResident()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);

        var once = await OpenAsync(f, organizer);
        await f.Service.JoinAsync(ana, once.Id, 1, CancellationToken.None);
        Assert.Null((await f.Service.ConfirmAsync(organizer, once.Id, CancellationToken.None)).Value!.Summary.GroupBuy.NextRoundId);
        Assert.DoesNotContain("próxima rodada", Assert.Single(f.Dispatched).Body);

        var cancelled = await OpenRecurringAsync(f, organizer);
        Assert.Null((await f.Service.CancelAsync(organizer, cancelled.Id, CancellationToken.None)).Value!.Summary.GroupBuy.NextRoundId);

        // Uma compra de quem hoje é visitante: fecha a que está aberta, mas não abre outra.
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var now = DateTime.UtcNow;
        var old = new GroupBuy(Guid.NewGuid(), f.TerritoryId, visitor, "Mudas", "", "kg", 10, new[] { new GroupBuyTier(1, 1000) },
            now.AddDays(1), GroupBuyStatus.Open, now, now, GroupBuyRecurrence.Weekly);
        await f.Repo.AddAsync(old, CancellationToken.None);
        await f.Service.JoinAsync(ana, old.Id, 1, CancellationToken.None);
        Assert.Null((await f.Service.ConfirmAsync(visitor, old.Id, CancellationToken.None)).Value!.Summary.GroupBuy.NextRoundId);

        Assert.Empty((await f.Service.ListAsync(ana, f.TerritoryId, false, 1, 20, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task OnlyTheOrganizer_ChangesHowItRepeats_AndOnlyWhileOpen()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenRecurringAsync(f, organizer);
        await f.Service.JoinAsync(ana, groupBuy.Id, 1, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden,
            (await f.Service.SetRecurrenceAsync(ana, groupBuy.Id, GroupBuyRecurrence.None, CancellationToken.None)).Error);
        var stopped = await f.Service.SetRecurrenceAsync(organizer, groupBuy.Id, GroupBuyRecurrence.None, CancellationToken.None);
        Assert.Equal(GroupBuyRecurrence.None, stopped.Value!.Summary.GroupBuy.Recurrence);

        Assert.Null((await f.Service.ConfirmAsync(organizer, groupBuy.Id, CancellationToken.None)).Value!.Summary.GroupBuy.NextRoundId);
        Assert.Equal(CommunityError.Conflict,
            (await f.Service.SetRecurrenceAsync(organizer, groupBuy.Id, GroupBuyRecurrence.Weekly, CancellationToken.None)).Error);
    }

    // AC-F17-13
    [Fact]
    public async Task OnlyTheOrganizer_AsksWhatComesNext_WhileOpenAndRepeating()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var once = await OpenAsync(f, organizer);
        var weekly = await OpenRecurringAsync(f, organizer);
        string[] items = { " Pão ", "Mel" };

        Assert.Equal(CommunityError.Conflict, (await f.Service.SetNextItemsAsync(organizer, once.Id, items, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.SetNextItemsAsync(ana, weekly.Id, items, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.SetNextItemsAsync(organizer, weekly.Id, new[] { "Pão" }, CancellationToken.None)).Error);
        var asked = await f.Service.SetNextItemsAsync(organizer, weekly.Id, items, CancellationToken.None);
        Assert.Equal(new[] { new GroupBuyItemVotes("Pão", 0), new GroupBuyItemVotes("Mel", 0) }, asked.Value!.Summary.NextItems!.Options);
        var cleared = await f.Service.SetNextItemsAsync(organizer, weekly.Id, Array.Empty<string>(), CancellationToken.None);
        Assert.Null(cleared.Value!.Summary.NextItems);

        await f.Service.CancelAsync(organizer, weekly.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, (await f.Service.SetNextItemsAsync(organizer, weekly.Id, items, CancellationToken.None)).Error);
    }

    // AC-F17-14
    [Fact]
    public async Task WhoJoined_Votes_ChangesQuantityWithoutLosingTheVote_AndTheChosenItemsComeNext()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Visitor);
        var groupBuy = await OpenRecurringAsync(f, organizer);
        Task<CommunityResult<GroupBuyDetail>> VoteAsync(Guid who, params string[] choices) =>
            f.Service.VoteNextItemsAsync(who, groupBuy.Id, choices, CancellationToken.None);
        await f.Service.JoinAsync(ana, groupBuy.Id, 1, CancellationToken.None);
        await f.Service.JoinAsync(bia, groupBuy.Id, 1, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, (await VoteAsync(ana, "Pão")).Error);
        await f.Service.SetNextItemsAsync(organizer, groupBuy.Id, new[] { "Pão", "Mel", "Ovos" }, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, (await VoteAsync(organizer, "Pão")).Error);
        Assert.Equal(CommunityError.NotFound, (await VoteAsync(Guid.NewGuid(), "Pão")).Error);
        Assert.Equal(CommunityError.Invalid, (await VoteAsync(ana, "Queijo")).Error);
        Assert.True((await VoteAsync(ana, "Mel")).IsSuccess);
        Assert.True((await VoteAsync(ana, "ovos", "Pão")).IsSuccess);
        await VoteAsync(bia, "Pão");
        await f.Service.JoinAsync(ana, groupBuy.Id, 3, CancellationToken.None);

        var seen = (await f.Service.GetAsync(ana, groupBuy.Id, CancellationToken.None)).Value!.Summary.NextItems!;
        Assert.Equal(new[] { new GroupBuyItemVotes("Pão", 2), new GroupBuyItemVotes("Mel", 0), new GroupBuyItemVotes("Ovos", 1) }, seen.Options);
        Assert.Equal(2, seen.VoterCount);
        Assert.Equal(new[] { "Pão", "Ovos" }, seen.Mine);

        // A lista mudou enquanto a pessoa votava: nada é gravado e o voto anterior fica.
        Assert.False(await f.Repo.TrySetNextItemVotesAsync(
            groupBuy.Id, ana, new[] { "Pão", "Queijo" }, new[] { "Queijo" }, DateTime.UtcNow, CancellationToken.None));
        Assert.Equal(new[] { "Pão", "Ovos" }, (await f.Repo.GetParticipantAsync(groupBuy.Id, ana, CancellationToken.None))!.NextItemVotes);

        // Quem sai da compra leva o voto junto.
        await f.Service.LeaveAsync(bia, groupBuy.Id, CancellationToken.None);
        var closed = await f.Service.ConfirmAsync(organizer, groupBuy.Id, CancellationToken.None);
        Assert.Equal(1, closed.Value!.Summary.NextItems!.VoterCount);
        var next = (await f.Service.GetAsync(ana, closed.Value.Summary.GroupBuy.NextRoundId!.Value, CancellationToken.None)).Value!.Summary;
        Assert.Equal(new[] { "Pão", "Ovos" }, next.GroupBuy.Items);
        Assert.Equal((3, 0), (next.NextItems!.Options.Count, next.NextItems.VoterCount));
        Assert.Equal(CommunityError.Conflict, (await VoteAsync(ana, "Mel")).Error);
    }

    // AC-F17-16
    [Fact]
    public async Task Pickup_IsSeenOnlyByWhoOrganizedAndWhoJoined_AndGoesToTheNextRound()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var created = await f.Service.CreateAsync(
            organizer, Input(f) with { Recurrence = GroupBuyRecurrence.Weekly, Pickup = " Praça, sábado às 9h " }, CancellationToken.None);
        var id = created.Value!.Summary.GroupBuy.Id;
        await f.Service.JoinAsync(ana, id, 1, CancellationToken.None);
        async Task<string?> SeenByAsync(Guid who) => (await f.Service.GetAsync(who, id, CancellationToken.None)).Value!.Summary.Pickup;

        Assert.Equal("Praça, sábado às 9h", await SeenByAsync(organizer));
        Assert.Equal("Praça, sábado às 9h", await SeenByAsync(ana));
        Assert.Null(await SeenByAsync(bia));
        var closed = await f.Service.ConfirmAsync(organizer, id, CancellationToken.None);
        var next = await f.Repo.GetByIdAsync(closed.Value!.Summary.GroupBuy.NextRoundId!.Value, CancellationToken.None);
        Assert.Equal("Praça, sábado às 9h", next!.Pickup);
    }

    // AC-F17-17
    [Fact]
    public async Task OnlyTheOrganizer_ChangesThePickup_AndOnceClosedWhoJoinedIsTold()
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var groupBuy = await OpenAsync(f, organizer);
        await f.Service.JoinAsync(organizer, groupBuy.Id, 1, CancellationToken.None);
        await f.Service.JoinAsync(ana, groupBuy.Id, 1, CancellationToken.None);
        Task<CommunityResult<GroupBuyDetail>> SetAsync(Guid who, string? pickup) =>
            f.Service.SetPickupAsync(who, groupBuy.Id, pickup, CancellationToken.None);

        Assert.Equal(CommunityError.Forbidden, (await SetAsync(ana, "Praça")).Error);
        Assert.Equal(CommunityError.Invalid, (await SetAsync(organizer, new string('a', GroupBuy.MaxPickupLength + 1))).Error);
        IReadOnlyList<NotificationDispatchPayload> Told() => f.Dispatched.Where(m => m.Kind == "groupbuy.pickup").ToList();
        Assert.Equal("Praça", (await SetAsync(organizer, "Praça")).Value!.Summary.Pickup);
        Assert.Empty(Told());

        await f.Service.ConfirmAsync(organizer, groupBuy.Id, CancellationToken.None);
        await SetAsync(organizer, "Praça");
        Assert.Empty(Told());
        await SetAsync(organizer, "Escola, domingo às 10h");
        var told = Assert.Single(Told());
        Assert.Equal(ana, Assert.Single(told.Recipients));
        // O aviso não leva o local: ele só aparece na compra.
        Assert.DoesNotContain("Escola", told.Body);
        Assert.Null((await SetAsync(organizer, " ")).Value!.Summary.Pickup);
        Assert.Single(Told());

        var cancelled = await OpenAsync(f, organizer);
        await f.Service.CancelAsync(organizer, cancelled.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, (await f.Service.SetPickupAsync(organizer, cancelled.Id, "Praça", CancellationToken.None)).Error);
    }

    [Theory]
    [InlineData(GroupBuyRecurrence.None)]
    [InlineData(GroupBuyRecurrence.Weekly)]
    [InlineData(GroupBuyRecurrence.Biweekly)]
    [InlineData(GroupBuyRecurrence.EveryFourWeeks)]
    public async Task Export_SaysHowTheBuyRepeats_ToWhoOrganizedAndWhoJoined(GroupBuyRecurrence recurrence)
    {
        var f = Create();
        var organizer = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var created = await f.Service.CreateAsync(organizer, Input(f) with { Recurrence = recurrence }, CancellationToken.None);
        await f.Service.JoinAsync(ana, created.Value!.Summary.GroupBuy.Id, 2, CancellationToken.None);
        if (recurrence != GroupBuyRecurrence.None)
        {
            await f.Service.SetNextItemsAsync(organizer, created.Value.Summary.GroupBuy.Id, new[] { "Pão", "Mel" }, CancellationToken.None);
            await f.Service.VoteNextItemsAsync(ana, created.Value.Summary.GroupBuy.Id, new[] { "Mel" }, CancellationToken.None);
        }

        var shared = new InMemorySharedStore();
        var exporter = new CommunityDataExporter(f.Memberships, new InMemoryReceivingAccountRepository(shared), new InMemoryDemandRepository(shared),
            f.Repo, new InMemoryStayRepository(shared), new InMemoryDeliveryRepository(shared));

        var organized = Assert.Single((await exporter.ExportAsync(organizer, CancellationToken.None)).GroupBuys);
        var joined = Assert.Single((await exporter.ExportAsync(ana, CancellationToken.None)).GroupBuys);

        Assert.Equal(("Organizer", recurrence.ToString()), (organized.Role, organized.Recurrence));
        Assert.Equal(("Participant", recurrence.ToString()), (joined.Role, joined.Recurrence));
        Assert.Empty(organized.MyNextItemVotes);
        Assert.Equal(recurrence == GroupBuyRecurrence.None ? Array.Empty<string>() : new[] { "Mel" }, joined.MyNextItemVotes);
    }
}
