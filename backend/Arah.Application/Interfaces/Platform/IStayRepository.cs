using Arah.Application.Models;
using Arah.Domain.Stays;

namespace Arah.Application.Interfaces;

/// <summary>Resultado de uma mudança num pedido de estadia.</summary>
public enum StayChangeOutcome
{
    /// <summary>Mudou (e gravou o aviso junto, quando havia).</summary>
    Done,

    /// <summary>O pedido ou a hospedagem não estava mais no estado esperado.</summary>
    NotAllowed,

    /// <summary>As datas cruzam com uma estadia já aceita ou com um período bloqueado por quem hospeda.</summary>
    DatesTaken,

    /// <summary>A pessoa já tem um pedido esperando resposta nesta hospedagem.</summary>
    AlreadyPending
}

/// <summary>
/// Resultado de uma mudança: o desfecho e o aviso que o repositório não gravou junto (o chamador
/// enfileira; null quando foi gravado na mesma transação ou quando não há aviso).
/// </summary>
public sealed record StayChange(StayChangeOutcome Outcome, OutboxMessage? MessageToEnqueue);

/// <summary>Noites ocupadas, só com as datas (para mostrar a agenda sem expor quem vem nem o que foi bloqueio).</summary>
public sealed record StayBookedRange(DateOnly CheckIn, DateOnly CheckOut);

/// <summary>
/// Hospedagens do território e os pedidos de estadia (FASE18). Pedir, aceitar, recusar, cancelar e
/// bloquear datas travam a hospedagem, conferem as datas e gravam o aviso na mesma transação: dois pedidos
/// aceitos nunca ocupam as mesmas noites, e o aviso não se perde se o pedido cair no meio.
/// </summary>
public interface IStayRepository
{
    Task AddListingAsync(StayListing listing, CancellationToken cancellationToken);
    Task<StayListing?> GetListingAsync(Guid listingId, CancellationToken cancellationToken);

    /// <summary>Várias hospedagens de uma vez (para montar listas sem uma consulta por item).</summary>
    Task<IReadOnlyList<StayListing>> ListListingsByIdsAsync(IReadOnlyCollection<Guid> listingIds, CancellationToken cancellationToken);

    /// <summary>Muda só o status (pausar e reativar não sobrescrevem edições feitas em outro aparelho).</summary>
    Task<bool> SetListingStatusAsync(Guid listingId, StayListingStatus status, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Grava só o ponto no mapa e a região dele (null tira), se a hospedagem ainda é a que foi lida, com
    /// <paramref name="seenUpdatedAtUtc"/>. False se mudou no meio: nada é gravado.
    /// </summary>
    Task<bool> TrySetLocationAsync(
        Guid listingId, StayLocation? location, DateTime seenUpdatedAtUtc, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Tira o ponto sem conferir nada (saída da conta). Vale também sem ponto: quem leu a hospedagem antes já não
    /// consegue gravar um depois.
    /// </summary>
    Task ClearLocationAsync(Guid listingId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Edita a hospedagem (título, preço, regras, status...), menos o ponto no mapa. <paramref name="edit"/> recebe a que
    /// está gravada agora, travada: o que uma edição não manda não desfaz o que outra acabou de gravar. Null se ela não
    /// existe mais.
    /// </summary>
    Task<StayListing?> UpdateListingAsync(Guid listingId, Action<StayListing> edit, CancellationToken cancellationToken);

    /// <summary>
    /// Hospedagens ativas do território, mais recentes primeiro, sem as de
    /// <paramref name="excludedHostIds"/> (filtradas antes de paginar) e que servem para
    /// <paramref name="search"/>. A área olha o centro da região: filtrar pelo ponto exato deixaria encontrá-lo
    /// encolhendo a área. Com datas, saem as que têm estadia aceita ou bloqueio em alguma das noites.
    /// </summary>
    Task<IReadOnlyList<StayListing>> ListActiveAsync(
        Guid territoryId,
        IReadOnlyCollection<Guid> excludedHostIds,
        int skip,
        int take,
        CancellationToken cancellationToken,
        StaySearch? search = null);

    /// <summary>Hospedagens de quem hospeda no território (qualquer status).</summary>
    Task<IReadOnlyList<StayListing>> ListByHostAsync(Guid territoryId, Guid hostUserId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Estadias aceitas da hospedagem que ainda não terminaram em <paramref name="fromDate"/>.</summary>
    Task<IReadOnlyList<StayBookedRange>> ListBookedAsync(Guid listingId, DateOnly fromDate, CancellationToken cancellationToken);

    /// <summary>
    /// Períodos bloqueados por quem hospeda que ainda não terminaram em <paramref name="fromDate"/>
    /// (todos, sem a data).
    /// </summary>
    Task<IReadOnlyList<StayBlock>> ListBlocksAsync(Guid listingId, DateOnly? fromDate, CancellationToken cancellationToken);

    /// <summary>
    /// Bloqueia o período se nenhuma estadia aceita o cruza (senão, <see cref="StayChangeOutcome.DatesTaken"/>).
    /// Bloqueios que ele cruza viram um só (<see cref="StayBlock.Merge"/>).
    /// </summary>
    Task<StayChangeOutcome> TryBlockAsync(StayBlock block, CancellationToken cancellationToken);

    /// <summary>Libera um período bloqueado. <see cref="StayChangeOutcome.NotAllowed"/> quando ele não existe mais.</summary>
    Task<StayChangeOutcome> TryUnblockAsync(Guid listingId, Guid blockId, CancellationToken cancellationToken);

    /// <summary>Apaga todos os períodos bloqueados da hospedagem, inclusive os que já passaram (exclusão de conta).</summary>
    Task ClearBlocksAsync(Guid listingId, CancellationToken cancellationToken);

    Task<StayRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Pedidos que a pessoa fez (como hóspede) ou recebeu (como quem hospeda), mais recentes primeiro.</summary>
    Task<IReadOnlyList<StayRequest>> ListRequestsAsync(
        Guid territoryId,
        Guid userId,
        bool asHost,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>
    /// Estadias aceitas de quem hospeda no território com alguma noite entre <paramref name="from"/> e
    /// <paramref name="to"/> (sem ele).
    /// </summary>
    Task<IReadOnlyList<StayRequest>> ListHostAcceptedAsync(
        Guid territoryId, Guid hostUserId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Pedidos que esperam resposta de quem hospeda, com a chegada em <paramref name="fromDate"/> ou depois.</summary>
    Task<int> CountHostPendingAsync(Guid territoryId, Guid hostUserId, DateOnly fromDate, CancellationToken cancellationToken);

    /// <summary>
    /// Cria o pedido se a hospedagem estiver ativa, as datas não cruzarem com uma estadia aceita nem com
    /// um período bloqueado e a pessoa não tiver outro pedido esperando resposta nela. Já entra aceito se
    /// <paramref name="booksInstantly"/> disser que sim para a hospedagem travada, e não para a que foi lida antes.
    /// </summary>
    Task<StayChange> TryCreateRequestAsync(
        StayRequest request,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken,
        Func<StayListing, bool>? booksInstantly = null);

    /// <summary>
    /// Muda o pedido de <paramref name="from"/> para <paramref name="to"/>. Para aceitar, confere de
    /// novo, com a hospedagem travada, que as datas continuam livres.
    /// </summary>
    Task<StayChange> TryMoveRequestAsync(
        Guid requestId,
        StayRequestStatus from,
        StayRequestStatus to,
        DateTime nowUtc,
        Func<StayRequest, OutboxMessage?> buildNotification,
        CancellationToken cancellationToken);

    /// <summary>Marca a chegada (estadia aceita, ainda sem check-in) e grava o aviso junto.</summary>
    Task<StayChange> TryCheckInAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken);

    /// <summary>Marca a saída (depois do check-in) e grava o aviso junto.</summary>
    Task<StayChange> TryCheckOutAsync(Guid requestId, DateTime nowUtc, Func<StayRequest, OutboxMessage?> buildNotification, CancellationToken cancellationToken);
}
