using Arah.Modules.Moderation.Domain.Moderation;

namespace Arah.Modules.Moderation.Application.Interfaces;

public interface IUserBlockRepository
{
    Task<bool> ExistsAsync(Guid blockerUserId, Guid blockedUserId, CancellationToken cancellationToken);
    Task AddAsync(UserBlock block, CancellationToken cancellationToken);
    Task RemoveAsync(Guid blockerUserId, Guid blockedUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Guid>> GetBlockedUserIdsAsync(Guid blockerUserId, CancellationToken cancellationToken);

    /// <summary>Quem bloqueou esta pessoa (para não sugerir nem mostrar na busca).</summary>
    Task<IReadOnlyCollection<Guid>> GetBlockerUserIdsAsync(Guid blockedUserId, CancellationToken cancellationToken);

    /// <summary>Bloqueios feitos por esta pessoa, mais recentes primeiro (para listar e desbloquear em qualquer aparelho).</summary>
    Task<IReadOnlyList<UserBlock>> ListByBlockerAsync(Guid blockerUserId, CancellationToken cancellationToken);
}
