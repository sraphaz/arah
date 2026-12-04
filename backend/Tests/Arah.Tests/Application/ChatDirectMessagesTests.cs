using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Chat;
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
}
