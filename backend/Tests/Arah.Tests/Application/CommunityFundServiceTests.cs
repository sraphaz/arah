using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Domain.Wallets;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Caixa comum (FASE22): pôr parte do saldo, usar para apoiar alguém e o que cada membro vê.</summary>
public sealed class CommunityFundServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private sealed class CapturingEventBus : IEventBus
    {
        public List<WalletNotificationEvent> Events { get; } = new();

        public Task PublishAsync<TEvent>(TEvent appEvent, CancellationToken cancellationToken)
            where TEvent : IAppEvent
        {
            if (appEvent is WalletNotificationEvent e) Events.Add(e);
            return Task.CompletedTask;
        }
    }

    private sealed class CountingUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }
        public Task CommitAsync(CancellationToken cancellationToken) { Commits++; return Task.CompletedTask; }
        public Task BeginTransactionAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> HasActiveTransactionAsync(CancellationToken cancellationToken) => Task.FromResult(false);
    }

    /// <summary>Um território com a curadora Ana, Marta (100 de saldo) e Bruno.</summary>
    private sealed class Territory
    {
        private readonly InMemorySharedStore _shared = new();
        private readonly InMemoryTerritoryMembershipRepository _memberships;
        private readonly InMemoryMembershipCapabilityRepository _capabilities;
        private readonly InMemoryUserRepository _users;

        private Territory()
        {
            _memberships = new InMemoryTerritoryMembershipRepository(_shared);
            _capabilities = new InMemoryMembershipCapabilityRepository(_shared);
            _users = new InMemoryUserRepository(_shared);
            Ledger = new InMemoryCommunityWalletRepository(_shared);
            var access = new AccessEvaluator(
                _memberships,
                _capabilities,
                new InMemorySystemPermissionRepository(_shared),
                new MembershipAccessRules(_memberships, new InMemoryMembershipSettingsRepository(_shared), _users, new InMemoryFeatureFlagService()),
                CacheTestHelper.CreateDistributedCacheService());
            Wallet = new CommunityWalletService(Ledger, _memberships, access, _users, new InMemoryUserBlockRepository(new InMemoryDataStore()),
                Bus, new CommunityWalletOptions { MaxTransfer = 90, TransferPresets = new long[] { 10 } }, Ledger, UnitOfWork);
            Fund = new CommunityFundService(Ledger, Wallet, _memberships, access, _users, Bus, UnitOfWork);
        }

        public Guid Id { get; } = Guid.NewGuid();
        public Guid Curator { get; private set; }
        public Guid Marta { get; private set; }
        public Guid Bruno { get; private set; }
        public InMemoryCommunityWalletRepository Ledger { get; }
        public CommunityWalletService Wallet { get; }
        public CommunityFundService Fund { get; }
        public CapturingEventBus Bus { get; } = new();
        public CountingUnitOfWork UnitOfWork { get; } = new();

        public static async Task<Territory> CreateAsync()
        {
            var t = new Territory();
            t.Curator = await t.MemberAsync("Curadora Ana", curator: true);
            t.Marta = await t.MemberAsync("Dona Marta");
            t.Bruno = await t.MemberAsync("Bruno");
            Ok(await t.Wallet.CreditAsync(t.Curator, new CreditInput(t.Id, t.Marta, 100, "Mutirão", null), Ct));
            t.Bus.Events.Clear();
            return t;
        }

        public Task<CommunityResult<FundSummary>> ContributeAsync(Guid userId, long amount, string? key = null) =>
            Fund.ContributeAsync(userId, new FundContributionInput(Id, amount, key), Ct);

        public Task<CommunityResult<FundEntryView>> AllocateAsync(Guid curatorId, Guid toUserId, long amount, string purpose = "Conserto do telhado", string? key = null) =>
            Fund.AllocateAsync(curatorId, new FundAllocationInput(Id, toUserId, amount, purpose, key), Ct);

        public Task<long> WalletOfAsync(Guid userId) => Ledger.GetBalanceAsync(Id, userId, Ct);

        private async Task<Guid> MemberAsync(string name, bool curator = false)
        {
            var userId = Guid.NewGuid();
            await _users.AddAsync(
                new User(userId, name, null, "123.456.789-00", null, null, null, "google", $"ext-{userId:N}",
                    false, null, null, null, UserIdentityVerificationStatus.Unverified, null, null, null, null, DateTime.UtcNow),
                Ct);
            var membershipId = Guid.NewGuid();
            await _memberships.AddAsync(
                new TerritoryMembership(membershipId, userId, Id, MembershipRole.Resident, ResidencyVerification.GeoVerified, null, null, DateTime.UtcNow), Ct);
            if (curator)
            {
                await _capabilities.AddAsync(
                    new MembershipCapability(Guid.NewGuid(), membershipId, MembershipCapabilityType.Curator, DateTime.UtcNow, null, null, "teste"), Ct);
            }

            return userId;
        }
    }

    private static T Ok<T>(CommunityResult<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    [Fact]
    public async Task Contributing_MovesPartOfMyBalance_OnlyOnce_AndNeverMoreThanIHave()
    {
        var t = await Territory.CreateAsync();

        Assert.Equal(CommunityError.Conflict, (await t.ContributeAsync(t.Bruno, 1)).Error);
        Assert.Equal(CommunityError.Invalid, (await t.ContributeAsync(t.Marta, 0)).Error);
        Assert.Equal(CommunityError.Invalid, (await t.ContributeAsync(t.Marta, 91)).Error);
        Assert.Equal(CommunityError.Forbidden, (await t.ContributeAsync(Guid.NewGuid(), 10)).Error);

        Assert.Equal(60, Ok(await t.ContributeAsync(t.Marta, 60, "k1")).Balance);
        // O app repetiu o pedido (rede caiu): não põe de novo.
        Assert.Equal(60, Ok(await t.ContributeAsync(t.Marta, 60, "k1")).Balance);
        Assert.Equal(CommunityError.Conflict, (await t.ContributeAsync(t.Marta, 41)).Error);

        Assert.Equal(40, await t.WalletOfAsync(t.Marta));
    }

    [Fact]
    public async Task OnlyCuratorsUseTheFund_ForSomeoneElse_WithAPurpose_UpToWhatItHas()
    {
        var t = await Territory.CreateAsync();
        Ok(await t.ContributeAsync(t.Marta, 60));

        Assert.Equal(CommunityError.Forbidden, (await t.AllocateAsync(t.Marta, t.Bruno, 10)).Error);
        Assert.Equal(CommunityError.Invalid, (await t.AllocateAsync(t.Curator, t.Curator, 10)).Error);
        Assert.Equal(CommunityError.Invalid, (await t.AllocateAsync(t.Curator, t.Bruno, 0)).Error);
        Assert.Equal(CommunityError.Invalid, (await t.AllocateAsync(t.Curator, t.Bruno, 10, " a ")).Error);
        Assert.Equal(CommunityError.NotFound, (await t.AllocateAsync(t.Curator, Guid.NewGuid(), 10)).Error);
        Assert.Equal(CommunityError.Conflict, (await t.AllocateAsync(t.Curator, t.Bruno, 61)).Error);
        Assert.Empty(t.Bus.Events);

        var commits = t.UnitOfWork.Commits;
        var used = Ok(await t.AllocateAsync(t.Curator, t.Bruno, 50, key: "k1"));
        Ok(await t.AllocateAsync(t.Curator, t.Bruno, 50, key: "k1"));

        Assert.Equal((-50, "Bruno", "Curadora Ana"), (used.Change, used.RecipientName, used.CuratorName));
        Assert.Equal(50, await t.WalletOfAsync(t.Bruno));
        Assert.Equal(10, Ok(await t.Fund.GetAsync(t.Marta, t.Id, Ct)).Balance);
        var notice = Assert.Single(t.Bus.Events);
        Assert.Equal((t.Bruno, WalletNotificationKind.FundAllocated, 50L), (notice.RecipientUserId, notice.Kind, notice.Amount));
        Assert.Equal(commits + 1, t.UnitOfWork.Commits);
    }

    [Fact]
    public async Task MembersSeeEveryMovement_ButNotWhoContributed()
    {
        var t = await Territory.CreateAsync();
        Ok(await t.ContributeAsync(t.Marta, 60));
        Ok(await t.AllocateAsync(t.Curator, t.Bruno, 20));

        var seenByBruno = Ok(await t.Fund.ListEntriesAsync(t.Bruno, t.Id, 1, 20, Ct)).Items;
        var contribution = Assert.Single(seenByBruno, e => e.Change == 60);
        Assert.Equal((false, null, null), (contribution.Mine, contribution.RecipientName, contribution.CuratorName));
        var allocation = Assert.Single(seenByBruno, e => e.Change == -20);
        Assert.Equal((true, "Bruno", "Conserto do telhado"), (allocation.Mine, allocation.RecipientName, allocation.Entry.Note));

        var seenByMarta = Ok(await t.Fund.ListEntriesAsync(t.Marta, t.Id, 1, 1, Ct));
        Assert.True(seenByMarta.HasMore);
        Assert.True(Assert.Single(Ok(await t.Fund.ListEntriesAsync(t.Marta, t.Id, 2, 1, Ct)).Items).Mine);

        Assert.False(Ok(await t.Fund.GetAsync(t.Marta, t.Id, Ct)).CanAllocate);
        Assert.True(Ok(await t.Fund.GetAsync(t.Curator, t.Id, Ct)).CanAllocate);
        Assert.Equal(CommunityError.Forbidden, (await t.Fund.GetAsync(Guid.NewGuid(), t.Id, Ct)).Error);
        Assert.Equal(CommunityError.Forbidden, (await t.Fund.ListEntriesAsync(Guid.NewGuid(), t.Id, 1, 20, Ct)).Error);
    }

    [Fact]
    public async Task TheFund_DoesNotChangeHowMuchExists_NorTheMonthlyCredits()
    {
        var t = await Territory.CreateAsync();
        Ok(await t.ContributeAsync(t.Marta, 60));
        Ok(await t.AllocateAsync(t.Curator, t.Bruno, 20));

        var summary = Ok(await t.Wallet.GetSummaryAsync(t.Marta, t.Id, Ct));
        Assert.Equal((40, 100, 100), (summary.Balance, summary.InCirculation, summary.CreditedThisMonth));
        Assert.Equal(0, await t.Ledger.GetFundBalanceAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public void TheNotice_SaysWhoReleasedItAndWhatFor()
    {
        var (kind, title, body) = WalletNotificationHandler.BuildMessage(new WalletNotificationEvent(
            Guid.NewGuid(), WalletNotificationKind.FundAllocated, Guid.NewGuid(), 50, "Curadora Ana", "Conserto do telhado", DateTime.UtcNow, "Concha", "Ç"));

        Assert.Equal(("wallet.fund", "Você recebeu Ç 50 da caixa comum"), (kind, title));
        Assert.Equal("Curadora Ana liberou o apoio: \"Conserto do telhado\".", body);
    }
}
