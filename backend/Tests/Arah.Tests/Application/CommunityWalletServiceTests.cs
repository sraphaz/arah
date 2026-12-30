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

/// <summary>
/// Carteira territorial (FASE22): créditos da curadoria (motivo, teto, lista pública), envios entre
/// vizinhos (saldo, chave repetida, bloqueio), movimentações e avisos.
/// </summary>
public sealed class CommunityWalletServiceTests
{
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

    private sealed record Fixture(
        CommunityWalletService Service,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryMembershipCapabilityRepository Capabilities,
        InMemoryUserRepository Users,
        InMemoryUserBlockRepository Blocks,
        InMemoryCommunityWalletRepository Wallets,
        CapturingEventBus Bus,
        CountingUnitOfWork UnitOfWork,
        Guid TerritoryId);

    private static Fixture Create(long monthlyCap = 1_000)
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var capabilities = new InMemoryMembershipCapabilityRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            capabilities,
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var blocks = new InMemoryUserBlockRepository(data);
        var wallets = new InMemoryCommunityWalletRepository(shared);
        var bus = new CapturingEventBus();
        var unitOfWork = new CountingUnitOfWork();
        var service = new CommunityWalletService(wallets, memberships, access, users, blocks, bus,
            new CommunityWalletOptions { MonthlyCreditCap = monthlyCap }, wallets, unitOfWork);
        return new Fixture(service, memberships, capabilities, users, blocks, wallets, bus, unitOfWork, Guid.NewGuid());
    }

    private static async Task<Guid> MemberAsync(Fixture f, string name, MembershipRole role = MembershipRole.Resident, bool curator = false)
    {
        var userId = Guid.NewGuid();
        await f.Users.AddAsync(
            new User(userId, name, null, "123.456.789-00", null, null, null, "google", $"ext-{userId:N}",
                false, null, null, null, UserIdentityVerificationStatus.Unverified, null, null, null, null, DateTime.UtcNow),
            CancellationToken.None);
        var membershipId = Guid.NewGuid();
        await f.Memberships.AddAsync(
            new TerritoryMembership(membershipId, userId, f.TerritoryId, role,
                role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
                null, null, DateTime.UtcNow),
            CancellationToken.None);
        if (curator)
        {
            await f.Capabilities.AddAsync(
                new MembershipCapability(Guid.NewGuid(), membershipId, MembershipCapabilityType.Curator, DateTime.UtcNow, null, null, "teste"),
                CancellationToken.None);
        }

        return userId;
    }

    private static T Ok<T>(CommunityResult<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!;
    }

    [Fact]
    public async Task OnlyCuratorsCredit_WithAReason_WithinTheMonthlyCap_AndCreditsArePublic()
    {
        var f = Create(monthlyCap: 300);
        var curator = await MemberAsync(f, "Curadora Ana", curator: true);
        var marta = await MemberAsync(f, "Dona Marta");
        var bruno = await MemberAsync(f, "Bruno");
        var ct = CancellationToken.None;

        var notCurator = await f.Service.CreditAsync(bruno, new CreditInput(f.TerritoryId, marta, 50, "Mutirão do costão", null), ct);
        Assert.Equal(CommunityError.Forbidden, notCurator.Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 50, " ", null), ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, curator, 50, "Eu mesma", null), ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, new CommunityWalletOptions().MaxCredit + 1, "Demais", null), ct)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, Guid.NewGuid(), 10, "Quem?", null), ct)).Error);

        var credit = Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 200, "Mutirão do costão", "k1"), ct));
        Assert.Equal("Dona Marta", credit.RecipientName);
        Assert.Equal("Curadora Ana", credit.CuratorName);
        // A mesma chave não credita de novo.
        Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 200, "Mutirão do costão", "k1"), ct));
        Assert.Equal(200, await f.Wallets.GetBalanceAsync(f.TerritoryId, marta, ct));

        var overCap = await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, bruno, 150, "Plantio", null), ct);
        Assert.Equal(CommunityError.Conflict, overCap.Error);
        Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, bruno, 100, "Plantio", null), ct));

        var notice = Assert.Single(f.Bus.Events, e => e.RecipientUserId == marta);
        Assert.Equal(WalletNotificationKind.Credited, notice.Kind);
        Assert.Equal(200, notice.Amount);

        var summary = Ok(await f.Service.GetSummaryAsync(bruno, f.TerritoryId, ct));
        Assert.Equal(100, summary.Balance);
        Assert.Equal(300, summary.InCirculation);
        Assert.Equal(300, summary.CreditedThisMonth);
        Assert.False(summary.CanCredit);
        Assert.True(Ok(await f.Service.GetSummaryAsync(curator, f.TerritoryId, ct)).CanCredit);

        // Lista pública: qualquer membro vê quem deu, para quem e por quê.
        var credits = await f.Service.ListCreditsAsync(bruno, f.TerritoryId, 1, 20, ct);
        Assert.Equal(2, credits.Items.Count);
        Assert.Contains(credits.Items, c => c.RecipientName == "Dona Marta" && c.Entry.Note == "Mutirão do costão");
        Assert.Equal(CommunityError.Forbidden, (await f.Service.GetSummaryAsync(Guid.NewGuid(), f.TerritoryId, ct)).Error);
    }

    [Fact]
    public async Task Transfers_NeedBalance_DoNotRepeat_RespectBlocks_AndShowInBothHistories()
    {
        var f = Create();
        var curator = await MemberAsync(f, "Curadora Ana", curator: true);
        var marta = await MemberAsync(f, "Dona Marta");
        var bruno = await MemberAsync(f, "Bruno", MembershipRole.Visitor);
        var blocker = await MemberAsync(f, "Quem bloqueou");
        var ct = CancellationToken.None;
        Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 100, "Mutirão", null), ct));
        f.Bus.Events.Clear();

        Assert.Equal(CommunityError.Conflict,
            (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, bruno, 101, null, null), ct)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, marta, 10, null, null), ct)).Error);
        Assert.Equal(CommunityError.Invalid,
            (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, bruno, 0, null, null), ct)).Error);
        Assert.Equal(CommunityError.NotFound,
            (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, Guid.NewGuid(), 10, null, null), ct)).Error);
        await f.Blocks.AddAsync(new UserBlock(blocker, marta, DateTime.UtcNow), ct);
        Assert.Equal(CommunityError.NotFound,
            (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, blocker, 10, null, null), ct)).Error);

        var sent = Ok(await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, bruno, 30, "pela entrega", "envio-1"), ct));
        Assert.Equal(-30, sent.Entry.Amount);
        Assert.Equal("Bruno", sent.CounterpartyName);
        // O app repetiu o pedido (rede caiu): não envia de novo.
        Ok(await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, bruno, 30, "pela entrega", "envio-1"), ct));

        Assert.Equal(70, await f.Wallets.GetBalanceAsync(f.TerritoryId, marta, ct));
        Assert.Equal(30, await f.Wallets.GetBalanceAsync(f.TerritoryId, bruno, ct));
        var notice = Assert.Single(f.Bus.Events);
        Assert.Equal(bruno, notice.RecipientUserId);
        Assert.Equal("Dona Marta", notice.FromName);
        Assert.Equal("pela entrega", notice.Note);

        var martaHistory = await f.Service.ListEntriesAsync(marta, f.TerritoryId, 1, 20, ct);
        Assert.Equal(new long[] { -30, 100 }, martaHistory.Items.Select(i => i.Entry.Amount));
        Assert.Equal("Curadora Ana", martaHistory.Items[1].CounterpartyName);
        var brunoHistory = await f.Service.ListEntriesAsync(bruno, f.TerritoryId, 1, 20, ct);
        Assert.Equal("Dona Marta", Assert.Single(brunoHistory.Items).CounterpartyName);

        // Envios não criam moeda: o que existe continua 100.
        Assert.Equal(100, Ok(await f.Service.GetSummaryAsync(marta, f.TerritoryId, ct)).InCirculation);
    }

    [Fact]
    public async Task Recipients_AreMembersByName_WithoutMeOrBlocked()
    {
        var f = Create();
        var me = await MemberAsync(f, "Ana Ribeiro");
        var marta = await MemberAsync(f, "Dona Marta");
        await MemberAsync(f, "Martinho", MembershipRole.Visitor);
        var blocked = await MemberAsync(f, "Marta Bloqueada");
        await f.Blocks.AddAsync(new UserBlock(me, blocked, DateTime.UtcNow), CancellationToken.None);

        var found = await f.Service.SearchRecipientsAsync(me, f.TerritoryId, "mart", CancellationToken.None);

        Assert.Equal(new[] { "Dona Marta", "Martinho" }.OrderBy(x => x), found.Select(r => r.DisplayName).OrderBy(x => x));
        Assert.True(found.Single(r => r.UserId == marta).IsResident);
        Assert.Empty(await f.Service.SearchRecipientsAsync(Guid.NewGuid(), f.TerritoryId, "mart", CancellationToken.None));
    }

    [Fact]
    public void LedgerEntries_AreValidated_AndNoticesShowTheValue()
    {
        Assert.Throws<ArgumentException>(() => new CommunityLedgerEntry(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0,
            LedgerEntryKind.Transfer, Guid.NewGuid(), null, null, null, DateTime.UtcNow));
        Assert.Throws<ArgumentException>(() => new CommunityLedgerEntry(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5,
            LedgerEntryKind.Transfer, Guid.NewGuid(), null, new string('x', CommunityCurrency.MaxNoteLength + 1), null, DateTime.UtcNow));

        var (kind, title, body) = WalletNotificationHandler.BuildMessage(new WalletNotificationEvent(
            Guid.NewGuid(), WalletNotificationKind.Received, Guid.NewGuid(), 30, "Dona Marta", "pela entrega", DateTime.UtcNow, "Concha", "Ç"));
        Assert.Equal("wallet.received", kind);
        Assert.Equal("Você recebeu Ç 30", title);
        Assert.Contains("enviou Concha", body);
        Assert.Contains("Dona Marta", body);
        Assert.Contains("pela entrega", body);
    }

    [Fact]
    public async Task Settings_DefaultToTheDeploy_AndOnlyCuratorsAdjustThem_WhichChangesTheRules()
    {
        var f = Create(monthlyCap: 1_000);
        var curator = await MemberAsync(f, "Curadora Ana", curator: true);
        var marta = await MemberAsync(f, "Dona Marta");
        var ct = CancellationToken.None;

        var defaults = await f.Service.GetSettingsAsync(f.TerritoryId, ct);
        Assert.Equal("Aratá", defaults.CurrencyName);
        Assert.Equal(1_000, defaults.MonthlyCreditCap);
        Assert.Equal(new long[] { 20, 50, 80, 120 }, defaults.TransferPresets);
        Assert.Null(defaults.UpdatedByUserId);

        var input = new WalletSettingsInput("Concha", "Ç", 100, 40, 60, new long[] { 40, 10, 10 }, new long[] { 60 });
        Assert.Equal(CommunityError.Forbidden, (await f.Service.UpdateSettingsAsync(marta, f.TerritoryId, input, ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input with { CurrencyName = " " }, ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input with { TransferPresets = new long[] { 41 } }, ct)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input with { MaxTransfer = 2_000_000 }, ct)).Error);

        var saved = Ok(await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input, ct));
        Assert.Equal(new long[] { 10, 40 }, saved.TransferPresets);
        Assert.Equal(curator, saved.UpdatedByUserId);

        var summary = Ok(await f.Service.GetSummaryAsync(marta, f.TerritoryId, ct));
        Assert.Equal("Concha", summary.Settings.CurrencyName);
        Assert.Equal(100, summary.Settings.MonthlyCreditCap);

        // Os novos limites valem: crédito acima de 60 recusa; teto de 100 no mês.
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 61, "Mutirão", null), ct)).Error);
        Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 60, "Mutirão", null), ct));
        Assert.Equal(CommunityError.Conflict, (await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 41, "Feira", null), ct)).Error);
        Assert.Equal("Ç", f.Bus.Events.Last().CurrencySymbol);

        Assert.Equal(CommunityError.Invalid, (await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, curator, 41, null, null), ct)).Error);
        Ok(await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, curator, 40, null, null), ct));
    }

    [Fact]
    public async Task RulesHistory_SaysWhatChanged_WhoChangedIt_AndIsSeenByEveryMember()
    {
        var f = Create(monthlyCap: 1_000);
        var curator = await MemberAsync(f, "Curadora Ana", curator: true);
        var marta = await MemberAsync(f, "Dona Marta");
        var ct = CancellationToken.None;
        var input = new WalletSettingsInput("Aratá", new CommunityWalletOptions().CurrencySymbol, 1_500, 10_000, 500,
            CommunityWalletOptions.DefaultTransferPresets, new long[] { 30, 10 });

        Assert.Empty(Ok(await f.Service.ListRulesHistoryAsync(marta, f.TerritoryId, 1, 20, ct)).Items);
        Ok(await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input, ct));
        Ok(await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input, ct)); // salvar sem mudar nada não entra
        Ok(await f.Service.UpdateSettingsAsync(curator, f.TerritoryId, input with { MonthlyCreditCap = 0 }, ct));
        Assert.Equal(CommunityError.Forbidden, (await f.Service.UpdateSettingsAsync(marta, f.TerritoryId, input, ct)).Error);

        var history = Ok(await f.Service.ListRulesHistoryAsync(marta, f.TerritoryId, 1, 20, ct));
        Assert.Equal(2, history.Items.Count);
        Assert.All(history.Items, r => Assert.Equal("Curadora Ana", r.CuratorName));
        Assert.Equal(new CurrencyRuleChange(CurrencyRule.MonthlyCreditCap, "1500", "0"), Assert.Single(history.Items[0].Revision.Changes));
        Assert.Equal(
            new[]
            {
                new CurrencyRuleChange(CurrencyRule.MonthlyCreditCap, "1000", "1500"),
                new CurrencyRuleChange(CurrencyRule.CreditPresets, "10,30,50,100", "10,30")
            },
            history.Items[1].Revision.Changes);

        Assert.True(Ok(await f.Service.ListRulesHistoryAsync(marta, f.TerritoryId, 1, 1, ct)).HasMore);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.ListRulesHistoryAsync(Guid.NewGuid(), f.TerritoryId, 1, 20, ct)).Error);
    }

    [Fact]
    public void DeployDefaults_AreValidated()
    {
        Assert.Throws<ArgumentException>(() => new CommunityWalletOptions { MaxTransfer = 10, TransferPresets = new long[] { 50 } }.Defaults(Guid.NewGuid()));
        var custom = new CommunityWalletOptions { CurrencyName = "Concha", TransferPresets = new long[] { 5 } }.Defaults(Guid.NewGuid());
        Assert.Equal("Concha", custom.CurrencyName);
        Assert.Equal(new long[] { 5 }, custom.TransferPresets);
    }

    [Fact]
    public async Task Notices_AreCommitted_AfterEachTransferAndCredit_SoTheyAreNotLost()
    {
        var f = Create();
        var curator = await MemberAsync(f, "Curadora Ana", curator: true);
        var marta = await MemberAsync(f, "Dona Marta");
        var ct = CancellationToken.None;

        Ok(await f.Service.CreditAsync(curator, new CreditInput(f.TerritoryId, marta, 50, "Mutirão", "k1"), ct));
        Assert.Equal(1, f.UnitOfWork.Commits);
        Ok(await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, curator, 20, null, "t1"), ct));
        Assert.Equal(2, f.UnitOfWork.Commits);
        // Repetir a mesma chave não lança nem avisa de novo.
        Ok(await f.Service.TransferAsync(marta, new TransferInput(f.TerritoryId, curator, 20, null, "t1"), ct));
        Assert.Equal(2, f.UnitOfWork.Commits);
        Assert.Equal(2, f.Bus.Events.Count);
    }
}
