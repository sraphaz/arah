using Arah.Application.Interfaces.Media;
using Arah.Domain.Media;
using Arah.Infrastructure.Locks;

namespace Arah.Infrastructure.InMemory;

/// <summary>
/// Uma mudança de mídia por vez em cada dono, dentro do processo (modo em memória e testes). Aqui o estado do
/// dono não fica parado: isso só o banco garante.
/// </summary>
public sealed class InMemoryMediaOwnerLock : IMediaOwnerLock
{
    private readonly InMemoryResourceLock _owners = new();

    public async Task<T> WhileLockedAsync<T>(
        MediaOwnerType ownerType,
        Guid ownerId,
        Func<Task<T>> change,
        CancellationToken cancellationToken)
    {
        await using var held = await _owners.AcquireAsync(new[] { $"{ownerType}:{ownerId}" }, cancellationToken);
        return await change();
    }
}
