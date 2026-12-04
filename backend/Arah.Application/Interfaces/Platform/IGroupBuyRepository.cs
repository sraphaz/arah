using Arah.Domain.GroupBuys;

namespace Arah.Application.Interfaces;

/// <summary>Totais de uma compra coletiva: soma das quantidades e quantas pessoas entraram.</summary>
public sealed record GroupBuyTotals(int TotalQuantity, int ParticipantCount);

/// <summary>
/// Compras coletivas do território e as adesões. Entrar, sair e mudar o status são
/// operações condicionais e atômicas: entrar e sair só valem com a compra aberta e no
/// prazo; confirmar e cancelar só valem com a compra aberta.
/// </summary>
public interface IGroupBuyRepository
{
    Task AddAsync(GroupBuy groupBuy, CancellationToken cancellationToken);
    Task<GroupBuy?> GetByIdAsync(Guid groupBuyId, CancellationToken cancellationToken);

    /// <summary>Compras abertas do território, as que fecham antes primeiro.</summary>
    Task<IReadOnlyList<GroupBuy>> ListOpenByTerritoryAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Compras que a pessoa organizou ou em que entrou (qualquer status), mais recentes primeiro.</summary>
    Task<IReadOnlyList<GroupBuy>> ListMineAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Muda o status só se ele ainda for <paramref name="from"/>. Devolve se mudou.</summary>
    Task<bool> TryChangeStatusAsync(Guid groupBuyId, GroupBuyStatus from, GroupBuyStatus to, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Entra ou muda a quantidade, só se a compra estiver aberta e no prazo. Devolve se gravou.</summary>
    Task<bool> TryUpsertParticipantAsync(GroupBuyParticipant participant, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Sai da compra, só se ela estiver aberta e no prazo. Devolve se saiu.</summary>
    Task<bool> TryRemoveParticipantAsync(Guid groupBuyId, Guid userId, DateTime nowUtc, CancellationToken cancellationToken);

    Task<GroupBuyParticipant?> GetParticipantAsync(Guid groupBuyId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Adesões da compra, por ordem de entrada.</summary>
    Task<IReadOnlyList<GroupBuyParticipant>> ListParticipantsAsync(Guid groupBuyId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, GroupBuyTotals>> GetTotalsAsync(IReadOnlyCollection<Guid> groupBuyIds, CancellationToken cancellationToken);
}
