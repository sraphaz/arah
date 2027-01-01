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

    /// <summary>Pedidos da loja feitos entre <paramref name="fromUtc"/> e <paramref name="toUtc"/> (sem ele) e que estão pagos.</summary>
    Task<IReadOnlyList<Checkout>> ListPaidByStoreAsync(Guid storeId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Muda o status só se o pedido ainda estiver num dos <paramref name="from"/> (grava na hora). Evita que
    /// confirmar o pagamento e cancelar o pedido, ao mesmo tempo, sobrescrevam um ao outro.
    /// </summary>
    Task<bool> TryTransitionAsync(Guid checkoutId, IReadOnlyCollection<CheckoutStatus> from, CheckoutStatus to, string? gatewayPaymentId,
        DateTime atUtc, CancellationToken cancellationToken);
}
