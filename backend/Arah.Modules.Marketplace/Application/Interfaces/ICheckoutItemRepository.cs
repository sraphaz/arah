using Arah.Modules.Marketplace.Domain;

namespace Arah.Modules.Marketplace.Application.Interfaces;

public interface ICheckoutItemRepository
{
    Task AddRangeAsync(IReadOnlyList<CheckoutItem> items, CancellationToken cancellationToken);

    /// <summary>Itens de um pedido.</summary>
    Task<IReadOnlyList<CheckoutItem>> ListByCheckoutIdAsync(Guid checkoutId, CancellationToken cancellationToken);

    /// <summary>
    /// Unidades seguradas por pedidos ainda não pagos (criados ou esperando o pagamento) feitos a partir de
    /// <paramref name="sinceUtc"/>, por item. Os itens sem pedido não aparecem.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> HeldQuantitiesAsync(IReadOnlyCollection<Guid> itemIds, DateTime sinceUtc, CancellationToken cancellationToken);
}
