using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Chat;
using Arah.Domain.Media;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Conversas diretas (DM): abrir, reaproveitar, caixa de entrada, flag do território e bloqueios.
/// </summary>
public sealed class ChatDirectMessagesTests
{
    // Território B do store compartilhado: morador e curador são membros.
    private static readonly Guid TerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Resident = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Curator = Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private sealed record Setup(ChatService Chat, InMemoryDataStore Data, InMemoryUserBlockRepository Blocks);

    private static Setup Create(bool dmEnabled = true, bool withPreferences = false)
    {
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var flagsService = new InMemoryFeatureFlagService();
        var flags = new List<FeatureFlag> { FeatureFlag.ChatEnabled };
        if (dmEnabled) flags.Add(FeatureFlag.ChatDmEnabled);
        flagsService.SetEnabledFlags(TerritoryId, flags);

        var unitOfWork = new InMemoryUnitOfWork();
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var userRepository = new InMemoryUserRepository(shared);
        var membershipRepository = new InMemoryTerritoryMembershipRepository(shared);
        var rules = new MembershipAccessRules(
            membershipRepository,
            new InMemoryMembershipSettingsRepository(shared),
            userRepository,
            flagsService);
        var access = new AccessEvaluator(
            membershipRepository,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            rules,
            cache);
        var blocks = new InMemoryUserBlockRepository(data);

        var chat = new ChatService(
            new InMemoryChatConversationRepository(data),
            new InMemoryChatConversationParticipantRepository(data),
            new InMemoryChatMessageRepository(data),
            new InMemoryChatConversationStatsRepository(data),
            userRepository,
            new InMemoryMediaAssetRepository(data),
            new InMemoryMediaAttachmentRepository(data),
            new TerritoryMediaConfigService(
                new InMemoryTerritoryMediaConfigRepository(data),
                flagsService,
                unitOfWork,
                new InMemoryGlobalMediaLimits()),
            new FeatureFlagCacheService(flagsService, cache),
            access,
            unitOfWork,
            blocks,
            withPreferences ? new InMemoryUserPreferencesRepository(shared) : null);
        return new Setup(chat, data, blocks);
    }

    [Fact]
    public async Task OpenDirect_CreatesOnce_AndReusesForBothSides()
    {
        var s = Create();

        var first = await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None);
        var again = await s.Chat.OpenDirectAsync(TerritoryId, Curator, Resident, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(again.IsSuccess);
        Assert.Equal(first.Value!.Id, again.Value!.Id);
        Assert.Equal(ConversationKind.Direct, first.Value.Kind);
        Assert.Equal(TerritoryId, first.Value.TerritoryId);
    }

    [Fact]
    public async Task ListDirect_ShowsOtherPersonAndUnread()
    {
        var s = Create();
        var conversation = (await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).Value!;

        var sent = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "Oi! Tudo certo para o mutirão?", null, CancellationToken.None);
        Assert.True(sent.IsSuccess, sent.Error);

        var curatorInbox = await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None);
        var residentInbox = await s.Chat.ListDirectAsync(TerritoryId, Resident, CancellationToken.None);

        var item = Assert.Single(curatorInbox);
        Assert.Equal(Resident, item.OtherUserId);
        Assert.Equal("Morador Teste", item.OtherDisplayName);
        Assert.True(item.HasUnread);
        Assert.False(Assert.Single(residentInbox).HasUnread);
    }

    [Fact]
    public async Task OpenDirect_RespectsTerritoryFlag_SelfAndBlocks()
    {
        var disabled = Create(dmEnabled: false);
        Assert.True((await disabled.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).IsFailure);
        Assert.Empty(await disabled.Chat.ListDirectAsync(TerritoryId, Resident, CancellationToken.None));

        var s = Create();
        Assert.True((await s.Chat.OpenDirectAsync(TerritoryId, Resident, Resident, CancellationToken.None)).IsFailure);

        var conversation = (await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).Value!;
        await s.Blocks.AddAsync(new UserBlock(Curator, Resident, DateTime.UtcNow), CancellationToken.None);

        Assert.True((await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).IsFailure);
        var blockedSend = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "Oi?", null, CancellationToken.None);
        Assert.True(blockedSend.IsFailure);
    }

    [Fact]
    public async Task OpenDirect_NewConversation_RespectsRecipientContactVisibility()
    {
        // Sem preferências salvas vale o padrão ResidentsOnly: o curador (visitante no
        // território B) não começa conversa com o morador; o morador começa com o curador.
        var s = Create(withPreferences: true);

        var fromVisitor = await s.Chat.OpenDirectAsync(TerritoryId, Curator, Resident, CancellationToken.None);
        Assert.True(fromVisitor.IsFailure);

        var fromResident = await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None);
        Assert.True(fromResident.IsSuccess, fromResident.Error);

        // Conversa já existe: o outro lado reabre sem a regra de quem pode começar.
        var reopened = await s.Chat.OpenDirectAsync(TerritoryId, Curator, Resident, CancellationToken.None);
        Assert.True(reopened.IsSuccess, reopened.Error);
        Assert.Equal(fromResident.Value!.Id, reopened.Value!.Id);
    }

    [Fact]
    public async Task DirectConversationId_IsStableForThePair_AndPerTerritory()
    {
        var a = ChatService.DirectConversationId(TerritoryId, Resident, Curator);
        var b = ChatService.DirectConversationId(TerritoryId, Curator, Resident);
        var otherTerritory = ChatService.DirectConversationId(Guid.NewGuid(), Resident, Curator);

        Assert.Equal(a, b);
        Assert.NotEqual(a, otherTerritory);

        var s = Create();
        var opened = await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None);
        Assert.Equal(a, opened.Value!.Id);
    }

    [Fact]
    public async Task OpenDirect_ConcurrentOpens_ResultInOneConversation()
    {
        var s = Create();

        var opens = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(i => i % 2 == 0
                ? s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)
                : s.Chat.OpenDirectAsync(TerritoryId, Curator, Resident, CancellationToken.None)));

        Assert.All(opens, r => Assert.True(r.IsSuccess, r.Error));
        Assert.Single(opens.Select(r => r.Value!.Id).Distinct());
        Assert.Single(s.Data.ChatConversations, c => c.Kind == ConversationKind.Direct);
    }

    [Fact]
    public async Task ReplyingWithoutReading_KeepsIncomingUnread()
    {
        var s = Create();
        var conversation = (await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).Value!;

        var incoming = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "Chegou o peixe", null, CancellationToken.None);
        Assert.True(incoming.IsSuccess, incoming.Error);
        await Task.Delay(5);
        var reply = await s.Chat.SendTextMessageAsync(conversation.Id, Curator, "Já vou aí", null, CancellationToken.None);
        Assert.True(reply.IsSuccess, reply.Error);

        Assert.True(Assert.Single(await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None)).HasUnread);

        var read = await s.Chat.MarkReadAsync(conversation.Id, Curator, reply.Value!.Id, CancellationToken.None);
        Assert.True(read.IsSuccess, read.Error);
        Assert.False(Assert.Single(await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None)).HasUnread);
    }

    [Fact]
    public async Task MarkRead_UsesAcknowledgedMessage_AsBoundary()
    {
        var s = Create();
        var conversation = (await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).Value!;

        var first = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "Primeira", null, CancellationToken.None);
        await Task.Delay(5);
        var second = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "Segunda", null, CancellationToken.None);
        Assert.True(first.IsSuccess && second.IsSuccess);

        // O app só tinha buscado a primeira: a segunda continua não lida.
        var markFirst = await s.Chat.MarkReadAsync(conversation.Id, Curator, first.Value!.Id, CancellationToken.None);
        Assert.True(markFirst.IsSuccess, markFirst.Error);
        Assert.True(Assert.Single(await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None)).HasUnread);

        await s.Chat.MarkReadAsync(conversation.Id, Curator, second.Value!.Id, CancellationToken.None);
        Assert.False(Assert.Single(await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None)).HasUnread);

        // Confirmar de novo a mais antiga não volta o lido para trás.
        await s.Chat.MarkReadAsync(conversation.Id, Curator, first.Value.Id, CancellationToken.None);
        Assert.False(Assert.Single(await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None)).HasUnread);

        var unknown = await s.Chat.MarkReadAsync(conversation.Id, Curator, Guid.NewGuid(), CancellationToken.None);
        Assert.False(unknown.IsSuccess);
    }

    private static async Task<Guid> SeedDirectAsync(Setup s, Guid me, Guid other, DateTime lastMessageAtUtc, bool unreadForMe)
    {
        var id = Guid.NewGuid();
        var created = lastMessageAtUtc.AddHours(-1);
        await new InMemoryChatConversationRepository(s.Data).AddAsync(
            new ChatConversation(id, ConversationKind.Direct, ConversationStatus.Active, TerritoryId, null, other, created,
                null, null, null, null, null, null),
            CancellationToken.None);
        var participants = new InMemoryChatConversationParticipantRepository(s.Data);
        await participants.AddAsync(new ConversationParticipant(id, other, ConversationParticipantRole.Member, created, null, null, null, null), CancellationToken.None);
        await participants.AddAsync(new ConversationParticipant(id, me, ConversationParticipantRole.Member, created, null, null, null,
            unreadForMe ? null : lastMessageAtUtc), CancellationToken.None);
        await new InMemoryChatConversationStatsRepository(s.Data).UpsertAsync(
            new ChatConversationStats(id, Guid.NewGuid(), lastMessageAtUtc, other, "oi", 1),
            CancellationToken.None);
        return id;
    }

    [Fact]
    public async Task ListDirectPage_PagesNewestFirst_AndFlagsUnreadOutsideThePage()
    {
        var s = Create();
        var now = DateTime.UtcNow;
        var newest = await SeedDirectAsync(s, Curator, Guid.NewGuid(), now, unreadForMe: false);
        var middle = await SeedDirectAsync(s, Curator, Guid.NewGuid(), now.AddMinutes(-10), unreadForMe: false);
        var oldestUnread = await SeedDirectAsync(s, Curator, Guid.NewGuid(), now.AddMinutes(-20), unreadForMe: true);

        var first = await s.Chat.ListDirectPageAsync(TerritoryId, Curator, 1, 2, CancellationToken.None);
        var second = await s.Chat.ListDirectPageAsync(TerritoryId, Curator, 2, 2, CancellationToken.None);

        Assert.Equal(new[] { newest, middle }, first.Items.Select(i => i.ConversationId));
        Assert.True(first.HasMore);
        Assert.True(first.HasUnreadLater);
        Assert.Equal(oldestUnread, Assert.Single(second.Items).ConversationId);
        Assert.True(Assert.Single(second.Items).HasUnread);
        Assert.False(second.HasMore);
        Assert.False(second.HasUnreadLater);
    }

    [Fact]
    public async Task ListDirectPage_HidesConversationsWithBlockedPeople()
    {
        var s = Create();
        var blockedPerson = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await SeedDirectAsync(s, Curator, blockedPerson, now, unreadForMe: true);
        var kept = await SeedDirectAsync(s, Curator, Guid.NewGuid(), now.AddMinutes(-5), unreadForMe: false);
        await s.Blocks.AddAsync(new UserBlock(Curator, blockedPerson, now), CancellationToken.None);

        var page = await s.Chat.ListDirectPageAsync(TerritoryId, Curator, 1, 1, CancellationToken.None);

        Assert.Equal(kept, Assert.Single(page.Items).ConversationId);
        Assert.False(page.HasMore);
        Assert.False(page.HasUnreadLater);
    }

    [Fact]
    public async Task ListDirectPage_UnreadOnEarlierPage_IsNotReportedAsLater()
    {
        var s = Create();
        var now = DateTime.UtcNow;
        await SeedDirectAsync(s, Curator, Guid.NewGuid(), now, unreadForMe: true);
        await SeedDirectAsync(s, Curator, Guid.NewGuid(), now.AddMinutes(-10), unreadForMe: false);

        var second = await s.Chat.ListDirectPageAsync(TerritoryId, Curator, 2, 1, CancellationToken.None);

        Assert.False(Assert.Single(second.Items).HasUnread);
        Assert.False(second.HasUnreadLater);
    }
}

/// <summary>Dono do grupo não adiciona quem bloqueou (ou foi bloqueado) nem quem é de fora do território.</summary>
public sealed class ChatGroupParticipantsTests
{
    private static readonly Guid TerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Resident = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Curator = Guid.Parse("cccccccc-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task AddParticipant_RespectsBlocksAndTheGroupTerritory()
    {
        var data = new InMemoryDataStore();
        var shared = new InMemorySharedStore();
        var flags = new InMemoryFeatureFlagService();
        flags.SetEnabledFlags(TerritoryId, new List<FeatureFlag> { FeatureFlag.ChatEnabled });
        var unitOfWork = new InMemoryUnitOfWork();
        var cache = CacheTestHelper.CreateDistributedCacheService();
        var users = new InMemoryUserRepository(shared);
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, flags),
            cache);
        var blocks = new InMemoryUserBlockRepository(data);
        var chat = new ChatService(
            new InMemoryChatConversationRepository(data),
            new InMemoryChatConversationParticipantRepository(data),
            new InMemoryChatMessageRepository(data),
            new InMemoryChatConversationStatsRepository(data),
            users,
            new InMemoryMediaAssetRepository(data),
            new InMemoryMediaAttachmentRepository(data),
            new TerritoryMediaConfigService(new InMemoryTerritoryMediaConfigRepository(data), flags, unitOfWork, new InMemoryGlobalMediaLimits()),
            new FeatureFlagCacheService(flags, cache),
            access,
            unitOfWork,
            blocks);

        var group = new ChatConversation(Guid.NewGuid(), ConversationKind.Group, ConversationStatus.Active, TerritoryId, "Mutirão",
            Resident, DateTime.UtcNow, Curator, DateTime.UtcNow, null, null, null, null);
        data.ChatConversations.Add(group);
        data.ChatParticipants.Add(new ConversationParticipant(group.Id, Resident, ConversationParticipantRole.Owner, DateTime.UtcNow, null, null, null, null));

        // Quem bloqueou o dono não entra.
        await blocks.AddAsync(new UserBlock(Curator, Resident, DateTime.UtcNow), CancellationToken.None);
        var blocked = await chat.AddParticipantAsync(group.Id, Resident, Curator, CancellationToken.None);
        Assert.False(blocked.IsSuccess);
        Assert.DoesNotContain(data.ChatParticipants, p => p.ConversationId == group.Id && p.UserId == Curator);

        // Quem não tem vínculo com o território do grupo também não.
        var outsider = await chat.AddParticipantAsync(group.Id, Resident, Guid.NewGuid(), CancellationToken.None);
        Assert.False(outsider.IsSuccess);

        // Sem bloqueio e com vínculo, entra.
        await blocks.RemoveAsync(Curator, Resident, CancellationToken.None);
        var ok = await chat.AddParticipantAsync(group.Id, Resident, Curator, CancellationToken.None);
        Assert.True(ok.IsSuccess, ok.Error);
    }

    [Fact]
    public async Task PhotoAlone_IsAMessage_ButEmptyTextWithoutPhotoIsNot()
    {
        var s = Create();
        var conversation = (await s.Chat.OpenDirectAsync(TerritoryId, Resident, Curator, CancellationToken.None)).Value!;
        var photo = new MediaAsset(
            Guid.NewGuid(), Resident, MediaType.Image, "image/jpeg", "chat/foto.jpg", 2048, 800, 600, "sum", DateTime.UtcNow, null, null);
        await new InMemoryMediaAssetRepository(s.Data).AddAsync(photo, CancellationToken.None);

        var withPhoto = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "", photo.Id, CancellationToken.None);
        var empty = await s.Chat.SendTextMessageAsync(conversation.Id, Resident, "  ", null, CancellationToken.None);

        Assert.True(withPhoto.IsSuccess, withPhoto.Error);
        Assert.Equal(MessageContentType.Media, withPhoto.Value!.ContentType);
        Assert.Null(withPhoto.Value.Text);
        Assert.True(empty.IsFailure);
        var attachments = await new InMemoryMediaAttachmentRepository(s.Data).ListByMediaAssetIdAsync(photo.Id, CancellationToken.None);
        Assert.Contains(attachments, a => a.OwnerType == MediaOwnerType.ChatMessage && a.OwnerId == withPhoto.Value.Id);
        var inbox = await s.Chat.ListDirectAsync(TerritoryId, Curator, CancellationToken.None);
        Assert.Equal(ChatService.MediaPreview, Assert.Single(inbox).LastPreview);
    }
}
