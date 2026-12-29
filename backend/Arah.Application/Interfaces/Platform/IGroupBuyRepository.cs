using Arah.Application.Models;
using Arah.Domain.GroupBuys;

namespace Arah.Application.Interfaces;

/// <summary>Totais de uma compra coletiva: soma das quantidades e quantas pessoas entraram.</summary>
public sealed record GroupBuyTotals(int TotalQuantity, int ParticipantCount);

/// <summary>Resultado de fechar ou cancelar uma compra.</summary>
public enum GroupBuyCloseOutcome
{
    /// <summary>Mudou o status (e gravou o aviso, quando havia).</summary>
    Closed,

    /// <summary>A compra não estava mais aberta.</summary>
    NotOpen,

    /// <summary>Pediu ao menos uma adesão e ninguém tinha entrado.</summary>
    NoParticipants
}

/// <summary>O que acontece junto com o fechamento: o aviso a quem entrou e a próxima rodada, quando há.</summary>
public sealed record GroupBuyClosingEffects(OutboxMessage? Notice, GroupBuy? NextRound = null);

/// <summary>
/// Fechamento de uma compra: o resultado, quem tinha entrado no instante do fechamento e o aviso
/// que o repositório não conseguiu gravar junto (o chamador enfileira; null quando já foi gravado
/// na mesma transação ou quando não há aviso).
/// </summary>
public sealed record GroupBuyClosing(
    GroupBuyCloseOutcome Outcome,
    IReadOnlyList<GroupBuyParticipant> Participants,
    OutboxMessage? MessageToEnqueue);

/// <summary>Mudança da retirada: se gravou e o aviso que falta enfileirar (null quando já foi gravado junto ou não há).</summary>
public sealed record GroupBuyPickupChange(bool Saved, OutboxMessage? MessageToEnqueue);

/// <summary>
/// Compras coletivas do território e as adesões. Entrar, sair e mudar o status são
/// operações condicionais e atômicas: entrar e sair só valem com a compra aberta e no
/// prazo; confirmar e cancelar só valem com a compra aberta.
/// </summary>
public interface IGroupBuyRepository
{
    Task AddAsync(GroupBuy groupBuy, CancellationToken cancellationToken);
    Task<GroupBuy?> GetByIdAsync(Guid groupBuyId, CancellationToken cancellationToken);

    /// <summary>
    /// Compras abertas do território, as que fecham antes primeiro, sem as organizadas por
    /// <paramref name="excludedOrganizerIds"/> (filtradas antes de paginar).
    /// </summary>
    Task<IReadOnlyList<GroupBuy>> ListOpenByTerritoryAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedOrganizerIds,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Compras que a pessoa organizou ou em que entrou (qualquer status), mais recentes primeiro.</summary>
    Task<IReadOnlyList<GroupBuy>> ListMineAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Fecha (<see cref="GroupBuyStatus.Confirmed"/>) ou cancela a compra aberta. Trava a compra, lê
    /// quem entrou, muda o status e grava o que <paramref name="decideEffects"/> devolve (o aviso e a
    /// próxima rodada) tudo de uma vez: ninguém entra nem sai no meio, e nada se perde se o pedido cair
    /// depois. A função recebe a compra como está gravada na hora, já travada.
    /// </summary>
    Task<GroupBuyClosing> TryCloseAsync(
        Guid groupBuyId,
        GroupBuyStatus to,
        bool requireParticipants,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, GroupBuyClosingEffects> decideEffects,
        CancellationToken cancellationToken);

    /// <summary>Muda a repetição, só se a compra estiver aberta. Devolve se gravou.</summary>
    Task<bool> TrySetRecurrenceAsync(Guid groupBuyId, GroupBuyRecurrence recurrence, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Muda ou tira (null) a retirada, só se a compra não estiver cancelada, e grava junto o aviso que
    /// <paramref name="buildNotice"/> devolve: um não fica sem o outro. A função recebe a compra travada, ainda com a
    /// retirada anterior, e quem entrou.
    /// </summary>
    Task<GroupBuyPickupChange> TrySetPickupAsync(
        Guid groupBuyId,
        string? pickup,
        DateTime nowUtc,
        Func<GroupBuy, IReadOnlyList<GroupBuyParticipant>, OutboxMessage?> buildNotice,
        CancellationToken cancellationToken);

    /// <summary>Apaga a retirada de todas as compras que a pessoa organizou, em qualquer andamento (exclusão de conta).</summary>
    Task ClearPickupsByOrganizerAsync(Guid organizerUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Muda as opções da próxima rodada, só se a compra estiver aberta e se repetir (lista vazia vale
    /// sempre que estiver aberta). Devolve se gravou.
    /// </summary>
    Task<bool> TrySetNextItemOptionsAsync(Guid groupBuyId, IReadOnlyList<string> options, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Grava o voto de quem já entrou, só se a compra estiver aberta, no prazo, se repetir e a lista de opções
    /// ainda for <paramref name="options"/> (a que a pessoa viu). Devolve se gravou; se não, o voto anterior fica.
    /// </summary>
    Task<bool> TrySetNextItemVotesAsync(
        Guid groupBuyId,
        Guid userId,
        IReadOnlyList<string> options,
        IReadOnlyList<string> votes,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Apaga os votos da pessoa em todas as rodadas, também nas fechadas e canceladas (exclusão de conta). A
    /// quantidade que ela pediu continua no histórico.
    /// </summary>
    Task ClearNextItemVotesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Entra ou muda a quantidade (o voto que já existe fica), só se a compra estiver aberta e no prazo. Devolve se gravou.</summary>
    Task<bool> TryUpsertParticipantAsync(GroupBuyParticipant participant, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Sai da compra, só se ela estiver aberta e no prazo. Com <paramref name="ignoreDeadline"/>
    /// (exclusão de conta), sai de qualquer compra ainda aberta, mesmo com o prazo vencido.
    /// Devolve se saiu.
    /// </summary>
    Task<bool> TryRemoveParticipantAsync(
        Guid groupBuyId,
        Guid userId,
        DateTime nowUtc,
        CancellationToken cancellationToken,
        bool ignoreDeadline = false);

    Task<GroupBuyParticipant?> GetParticipantAsync(Guid groupBuyId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Adesões da compra, por ordem de entrada.</summary>
    Task<IReadOnlyList<GroupBuyParticipant>> ListParticipantsAsync(Guid groupBuyId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, GroupBuyTotals>> GetTotalsAsync(IReadOnlyCollection<Guid> groupBuyIds, CancellationToken cancellationToken);
}
