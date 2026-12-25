using Arah.Domain.Media;

namespace Arah.Application.Interfaces.Media;

/// <summary>
/// Uma mudança de mídia por vez em cada dono. No banco, o dono também não muda de estado enquanto isso: quem
/// escolhe a oferta ou fecha a compra espera a troca de fotos terminar, e a troca que chega depois vê o estado novo.
/// </summary>
public interface IMediaOwnerLock
{
    /// <summary>
    /// Espera a vez, roda <paramref name="change"/> com o dono travado e só então libera. O que ela gravar vale
    /// por inteiro ou não vale; numa falha passageira do banco, ela pode rodar de novo desde o começo.
    /// </summary>
    Task<T> WhileLockedAsync<T>(MediaOwnerType ownerType, Guid ownerId, Func<Task<T>> change, CancellationToken cancellationToken);
}
