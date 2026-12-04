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
