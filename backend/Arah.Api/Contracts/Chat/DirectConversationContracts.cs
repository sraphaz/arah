namespace Arah.Api.Contracts.Chat;

/// <summary>Abrir conversa direta com outra pessoa do território.</summary>
public sealed record OpenDirectConversationRequest(Guid TerritoryId, Guid UserId);

/// <summary>Uma conversa direta na caixa de entrada.</summary>
public sealed record DirectConversationResponse(
    Guid ConversationId,
    Guid OtherUserId,
    string OtherDisplayName,
    string? LastPreview,
    DateTime? LastMessageAtUtc,
    bool LastMessageIsMine,
    bool HasUnread);

/// <summary>
/// Uma página da caixa de entrada. <c>HasMore</c>: há página seguinte;
/// <c>HasUnreadElsewhere</c>: há conversa não lida fora desta página.
/// </summary>
public sealed record ListDirectConversationsResponse(
    IReadOnlyList<DirectConversationResponse> Items,
    bool HasMore,
    bool HasUnreadElsewhere);
