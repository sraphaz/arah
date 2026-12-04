using Arah.Domain.Users;

namespace Arah.Application.Interfaces;

/// <summary>
/// Posts guardados por cada pessoa (Salvos).
/// </summary>
public interface ISavedPostRepository
{
    /// <summary>Guarda; se já estava guardado, não faz nada.</summary>
    Task AddAsync(SavedPost savedPost, CancellationToken cancellationToken);

    Task RemoveAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    /// <summary>Mais recentes primeiro.</summary>
    Task<IReadOnlyList<SavedPost>> ListByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);
}
