using Arah.Domain.Demands;

namespace Arah.Application.Interfaces;

/// <summary>Pedidos do território e as ofertas que eles recebem.</summary>
public interface IDemandRepository
{
    Task AddAsync(Demand demand, CancellationToken cancellationToken);
    Task UpdateAsync(Demand demand, CancellationToken cancellationToken);

    /// <summary>
    /// Marca o pedido como combinado com a oferta, só se ele ainda estiver aberto. A troca
    /// é atômica no banco: de dois pedidos de aceite ao mesmo tempo, só um ganha (true).
    /// </summary>
    Task<bool> TryAcceptAsync(Guid demandId, Guid offerId, DateTime nowUtc, CancellationToken cancellationToken);
    Task<Demand?> GetByIdAsync(Guid demandId, CancellationToken cancellationToken);

    /// <summary>Pedidos do território com os status pedidos, mais recentes primeiro.</summary>
    Task<IReadOnlyList<Demand>> ListByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<DemandStatus> statuses,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Pedidos feitos pela pessoa no território, mais recentes primeiro.</summary>
    Task<IReadOnlyList<Demand>> ListByCreatorAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken);

    Task AddOfferAsync(DemandOffer offer, CancellationToken cancellationToken);
    Task UpdateOfferAsync(DemandOffer offer, CancellationToken cancellationToken);
    Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken);

    /// <summary>Ofertas de um pedido, da mais antiga para a mais nova.</summary>
    Task<IReadOnlyList<DemandOffer>> ListOffersAsync(Guid demandId, CancellationToken cancellationToken);

    /// <summary>Quantas ofertas pendentes ou aceitas cada pedido tem.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountOpenOffersAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken);
}
