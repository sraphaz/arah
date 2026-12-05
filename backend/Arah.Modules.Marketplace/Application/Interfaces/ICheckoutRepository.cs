using Arah.Modules.Marketplace.Domain;

namespace Arah.Modules.Marketplace.Application.Interfaces;

public interface ICheckoutRepository
{
    Task<Checkout?> GetByIdAsync(Guid checkoutId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Checkout>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Checkout>> ListAllAsync(CancellationToken cancellationToken);
    Task AddAsync(Checkout checkout, CancellationToken cancellationToken);
    Task UpdateAsync(Checkout checkout, CancellationToken cancellationToken);

    /// <summary>Pedidos feitos a uma loja (LGPD: encerrar e exportar as vendas de quem exclui a conta).</summary>
    Task<IReadOnlyList<Checkout>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken);
}
