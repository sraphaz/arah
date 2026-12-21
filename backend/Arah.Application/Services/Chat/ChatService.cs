using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Media;
using Arah.Application.Models;
using Arah.Application.Services.Media;
using Arah.Domain.Chat;
using Arah.Domain.Media;
using Arah.Domain.Membership;
using Arah.Domain.Users;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

public sealed class ChatService
{
    private readonly IChatConversationRepository _conversationRepository;
    private readonly IChatConversationParticipantRepository _participantRepository;
    private readonly IChatMessageRepository _messageRepository;
    private readonly IChatConversationStatsRepository _statsRepository;
    private readonly IUserRepository _userRepository;
    private readonly IMediaAssetRepository _mediaAssetRepository;
    private readonly IMediaAttachmentRepository _mediaAttachmentRepository;
    private readonly TerritoryMediaConfigService _mediaConfigService;
    private readonly FeatureFlagCacheService _featureFlags;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserBlockRepository? _userBlockRepository;
    private readonly IUserPreferencesRepository? _userPreferencesRepository;

    public ChatService(
        IChatConversationRepository conversationRepository,
        IChatConversationParticipantRepository participantRepository,
        IChatMessageRepository messageRepository,
        IChatConversationStatsRepository statsRepository,
        IUserRepository userRepository,
        IMediaAssetRepository mediaAssetRepository,
        IMediaAttachmentRepository mediaAttachmentRepository,
        TerritoryMediaConfigService mediaConfigService,
        FeatureFlagCacheService featureFlags,
        AccessEvaluator accessEvaluator,
        IUnitOfWork unitOfWork,
        IUserBlockRepository? userBlockRepository = null,
        IUserPreferencesRepository? userPreferencesRepository = null)
    {
        _conversationRepository = conversationRepository;
        _participantRepository = participantRepository;
        _messageRepository = messageRepository;
        _statsRepository = statsRepository;
        _userRepository = userRepository;
        _mediaAssetRepository = mediaAssetRepository;
        _mediaAttachmentRepository = mediaAttachmentRepository;
        _mediaConfigService = mediaConfigService;
        _featureFlags = featureFlags;
        _accessEvaluator = accessEvaluator;
        _unitOfWork = unitOfWork;
        _userBlockRepository = userBlockRepository;
        _userPreferencesRepository = userPreferencesRepository;
    }

    /// <summary>
    /// Abre (ou devolve a existente) a conversa direta entre dois membros do território.
    /// Exige as flags ChatEnabled e ChatDmEnabled, os dois como membros e nenhum bloqueio entre eles.
    /// </summary>
    public async Task<OperationResult<ChatConversation>> OpenDirectAsync(
        Guid territoryId,
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken)
    {
        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled) ||
            !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatDmEnabled))
        {
            return OperationResult<ChatConversation>.Failure("Direct messages are disabled for this territory.");
        }

        if (otherUserId == Guid.Empty || otherUserId == userId)
        {
            return OperationResult<ChatConversation>.Failure("Invalid recipient.");
        }

        var other = await _userRepository.GetByIdAsync(otherUserId, cancellationToken);
        if (other is null)
        {
            return OperationResult<ChatConversation>.Failure("User not found.");
        }

        var myRole = await _accessEvaluator.GetRoleAsync(userId, territoryId, cancellationToken);
        var otherRole = await _accessEvaluator.GetRoleAsync(otherUserId, territoryId, cancellationToken);
        if (myRole is null || otherRole is null)
        {
            return OperationResult<ChatConversation>.Failure("Both users must be members of the territory.");
        }

        if (await IsBlockedEitherWayAsync(userId, otherUserId, cancellationToken))
        {
            return OperationResult<ChatConversation>.Failure("Direct messages are not allowed between these users.");
        }

        // Um par de pessoas tem uma conversa só por território: o Id é derivado do par, então duas
        // aberturas ao mesmo tempo disputam a mesma chave primária. No processo, um lock por par evita a
        // disputa; entre instâncias, quem perde o insert devolve a conversa de quem ganhou.
        var directId = DirectConversationId(territoryId, userId, otherUserId);
        var pairLock = DirectOpenLocks.GetOrAdd(directId, _ => new SemaphoreSlim(1, 1));
        await pairLock.WaitAsync(cancellationToken);
        try
        {
            return await OpenDirectLockedAsync(directId, territoryId, userId, otherUserId, cancellationToken);
        }
        finally
        {
            pairLock.Release();
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, SemaphoreSlim> DirectOpenLocks = new();

    /// <summary>
    /// Id estável da conversa direta de um par no território (a ordem das pessoas não importa).
    /// </summary>
    public static Guid DirectConversationId(Guid territoryId, Guid userA, Guid userB)
    {
        var (low, high) = userA.CompareTo(userB) <= 0 ? (userA, userB) : (userB, userA);
        var input = new byte[48];
        territoryId.ToByteArray().CopyTo(input, 0);
        low.ToByteArray().CopyTo(input, 16);
        high.ToByteArray().CopyTo(input, 32);
        var hash = System.Security.Cryptography.SHA256.HashData(input);
        var bytes = hash[..16];
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x50); // versão 5 (nome derivado)
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // variante RFC 4122
        return new Guid(bytes);
    }

    private async Task<OperationResult<ChatConversation>> OpenDirectLockedAsync(
        Guid directId,
        Guid territoryId,
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken)
    {
        var existing = await _conversationRepository.GetByIdAsync(directId, cancellationToken)
                       ?? await FindDirectAsync(territoryId, userId, otherUserId, cancellationToken);
        if (existing is not null)
        {
            return OperationResult<ChatConversation>.Success(existing);
        }

        // Começar uma conversa respeita quem o destinatário aceita (contactVisibility):
        // Private não recebe DM nova; ResidentsOnly (padrão) só de morador validado; Public de qualquer membro.
        if (_userPreferencesRepository is not null)
        {
            var preferences = await _userPreferencesRepository.GetByUserIdAsync(otherUserId, cancellationToken);
            var visibility = preferences?.ContactVisibility ?? ContactVisibility.ResidentsOnly;
            if (visibility == ContactVisibility.Private)
            {
                return OperationResult<ChatConversation>.Failure("Recipient does not accept direct messages.");
            }

            if (visibility == ContactVisibility.ResidentsOnly &&
                !await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken))
            {
                return OperationResult<ChatConversation>.Failure("Recipient only accepts direct messages from residents.");
            }
        }

        var now = DateTime.UtcNow;
        var conversation = new ChatConversation(
            directId,
            ConversationKind.Direct,
            ConversationStatus.Active,
            territoryId,
            name: null,
            userId,
            now,
            approvedByUserId: userId,
            approvedAtUtc: now,
            lockedAtUtc: null,
            lockedByUserId: null,
            disabledAtUtc: null,
            disabledByUserId: null);

        await _conversationRepository.AddAsync(conversation, cancellationToken);
        foreach (var participantId in new[] { userId, otherUserId })
        {
            await _participantRepository.AddAsync(
                new ConversationParticipant(
                    conversation.Id,
                    participantId,
                    ConversationParticipantRole.Member,
                    now,
                    leftAtUtc: null,
                    mutedUntilUtc: null,
                    lastReadMessageId: null,
                    lastReadAtUtc: null),
                cancellationToken);
        }

        await _statsRepository.UpsertAsync(
            new ChatConversationStats(conversation.Id, null, null, null, null, 0),
            cancellationToken);
        try
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Outra instância criou a mesma conversa (mesmo Id) entre a busca e o insert.
            var winner = await _conversationRepository.GetByIdAsync(directId, cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return OperationResult<ChatConversation>.Success(winner);
        }

        return OperationResult<ChatConversation>.Success(conversation);
    }

    /// <summary>
    /// Caixa de entrada de DMs do usuário no território, da conversa mais recente para a mais antiga.
    /// Com DM desligada no território, devolve lista vazia.
    /// </summary>
    public async Task<IReadOnlyList<DirectConversationSummary>> ListDirectAsync(
        Guid territoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var page = await ListDirectPageAsync(territoryId, userId, 1, int.MaxValue, cancellationToken);
        return page.Items;
    }

    /// <summary>
    /// Uma página da caixa de entrada de DMs, da conversa mais recente para a mais antiga.
    /// Conversas com quem a pessoa bloqueou não aparecem (nem contam como não lidas).
    /// <see cref="DirectInboxPage.HasUnreadLater"/> diz se há não lida nas páginas seguintes,
    /// para o ponto da barra de cima não depender de carregar tudo.
    /// </summary>
    public async Task<DirectInboxPage> ListDirectPageAsync(
        Guid territoryId,
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled) ||
            !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatDmEnabled))
        {
            return new DirectInboxPage(Array.Empty<DirectConversationSummary>(), false, false);
        }

        var blocked = _userBlockRepository is null
            ? (IReadOnlyCollection<Guid>)Array.Empty<Guid>()
            : await _userBlockRepository.GetBlockedUserIdsAsync(userId, cancellationToken);

        // 1ª passada: só o necessário para ordenar (conversa, participantes e estatísticas).
        var candidates = new List<(ChatConversation Conversation, ConversationParticipant Me, ConversationParticipant Other, ChatConversationStats? Stats)>();
        var conversationIds = await _participantRepository.ListConversationIdsByUserAsync(userId, cancellationToken);
        foreach (var conversationId in conversationIds)
        {
            var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
            if (conversation is null ||
                conversation.Kind != ConversationKind.Direct ||
                conversation.TerritoryId != territoryId)
            {
                continue;
            }

            var participants = await _participantRepository.ListByConversationAsync(conversationId, cancellationToken);
            var me = participants.FirstOrDefault(p => p.UserId == userId);
            var otherParticipant = participants.FirstOrDefault(p => p.UserId != userId);
            if (me is null || otherParticipant is null || blocked.Contains(otherParticipant.UserId))
            {
                continue;
            }

            var stats = await _statsRepository.GetAsync(conversationId, cancellationToken);
            candidates.Add((conversation, me, otherParticipant, stats));
        }

        var ordered = candidates
            .OrderByDescending(c => c.Stats?.LastMessageAtUtc ?? c.Conversation.CreatedAtUtc)
            .ThenBy(c => c.Conversation.Id)
            .ToList();

        var size = Math.Max(pageSize, 1);
        var skip = (long)(Math.Max(pageNumber, 1) - 1) * size;
        var pageEntries = skip >= ordered.Count
            ? new List<(ChatConversation Conversation, ConversationParticipant Me, ConversationParticipant Other, ChatConversationStats? Stats)>()
            : ordered.Skip((int)skip).Take(size).ToList();

        // 2ª passada: nome e não lida só de quem entra na página.
        var items = new List<DirectConversationSummary>(pageEntries.Count);
        foreach (var entry in pageEntries)
        {
            var otherUser = await _userRepository.GetByIdAsync(entry.Other.UserId, cancellationToken);
            var hasUnread = await HasUnreadIncomingAsync(entry.Conversation.Id, userId, entry.Me.LastReadAtUtc, entry.Stats, cancellationToken);
            items.Add(new DirectConversationSummary(
                entry.Conversation.Id,
                entry.Other.UserId,
                otherUser?.DisplayName ?? string.Empty,
                entry.Stats?.LastPreview,
                entry.Stats?.LastMessageAtUtc,
                entry.Stats?.LastSenderUserId,
                hasUnread,
                entry.Conversation.CreatedAtUtc));
        }

        // Só as páginas seguintes: as anteriores o app já tem (e sabe quais bloqueou).
        var hasUnreadLater = false;
        foreach (var entry in ordered.Skip((int)Math.Min(skip + pageEntries.Count, ordered.Count)))
        {
            if (await HasUnreadIncomingAsync(entry.Conversation.Id, userId, entry.Me.LastReadAtUtc, entry.Stats, cancellationToken))
            {
                hasUnreadLater = true;
                break;
            }
        }

        return new DirectInboxPage(items, skip + pageEntries.Count < ordered.Count, hasUnreadLater);
    }

    /// <summary>
    /// Há mensagem de outra pessoa depois do que o usuário marcou como lido? Responder sem ter
    /// buscado a mensagem nova não a marca como lida (o remetente da última não decide isso).
    /// </summary>
    private async Task<bool> HasUnreadIncomingAsync(
        Guid conversationId,
        Guid userId,
        DateTime? lastReadAtUtc,
        ChatConversationStats? stats,
        CancellationToken cancellationToken)
    {
        if (stats?.LastMessageAtUtc is null ||
            (lastReadAtUtc is not null && stats.LastMessageAtUtc <= lastReadAtUtc))
        {
            return false;
        }

        if (stats.LastSenderUserId is not null && stats.LastSenderUserId != userId)
        {
            return true;
        }

        // A última é minha: olhar as recentes, que vêm da mais nova para a mais antiga.
        var recent = await _messageRepository.ListByConversationAsync(conversationId, null, null, 50, cancellationToken);
        foreach (var message in recent)
        {
            if (lastReadAtUtc is not null && message.CreatedAtUtc <= lastReadAtUtc)
            {
                break;
            }

            if (message.SenderUserId != userId)
            {
                return true;
            }
        }

        return false;
    }

    private async Task<ChatConversation?> FindDirectAsync(
        Guid territoryId,
        Guid userId,
        Guid otherUserId,
        CancellationToken cancellationToken)
    {
        var conversationIds = await _participantRepository.ListConversationIdsByUserAsync(userId, cancellationToken);
        foreach (var conversationId in conversationIds)
        {
            var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
            if (conversation is null ||
                conversation.Kind != ConversationKind.Direct ||
                conversation.TerritoryId != territoryId)
            {
                continue;
            }

            if (await _participantRepository.GetAsync(conversationId, otherUserId, cancellationToken) is not null)
            {
                return conversation;
            }
        }

        return null;
    }

    private async Task<bool> IsBlockedEitherWayAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken)
    {
        if (_userBlockRepository is null)
        {
            return false;
        }

        return await _userBlockRepository.ExistsAsync(userId, otherUserId, cancellationToken) ||
               await _userBlockRepository.ExistsAsync(otherUserId, userId, cancellationToken);
    }

    public async Task<OperationResult<IReadOnlyList<ChatConversation>>> ListOrCreateTerritoryChannelsAsync(
        Guid territoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled))
        {
            return OperationResult<IReadOnlyList<ChatConversation>>.Failure("Chat is disabled for this territory.");
        }

        // Leitura de canais exige membership (visitor ou resident)
        var role = await _accessEvaluator.GetRoleAsync(userId, territoryId, cancellationToken);
        if (role is null)
        {
            return OperationResult<IReadOnlyList<ChatConversation>>.Failure("User has no membership in territory.");
        }

        var channels = new List<ChatConversation>();

        if (_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatTerritoryPublicChannel))
        {
            var publicChannel = await EnsureChannelAsync(
                territoryId,
                userId,
                ConversationKind.TerritoryPublic,
                name: "Canal público",
                cancellationToken);
            channels.Add(publicChannel);
        }

        if (_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatTerritoryResidentsChannel))
        {
            var residentsChannel = await EnsureChannelAsync(
                territoryId,
                userId,
                ConversationKind.TerritoryResidents,
                name: "Canal de moradores",
                cancellationToken);
            channels.Add(residentsChannel);
        }

        return OperationResult<IReadOnlyList<ChatConversation>>.Success(channels);
    }

    public async Task<OperationResult<IReadOnlyList<ChatConversation>>> ListActiveGroupsAsync(
        Guid territoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled) ||
            !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatGroups))
        {
            return OperationResult<IReadOnlyList<ChatConversation>>.Failure("Groups are disabled for this territory.");
        }

        // Listagem exige membership no território (não revela grupos para fora)
        var role = await _accessEvaluator.GetRoleAsync(userId, territoryId, cancellationToken);
        if (role is null)
        {
            return OperationResult<IReadOnlyList<ChatConversation>>.Failure("User has no membership in territory.");
        }

        var groups = await _conversationRepository.ListGroupsAsync(
            territoryId,
            ConversationStatus.Active,
            cancellationToken);

        return OperationResult<IReadOnlyList<ChatConversation>>.Success(groups);
    }

    public async Task<OperationResult<ChatConversation>> CreateGroupAsync(
        Guid territoryId,
        Guid userId,
        string name,
        CancellationToken cancellationToken)
    {
        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled) ||
            !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatGroups))
        {
            return OperationResult<ChatConversation>.Failure("Groups are disabled for this territory.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<ChatConversation>.Failure("Group name is required.");
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return OperationResult<ChatConversation>.Failure("User not found.");
        }

        if (user.IdentityVerificationStatus != UserIdentityVerificationStatus.Verified)
        {
            return OperationResult<ChatConversation>.Failure("User must be verified to create groups.");
        }

        var isResidentValidated = await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        if (!isResidentValidated)
        {
            return OperationResult<ChatConversation>.Failure("Only validated residents can create groups.");
        }

        var conversation = new ChatConversation(
            Guid.NewGuid(),
            ConversationKind.Group,
            ConversationStatus.PendingApproval,
            territoryId,
            name,
            userId,
            DateTime.UtcNow,
            approvedByUserId: null,
            approvedAtUtc: null,
            lockedAtUtc: null,
            lockedByUserId: null,
            disabledAtUtc: null,
            disabledByUserId: null);

        await _conversationRepository.AddAsync(conversation, cancellationToken);

        var owner = new ConversationParticipant(
            conversation.Id,
            userId,
            ConversationParticipantRole.Owner,
            DateTime.UtcNow,
            leftAtUtc: null,
            mutedUntilUtc: null,
            lastReadMessageId: null,
            lastReadAtUtc: null);

        await _participantRepository.AddAsync(owner, cancellationToken);

        await _statsRepository.UpsertAsync(
            new ChatConversationStats(conversation.Id, null, null, null, null, 0),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);
        return OperationResult<ChatConversation>.Success(conversation);
    }

    public async Task<OperationResult<ChatConversation>> ApproveGroupAsync(
        Guid territoryId,
        Guid groupId,
        Guid approverUserId,
        CancellationToken cancellationToken)
    {
        var isCurator = await _accessEvaluator.HasCapabilityAsync(
            approverUserId,
            territoryId,
            MembershipCapabilityType.Curator,
            cancellationToken);
        if (!isCurator)
        {
            return OperationResult<ChatConversation>.Failure("User is not a curator for territory.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(groupId, cancellationToken);
        if (conversation is null || conversation.TerritoryId != territoryId || conversation.Kind != ConversationKind.Group)
        {
            return OperationResult<ChatConversation>.Failure("Group not found.");
        }

        conversation.Approve(approverUserId, DateTime.UtcNow);
        await _conversationRepository.UpdateAsync(conversation, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult<ChatConversation>.Success(conversation);
    }

    public async Task<OperationResult<ChatConversation>> DisableGroupAsync(
        Guid territoryId,
        Guid groupId,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var isModerator = await _accessEvaluator.HasCapabilityAsync(
            actorUserId,
            territoryId,
            MembershipCapabilityType.Moderator,
            cancellationToken);
        if (!isModerator)
        {
            return OperationResult<ChatConversation>.Failure("User is not a moderator for territory.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(groupId, cancellationToken);
        if (conversation is null || conversation.TerritoryId != territoryId || conversation.Kind != ConversationKind.Group)
        {
            return OperationResult<ChatConversation>.Failure("Group not found.");
        }

        conversation.Disable(actorUserId, DateTime.UtcNow);
        await _conversationRepository.UpdateAsync(conversation, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult<ChatConversation>.Success(conversation);
    }

    public async Task<OperationResult<ChatConversation>> LockGroupAsync(
        Guid territoryId,
        Guid groupId,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var isModerator = await _accessEvaluator.HasCapabilityAsync(
            actorUserId,
            territoryId,
            MembershipCapabilityType.Moderator,
            cancellationToken);
        if (!isModerator)
        {
            return OperationResult<ChatConversation>.Failure("User is not a moderator for territory.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(groupId, cancellationToken);
        if (conversation is null || conversation.TerritoryId != territoryId || conversation.Kind != ConversationKind.Group)
        {
            return OperationResult<ChatConversation>.Failure("Group not found.");
        }

        conversation.Lock(actorUserId, DateTime.UtcNow);
        await _conversationRepository.UpdateAsync(conversation, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult<ChatConversation>.Success(conversation);
    }

    public async Task<OperationResult<ChatConversation>> GetConversationAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult<ChatConversation>.Failure("Conversation not found.");
        }

        var access = await CanAccessConversationAsync(conversation, userId, cancellationToken);
        if (!access)
        {
            return OperationResult<ChatConversation>.Failure("Forbidden.");
        }

        return OperationResult<ChatConversation>.Success(conversation);
    }

    public async Task<OperationResult<IReadOnlyList<ChatMessage>>> ListMessagesAsync(
        Guid conversationId,
        Guid userId,
        DateTime? beforeCreatedAtUtc,
        Guid? beforeMessageId,
        int limit,
        CancellationToken cancellationToken)
    {
        if (limit <= 0 || limit > 100)
        {
            limit = 50;
        }

        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult<IReadOnlyList<ChatMessage>>.Failure("Conversation not found.");
        }

        var access = await CanAccessConversationAsync(conversation, userId, cancellationToken);
        if (!access)
        {
            return OperationResult<IReadOnlyList<ChatMessage>>.Failure("Forbidden.");
        }

        // Para canais, criar estado de participante sob demanda (para read receipts / mute etc.)
        await EnsureParticipantForImplicitConversationsAsync(conversation, userId, cancellationToken);

        var messages = await _messageRepository.ListByConversationAsync(
            conversationId,
            beforeCreatedAtUtc,
            beforeMessageId,
            limit,
            cancellationToken);

        return OperationResult<IReadOnlyList<ChatMessage>>.Success(messages);
    }

    public async Task<OperationResult<ChatMessage>> SendTextMessageAsync(
        Guid conversationId,
        Guid userId,
        string text,
        Guid? mediaId,
        CancellationToken cancellationToken)
    {
        // Foto sozinha também é mensagem (vira do tipo Media); sem foto, o texto é obrigatório.
        var hasMedia = mediaId.HasValue && mediaId.Value != Guid.Empty;
        if (string.IsNullOrWhiteSpace(text) && !hasMedia)
        {
            return OperationResult<ChatMessage>.Failure("Message text is required.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult<ChatMessage>.Failure("Conversation not found.");
        }

        var canSend = await CanSendMessageAsync(conversation, userId, cancellationToken);
        if (!canSend)
        {
            return OperationResult<ChatMessage>.Failure("Forbidden.");
        }

        await EnsureParticipantForImplicitConversationsAsync(conversation, userId, cancellationToken);

        var stateError = ValidateConversationState(conversation);
        if (stateError is not null)
        {
            return OperationResult<ChatMessage>.Failure(stateError);
        }

        // Validar mídia se fornecida
        MediaType? mediaType = null;
        if (mediaId.HasValue && mediaId.Value != Guid.Empty)
        {
            var mediaError = await ValidateChatMediaAsync(mediaId.Value, userId, conversation, cancellationToken);
            if (mediaError is not null)
            {
                return OperationResult<ChatMessage>.Failure(mediaError);
            }

            mediaType = (await _mediaAssetRepository.GetByIdAsync(mediaId.Value, cancellationToken))?.MediaType;
        }

        var message = string.IsNullOrWhiteSpace(text)
            ? BuildMediaMessage(conversationId, userId)
            : BuildTextMessage(conversationId, userId, text);
        await _messageRepository.AddAsync(message, cancellationToken);

        // Criar MediaAttachment se mídia foi fornecida
        await PersistMessageMediaAttachmentAsync(mediaId, message.Id, cancellationToken);

        await UpdateConversationStatsAsync(conversationId, message, userId, cancellationToken, MediaPreviewFor(mediaType));

        await _unitOfWork.CommitAsync(cancellationToken);
        return OperationResult<ChatMessage>.Success(message);
    }

    private static string? ValidateConversationState(ChatConversation conversation)
    {
        if (conversation.Status == ConversationStatus.Locked)
        {
            return "Conversation is locked.";
        }

        if (conversation.Status == ConversationStatus.Disabled)
        {
            return "Conversation is disabled.";
        }

        return null;
    }

    private async Task<string?> ValidateChatMediaAsync(
        Guid mediaId,
        Guid userId,
        ChatConversation conversation,
        CancellationToken cancellationToken)
    {
        var mediaAsset = await _mediaAssetRepository.GetByIdAsync(mediaId, cancellationToken);
        if (mediaAsset is null)
        {
            return "Media asset not found.";
        }

        if (mediaAsset.UploadedByUserId != userId || mediaAsset.IsDeleted)
        {
            return "Media asset is invalid or does not belong to the user.";
        }

        // Validar tipo: apenas imagens e áudios em chat (vídeos não permitidos)
        if (mediaAsset.MediaType == MediaType.Video)
        {
            return "Videos are not allowed in chat messages.";
        }
        if (mediaAsset.MediaType != MediaType.Image && mediaAsset.MediaType != MediaType.Audio)
        {
            return "Only images and audio are allowed in chat messages.";
        }

        // Obter limites efetivos da configuração territorial (com fallback para global)
        // Nota: DMs não têm TerritoryId, então usar limites globais padrão
        if (conversation.TerritoryId.HasValue)
        {
            var chatLimits = await _mediaConfigService.GetEffectiveChatLimitsAsync(
                conversation.TerritoryId.Value,
                cancellationToken);

            return ValidateChatMediaAgainstLimits(mediaAsset, chatLimits);
        }

        return ValidateChatMediaDefaultLimits(mediaAsset);
    }

    private static string? ValidateChatMediaAgainstLimits(MediaAsset mediaAsset, MediaChatConfig chatLimits)
    {
        // Validar imagens
        if (mediaAsset.MediaType == MediaType.Image)
        {
            if (!chatLimits.ImagesEnabled)
            {
                return "Images are not enabled for chat in this territory.";
            }
            if (mediaAsset.SizeBytes > chatLimits.MaxImageSizeBytes)
            {
                var maxSizeMB = chatLimits.MaxImageSizeBytes / (1024.0 * 1024.0);
                return $"Image size exceeds {maxSizeMB:F1}MB limit for chat.";
            }
            // Validar tipo MIME se configurado
            if (chatLimits.AllowedImageMimeTypes != null && chatLimits.AllowedImageMimeTypes.Count > 0)
            {
                if (!chatLimits.AllowedImageMimeTypes.Contains(mediaAsset.MimeType, StringComparer.OrdinalIgnoreCase))
                {
                    return $"Image MIME type '{mediaAsset.MimeType}' is not allowed for chat.";
                }
            }
        }
        // Validar áudios
        else if (mediaAsset.MediaType == MediaType.Audio)
        {
            if (!chatLimits.AudioEnabled)
            {
                return "Audio is not enabled for chat in this territory.";
            }
            if (mediaAsset.SizeBytes > chatLimits.MaxAudioSizeBytes)
            {
                var maxSizeMB = chatLimits.MaxAudioSizeBytes / (1024.0 * 1024.0);
                return $"Audio size exceeds {maxSizeMB:F1}MB limit for chat.";
            }
            // Validar tipo MIME se configurado
            if (chatLimits.AllowedAudioMimeTypes != null && chatLimits.AllowedAudioMimeTypes.Count > 0)
            {
                if (!chatLimits.AllowedAudioMimeTypes.Contains(mediaAsset.MimeType, StringComparer.OrdinalIgnoreCase))
                {
                    return $"Audio MIME type '{mediaAsset.MimeType}' is not allowed for chat.";
                }
            }
        }

        return null;
    }

    private static string? ValidateChatMediaDefaultLimits(MediaAsset mediaAsset)
    {
        // Para DMs (sem TerritoryId), usar limites padrão fixos como fallback
        if (mediaAsset.MediaType == MediaType.Image && mediaAsset.SizeBytes > 5 * 1024 * 1024) // 5MB
        {
            return "Image size exceeds 5MB limit for chat.";
        }
        if (mediaAsset.MediaType == MediaType.Audio && mediaAsset.SizeBytes > 2 * 1024 * 1024) // 2MB
        {
            return "Audio size exceeds 2MB limit for chat.";
        }

        return null;
    }

    /// <summary>Prévia de mensagem só com foto na caixa de entrada.</summary>
    public const string MediaPreview = "📷";

    /// <summary>Prévia de mensagem só com áudio na caixa de entrada.</summary>
    public const string AudioPreview = "🎤";

    private static string? MediaPreviewFor(MediaType? type) => type switch
    {
        MediaType.Image => MediaPreview,
        MediaType.Audio => AudioPreview,
        _ => null,
    };

    private static ChatMessage BuildMediaMessage(Guid conversationId, Guid userId) =>
        new(
            Guid.NewGuid(),
            conversationId,
            userId,
            MessageContentType.Media,
            text: null,
            payloadJson: null,
            DateTime.UtcNow,
            editedAtUtc: null,
            deletedAtUtc: null,
            deletedByUserId: null);

    private static ChatMessage BuildTextMessage(Guid conversationId, Guid userId, string text)
    {
        return new ChatMessage(
            Guid.NewGuid(),
            conversationId,
            userId,
            MessageContentType.Text,
            text,
            payloadJson: null,
            DateTime.UtcNow,
            editedAtUtc: null,
            deletedAtUtc: null,
            deletedByUserId: null);
    }

    private async Task PersistMessageMediaAttachmentAsync(
        Guid? mediaId,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        if (!mediaId.HasValue || mediaId.Value == Guid.Empty)
        {
            return;
        }

        var attachment = new MediaAttachment(
            Guid.NewGuid(),
            mediaId.Value,
            MediaOwnerType.ChatMessage,
            messageId,
            0,
            DateTime.UtcNow);

        await _mediaAttachmentRepository.AddAsync(attachment, cancellationToken);
    }

    private async Task UpdateConversationStatsAsync(
        Guid conversationId,
        ChatMessage message,
        Guid userId,
        CancellationToken cancellationToken,
        string? mediaPreview = null)
    {
        // Atualizar stats (upsert)
        var existingStats = await _statsRepository.GetAsync(conversationId, cancellationToken);
        var newCount = (existingStats?.MessageCount ?? 0) + 1;
        // Só foto ou só áudio: a prévia da caixa de entrada mostra o ícone (independe do idioma).
        var preview = message.Text is null
            ? (message.ContentType == MessageContentType.Media ? mediaPreview : null)
            : (message.Text.Length <= 200 ? message.Text : message.Text[..200]);

        await _statsRepository.UpsertAsync(
            new ChatConversationStats(
                conversationId,
                message.Id,
                message.CreatedAtUtc,
                userId,
                preview,
                newCount),
            cancellationToken);
    }

    public async Task<OperationResult<IReadOnlyList<ConversationParticipant>>> ListParticipantsAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult<IReadOnlyList<ConversationParticipant>>.Failure("Conversation not found.");
        }

        var access = await CanAccessConversationAsync(conversation, userId, cancellationToken);
        if (!access)
        {
            return OperationResult<IReadOnlyList<ConversationParticipant>>.Failure("Forbidden.");
        }

        // Para canais, não listamos "participantes implícitos" (território inteiro).
        if (conversation.Kind is ConversationKind.TerritoryPublic or ConversationKind.TerritoryResidents)
        {
            return OperationResult<IReadOnlyList<ConversationParticipant>>.Success(Array.Empty<ConversationParticipant>());
        }

        var participants = await _participantRepository.ListByConversationAsync(conversationId, cancellationToken);
        return OperationResult<IReadOnlyList<ConversationParticipant>>.Success(participants);
    }

    public async Task<OperationResult> AddParticipantAsync(
        Guid conversationId,
        Guid actorUserId,
        Guid newUserId,
        CancellationToken cancellationToken)
    {
        if (newUserId == Guid.Empty)
        {
            return OperationResult.Failure("UserId is required.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult.Failure("Conversation not found.");
        }

        if (conversation.Kind != ConversationKind.Group)
        {
            return OperationResult.Failure("Participants can only be managed for groups.");
        }

        var actor = await _participantRepository.GetAsync(conversationId, actorUserId, cancellationToken);
        if (actor is null || actor.Role != ConversationParticipantRole.Owner)
        {
            return OperationResult.Failure("Only group owners can add participants.");
        }

        // Ninguém entra num grupo de quem bloqueou (ou foi bloqueado por) quem adiciona.
        if (await IsBlockedEitherWayAsync(actorUserId, newUserId, cancellationToken))
        {
            return OperationResult.Failure("This person cannot be added.");
        }

        // Grupo de território: só quem tem vínculo com o território entra.
        if (conversation.TerritoryId is { } groupTerritory &&
            await _accessEvaluator.GetRoleAsync(newUserId, groupTerritory, cancellationToken) is null)
        {
            return OperationResult.Failure("This person is not part of the group's territory.");
        }

        var exists = await _participantRepository.GetAsync(conversationId, newUserId, cancellationToken);
        if (exists is not null)
        {
            return OperationResult.Success();
        }

        var participant = new ConversationParticipant(
            conversationId,
            newUserId,
            ConversationParticipantRole.Member,
            DateTime.UtcNow,
            leftAtUtc: null,
            mutedUntilUtc: null,
            lastReadMessageId: null,
            lastReadAtUtc: null);

        await _participantRepository.AddAsync(participant, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> RemoveParticipantAsync(
        Guid conversationId,
        Guid actorUserId,
        Guid targetUserId,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult.Failure("Conversation not found.");
        }

        if (conversation.Kind != ConversationKind.Group)
        {
            return OperationResult.Failure("Participants can only be managed for groups.");
        }

        var actor = await _participantRepository.GetAsync(conversationId, actorUserId, cancellationToken);
        if (actor is null || actor.Role != ConversationParticipantRole.Owner)
        {
            return OperationResult.Failure("Only group owners can remove participants.");
        }

        if (targetUserId == actorUserId)
        {
            return OperationResult.Failure("Owner cannot remove themselves.");
        }

        await _participantRepository.RemoveAsync(conversationId, targetUserId, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> MarkReadAsync(
        Guid conversationId,
        Guid userId,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return OperationResult.Failure("Conversation not found.");
        }

        var access = await CanAccessConversationAsync(conversation, userId, cancellationToken);
        if (!access)
        {
            return OperationResult.Failure("Forbidden.");
        }

        await EnsureParticipantForImplicitConversationsAsync(conversation, userId, cancellationToken);

        var participant = await _participantRepository.GetAsync(conversationId, userId, cancellationToken);
        if (participant is null)
        {
            return OperationResult.Failure("Participant not found.");
        }

        // O limite do lido é a mensagem confirmada, não a hora do pedido: marcar M1 deixa M2
        // (que chegou depois) como não lida. Nunca anda para trás.
        var message = await _messageRepository.GetByIdAsync(messageId, cancellationToken);
        if (message is null || message.ConversationId != conversationId)
        {
            return OperationResult.Failure("Message not found.");
        }

        if (participant.LastReadAtUtc is not null && participant.LastReadAtUtc >= message.CreatedAtUtc)
        {
            return OperationResult.Success();
        }

        participant.MarkRead(messageId, message.CreatedAtUtc);
        await _participantRepository.UpdateAsync(participant, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return OperationResult.Success();
    }

    private async Task<ChatConversation> EnsureChannelAsync(
        Guid territoryId,
        Guid userId,
        ConversationKind kind,
        string name,
        CancellationToken cancellationToken)
    {
        var existing = await _conversationRepository.GetTerritoryChannelAsync(territoryId, kind, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var channel = new ChatConversation(
            Guid.NewGuid(),
            kind,
            ConversationStatus.Active,
            territoryId,
            name,
            userId,
            DateTime.UtcNow,
            approvedByUserId: userId,
            approvedAtUtc: DateTime.UtcNow,
            lockedAtUtc: null,
            lockedByUserId: null,
            disabledAtUtc: null,
            disabledByUserId: null);

        await _conversationRepository.AddAsync(channel, cancellationToken);
        await _statsRepository.UpsertAsync(new ChatConversationStats(channel.Id, null, null, null, null, 0), cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return channel;
    }

    private async Task EnsureParticipantForImplicitConversationsAsync(
        ChatConversation conversation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (conversation.Kind is not (ConversationKind.TerritoryPublic or ConversationKind.TerritoryResidents))
        {
            return;
        }

        var existing = await _participantRepository.GetAsync(conversation.Id, userId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        var participant = new ConversationParticipant(
            conversation.Id,
            userId,
            ConversationParticipantRole.Member,
            DateTime.UtcNow,
            leftAtUtc: null,
            mutedUntilUtc: null,
            lastReadMessageId: null,
            lastReadAtUtc: null);

        await _participantRepository.AddAsync(participant, cancellationToken);
    }

    private async Task<bool> CanAccessConversationAsync(
        ChatConversation conversation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (conversation.Kind == ConversationKind.Direct)
        {
            // DM é território-escopado (feature flags por território).
            // Falha segura: sem TerritoryId não há como validar flag => negar acesso.
            if (conversation.TerritoryId is null)
            {
                return false;
            }

            var directTerritoryId = conversation.TerritoryId.Value;
            if (!_featureFlags.IsEnabled(directTerritoryId, FeatureFlag.ChatEnabled) ||
                !_featureFlags.IsEnabled(directTerritoryId, FeatureFlag.ChatDmEnabled))
            {
                return false;
            }

            var participant = await _participantRepository.GetAsync(conversation.Id, userId, cancellationToken);
            return participant is not null;
        }

        if (conversation.TerritoryId is null)
        {
            return false;
        }

        var territoryId = conversation.TerritoryId.Value;

        if (!_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatEnabled))
        {
            return false;
        }

        if (conversation.Kind == ConversationKind.Group && !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatGroups))
        {
            return false;
        }

        if (conversation.Kind == ConversationKind.TerritoryPublic && !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatTerritoryPublicChannel))
        {
            return false;
        }

        if (conversation.Kind == ConversationKind.TerritoryResidents && !_featureFlags.IsEnabled(territoryId, FeatureFlag.ChatTerritoryResidentsChannel))
        {
            return false;
        }

        // Group: só membros
        if (conversation.Kind == ConversationKind.Group)
        {
            var participant = await _participantRepository.GetAsync(conversation.Id, userId, cancellationToken);
            return participant is not null;
        }

        // Canais: membership no território
        var role = await _accessEvaluator.GetRoleAsync(userId, territoryId, cancellationToken);
        if (role is null)
        {
            return false;
        }

        if (conversation.Kind == ConversationKind.TerritoryResidents)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user is null || user.IdentityVerificationStatus != UserIdentityVerificationStatus.Verified)
            {
                return false;
            }

            return await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
        }

        return true;
    }

    private async Task<bool> CanSendMessageAsync(
        ChatConversation conversation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!await CanAccessConversationAsync(conversation, userId, cancellationToken))
        {
            return false;
        }

        if (conversation.Kind == ConversationKind.TerritoryPublic)
        {
            if (conversation.TerritoryId is null)
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user is null || user.IdentityVerificationStatus != UserIdentityVerificationStatus.Verified)
            {
                return false;
            }

            return await _accessEvaluator.IsResidentAsync(userId, conversation.TerritoryId.Value, cancellationToken);
        }

        if (conversation.Kind == ConversationKind.TerritoryResidents)
        {
            // já validado em CanAccessConversationAsync
            return true;
        }

        if (conversation.Kind == ConversationKind.Group)
        {
            // Para grupos, exigir que o grupo esteja ativo (aprovado) e que o user esteja verificado
            if (conversation.Status != ConversationStatus.Active)
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user is null || user.IdentityVerificationStatus != UserIdentityVerificationStatus.Verified)
            {
                return false;
            }

            return true;
        }

        // DM: flag e participação já validadas em CanAccessConversationAsync; aqui, o bloqueio.
        if (conversation.Kind == ConversationKind.Direct)
        {
            var participants = await _participantRepository.ListByConversationAsync(conversation.Id, cancellationToken);
            foreach (var other in participants.Where(p => p.UserId != userId))
            {
                if (await IsBlockedEitherWayAsync(userId, other.UserId, cancellationToken))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

