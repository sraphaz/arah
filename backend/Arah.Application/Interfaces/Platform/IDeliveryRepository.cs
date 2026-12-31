using Arah.Domain.Deliveries;

namespace Arah.Application.Interfaces;

/// <summary>
/// Entregadores e pedidos de entrega (FASE21). Toda mudança de andamento é condicional e atômica:
/// só acontece se o pedido ainda estiver no estado esperado (e, quando importa, com o mesmo
/// entregador), para que dois entregadores não peguem a mesma entrega.
/// </summary>
public interface IDeliveryRepository
{
    Task<CourierProfile?> GetCourierAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken);
    Task AddCourierAsync(CourierProfile courier, CancellationToken cancellationToken);
    Task UpdateCourierAsync(CourierProfile courier, CancellationToken cancellationToken);

    /// <summary>Entregadores disponíveis do território (para avisar de pedido novo), no máximo <paramref name="take"/>.</summary>
    Task<IReadOnlyList<CourierProfile>> ListAvailableCouriersAsync(Guid territoryId, int take, CancellationToken cancellationToken);

    Task AddRequestAsync(DeliveryRequest request, CancellationToken cancellationToken);
    Task<DeliveryRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Pedidos abertos do território, mais antigos primeiro (quem pediu antes é atendido antes).</summary>
    Task<IReadOnlyList<DeliveryRequest>> ListOpenAsync(Guid territoryId, Guid excludeRequesterId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Pedidos que fiz, mais recentes primeiro.</summary>
    Task<IReadOnlyList<DeliveryRequest>> ListByRequesterAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Entregas que aceitei, as em andamento primeiro.</summary>
    Task<IReadOnlyList<DeliveryRequest>> ListByCourierAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Aberto → aceito por <paramref name="courierUserId"/>. Falso se outro chegou antes ou foi cancelado.</summary>
    Task<bool> TryAcceptAsync(Guid requestId, Guid courierUserId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Muda o andamento só se estiver em <paramref name="from"/> (e, com <paramref name="courierUserId"/>, só desse entregador).</summary>
    Task<bool> TryMoveAsync(
        Guid requestId,
        IReadOnlyCollection<DeliveryStatus> from,
        DeliveryStatus to,
        Guid? courierUserId,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>A última posição do entregador; null se ele não a mostra.</summary>
    Task<CourierLocation?> GetCourierLocationAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>A última posição que esta pessoa mandou como entregadora; null se a corrida já é de outra.</summary>
    Task<CourierLocation?> GetOwnCourierLocationAsync(Guid requestId, Guid courierUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Troca a última posição (null apaga), só durante a corrida, só do entregador dela e só com a conta ativa. Entregar, desistir e
    /// cancelar apagam a posição junto com a mudança de andamento.
    /// </summary>
    Task<bool> TrySetCourierLocationAsync(Guid requestId, Guid courierUserId, CourierLocation? location, CancellationToken cancellationToken);

    /// <summary>Apaga a posição de todas as corridas da pessoa (exclusão da conta).</summary>
    Task ClearCourierLocationsAsync(Guid courierUserId, CancellationToken cancellationToken);
}
