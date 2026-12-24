using Arah.Application.Models;
using Arah.Domain.Demands;

namespace Arah.Application.Interfaces;

/// <summary>
/// Pedidos do território e as ofertas que eles recebem. Toda mudança de estado é
/// condicional e atômica (só acontece se o estado ainda for o esperado), para que
/// duas ações ao mesmo tempo não deixem pedido e ofertas incoerentes.
/// </summary>
public interface IDemandRepository
{
    Task AddAsync(Demand demand, CancellationToken cancellationToken);
    Task<Demand?> GetByIdAsync(Guid demandId, CancellationToken cancellationToken);

    /// <summary>
    /// Pedidos do território com os status pedidos (tipo, direção e busca opcionais, filtrados no banco), mais recentes primeiro.
    /// Sem direção: pedidos e ofertas; trocas só com <c>direction = Trade</c> (têm tela própria).
    /// </summary>
    Task<IReadOnlyList<Demand>> ListByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<DemandStatus> statuses,
        int skip,
        int take,
        CancellationToken cancellationToken,
        DemandKind? kind = null,
        DemandDirection? direction = null,
        DemandSearch? search = null);

    /// <summary>Pedidos feitos pela pessoa no território (tipo, direção e busca opcionais; sem direção, sem trocas), mais recentes primeiro.</summary>
    Task<IReadOnlyList<Demand>> ListByCreatorAsync(
        Guid territoryId,
        Guid userId,
        DemandKind? kind,
        int skip,
        int take,
        CancellationToken cancellationToken,
        DemandDirection? direction = null,
        DemandSearch? search = null);

    /// <summary>
    /// Muda o status do pedido só se ele estiver num dos status de origem. Ao ir para
    /// <see cref="DemandStatus.Accepted"/>, grava a oferta escolhida. Devolve se mudou.
    /// </summary>
    Task<bool> TryChangeStatusAsync(
        Guid demandId,
        IReadOnlyCollection<DemandStatus> from,
        DemandStatus to,
        Guid? acceptedOfferId,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Grava a oferta se a pessoa não tiver outra em aberto (pendente ou escolhida) no
    /// mesmo pedido. No banco, um índice único parcial garante isso. Devolve se gravou.
    /// </summary>
    Task<bool> TryAddOfferAsync(DemandOffer offer, CancellationToken cancellationToken);

    /// <summary>Muda o status da oferta só se ela ainda estiver em <paramref name="from"/>. Devolve se mudou.</summary>
    Task<bool> TryChangeOfferStatusAsync(
        Guid offerId,
        DemandOfferStatus from,
        DemandOfferStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>Grava a contraproposta só se a oferta estiver em aberto e sem outra esperando resposta. Devolve se gravou.</summary>
    Task<bool> TryProposeCounterAsync(Guid offerId, DemandCounterProposal counter, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Fecha o pedido com a oferta, numa transação: ou o pedido aberto fica combinado e a oferta em aberto fica
    /// escolhida, ou nada muda. Com <paramref name="counterId"/>, só se essa for a contraproposta que espera
    /// resposta, e os termos dela passam para a oferta; sem ele, valem os termos da oferta. Devolve se fechou.
    /// </summary>
    Task<bool> TrySelectOfferAsync(Guid demandId, Guid offerId, Guid? counterId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Tira a contraproposta <paramref name="counterId"/>, se ainda for a que espera resposta; a oferta continua
    /// em aberto. Devolve se mudou.
    /// </summary>
    Task<bool> TryDeclineCounterAsync(Guid offerId, Guid counterId, DateTime nowUtc, CancellationToken cancellationToken);

    Task<DemandOffer?> GetOfferAsync(Guid offerId, CancellationToken cancellationToken);

    /// <summary>Ofertas que a pessoa fez, em qualquer pedido e território, mais recentes primeiro.</summary>
    Task<IReadOnlyList<DemandOffer>> ListOffersByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Ofertas de um pedido, da mais antiga para a mais nova.</summary>
    Task<IReadOnlyList<DemandOffer>> ListOffersAsync(Guid demandId, CancellationToken cancellationToken);

    /// <summary>Quantas ofertas pendentes ou escolhidas cada pedido tem.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountOpenOffersAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken);
}
