using Arah.Application.Models;
using Arah.Domain.Events;

namespace Arah.Application.Interfaces;

public interface IEventParticipationRepository
{
    Task<EventParticipation?> GetAsync(Guid eventId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava a participação. Com <paramref name="bringingChanged"/> false, o que a pessoa vai levar não é
    /// regravado: uma troca de status não desfaz um texto que outro pedido acabou de gravar.
    /// </summary>
    Task UpsertAsync(EventParticipation participation, CancellationToken cancellationToken, bool bringingChanged = true);

    /// <summary>Remove a participação (desistir do evento). Devolve false se não havia.</summary>
    Task<bool> DeleteAsync(Guid eventId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Apaga o que a pessoa disse que ia levar, em todos os eventos (exclusão de conta). A presença fica.</summary>
    Task ClearBringingByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventParticipationCounts>> GetCountsAsync(
        IReadOnlyCollection<Guid> eventIds,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<EventParticipation>> ListByEventIdAsync(
        Guid eventId,
        EventParticipationStatus? status,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lista todas as participações de um usuário.
    /// </summary>
    Task<IReadOnlyList<EventParticipation>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
