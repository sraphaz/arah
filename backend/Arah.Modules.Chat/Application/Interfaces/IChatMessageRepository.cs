using Arah.Domain.Chat;

namespace Arah.Application.Interfaces;

public interface IChatMessageRepository
{
    Task<ChatMessage?> GetByIdAsync(Guid messageId, CancellationToken cancellationToken);

    /// <summary>
    /// Lista mensagens da conversa antes de um cursor (createdAtUtc + id), ordenadas do mais recente para o mais antigo.
    /// Se beforeCreatedAtUtc/beforeMessageId forem nulos, retorna a página mais recente.
    /// </summary>
    Task<IReadOnlyList<ChatMessage>> ListByConversationAsync(
        Guid conversationId,
        DateTime? beforeCreatedAtUtc,
        Guid? beforeMessageId,
        int limit,
        CancellationToken cancellationToken);

    Task AddAsync(ChatMessage message, CancellationToken cancellationToken);

    /// <summary>Mensagens que a pessoa enviou, das mais antigas para as mais novas (exportação LGPD).</summary>
    Task<IReadOnlyList<ChatMessage>> ListBySenderAsync(Guid senderUserId, int skip, int take, CancellationToken cancellationToken);
}
