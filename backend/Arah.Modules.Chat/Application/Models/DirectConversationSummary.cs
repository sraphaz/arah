namespace Arah.Application.Models;

/// <summary>
/// Uma conversa direta (DM) na caixa de entrada: com quem, a última mensagem e se há não lidas.
/// </summary>
public sealed record DirectConversationSummary(
    Guid ConversationId,
    Guid OtherUserId,
    string OtherDisplayName,
    string? LastPreview,
    DateTime? LastMessageAtUtc,
    Guid? LastSenderUserId,
    bool HasUnread,
    DateTime CreatedAtUtc);

/// <summary>
/// Uma página da caixa de entrada de DMs. <see cref="HasMore"/>: há página seguinte;
/// <see cref="HasUnreadLater"/>: há conversa não lida nas páginas seguintes.
/// </summary>
public sealed record DirectInboxPage(
    IReadOnlyList<DirectConversationSummary> Items,
    bool HasMore,
    bool HasUnreadLater);
