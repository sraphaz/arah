using Arah.Application.Models;
using Arah.Domain.Wellness;

namespace Arah.Application.Interfaces;

/// <summary>Desfecho de guardar uma vaga ou confirmar um pagamento.</summary>
public enum WellnessSpotOutcome
{
    Done,

    /// <summary>As vagas do horário acabaram.</summary>
    Full,

    /// <summary>A pessoa já tem uma vaga (ou um Pix em aberto) neste horário.</summary>
    AlreadyBooked,

    /// <summary>O horário foi cancelado, ou o agendamento não estava mais no estado esperado.</summary>
    NotAllowed
}

/// <summary>Uma vaga a cancelar junto com o horário e o estado em que foi lida (a troca só vale se ainda estiver nele).</summary>
public sealed record WellnessCancellation(WellnessBooking Cancelled, WellnessBookingStatus ExpectedStatus);

/// <summary>Filtro da agenda: por serviço, por espaço ou por profissional (pelo menos um).</summary>
public sealed record WellnessSessionQuery(
    Guid TerritoryId,
    Guid? OfferingId,
    Guid? SpaceId,
    Guid? ProviderUserId,
    DateTime FromUtc,
    DateTime ToUtc,
    bool IncludeCancelled,
    int Take);

/// <summary>
/// Bem-estar (FASE51): espaços, serviços, horários e agendamentos. Guardar vaga, confirmar pagamento e
/// cancelar um horário travam o horário e gravam os avisos na mesma transação: duas pessoas nunca
/// ficam com a última vaga, e o aviso não se perde se o pedido cair no meio.
/// </summary>
public interface IWellnessRepository
{
    Task AddSpaceAsync(WellnessSpace space, CancellationToken cancellationToken);
    Task<WellnessSpace?> GetSpaceAsync(Guid spaceId, CancellationToken cancellationToken);
    Task UpdateSpaceAsync(WellnessSpace space, CancellationToken cancellationToken);
    Task<IReadOnlyList<WellnessSpace>> ListSpacesByIdsAsync(IReadOnlyCollection<Guid> spaceIds, CancellationToken cancellationToken);

    /// <summary>Espaços do território (ativos, ou todos de <paramref name="ownerUserId"/>), por nome.</summary>
    Task<IReadOnlyList<WellnessSpace>> ListSpacesAsync(Guid territoryId, Guid? ownerUserId, int skip, int take, CancellationToken cancellationToken);

    Task AddOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken);
    Task<WellnessOffering?> GetOfferingAsync(Guid offeringId, CancellationToken cancellationToken);
    Task UpdateOfferingAsync(WellnessOffering offering, CancellationToken cancellationToken);
    Task<IReadOnlyList<WellnessOffering>> ListOfferingsByIdsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken cancellationToken);

    /// <summary>
    /// Serviços do território, mais recentes primeiro. Com <paramref name="providerUserId"/>, todos os
    /// do profissional (qualquer status); senão só os ativos, sem os de <paramref name="excludedProviderIds"/>.
    /// </summary>
    Task<IReadOnlyList<WellnessOffering>> ListOfferingsAsync(
        Guid territoryId,
        Guid? providerUserId,
        Guid? spaceId,
        string? category,
        IReadOnlyCollection<Guid> excludedProviderIds,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>
    /// Grava o horário se ele não cruzar com outro marcado do mesmo profissional. A conferência e a gravação
    /// são serializadas por profissional (dois pedidos ao mesmo tempo não passam juntos). Grava na hora.
    /// </summary>
    Task<bool> TryAddSessionAsync(WellnessSession session, CancellationToken cancellationToken);
    Task<WellnessSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<WellnessSession>> ListSessionsByIdsAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken);

    /// <summary>Horários que começam entre <c>FromUtc</c> e <c>ToUtc</c>, em ordem de início.</summary>
    Task<IReadOnlyList<WellnessSession>> ListSessionsAsync(WellnessSessionQuery query, CancellationToken cancellationToken);

    /// <summary>Vagas ocupadas por horário (confirmadas e Pix dentro do prazo).</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountTakenAsync(IReadOnlyCollection<Guid> sessionIds, DateTime nowUtc, CancellationToken cancellationToken);

    Task<WellnessBooking?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken);

    /// <summary>Agendamentos da pessoa no território, por data do horário (próximos primeiro ou passados).</summary>
    Task<IReadOnlyList<WellnessBooking>> ListBookingsByUserAsync(Guid territoryId, Guid userId, bool past, DateTime nowUtc, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Agendamentos de um horário (para quem atende ver a lista).</summary>
    Task<IReadOnlyList<WellnessBooking>> ListBookingsBySessionAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>
    /// Recebimentos do profissional: agendamentos pagos pelo app e sem reembolso (confirmados ou cancelados
    /// fora do prazo), mais recentes primeiro.
    /// </summary>
    Task<IReadOnlyList<WellnessBooking>> ListEarningsAsync(Guid territoryId, Guid providerUserId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Totais dos recebimentos sobre tudo (não só a página): líquido liberado (horário terminado até
    /// <paramref name="releasedIfEndedBeforeUtc"/>), líquido a liberar e taxas.
    /// </summary>
    Task<(long Available, long Scheduled, long Fees)> SumEarningsAsync(Guid territoryId, Guid providerUserId, DateTime releasedIfEndedBeforeUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Guarda a vaga se o horário estiver marcado, houver vaga (contando Pix dentro do prazo) e a pessoa
    /// não tiver outra vaga ativa nele. Um Pix vencido da mesma pessoa é cancelado antes.
    /// </summary>
    Task<WellnessSpotOutcome> TryReserveAsync(WellnessBooking booking, int capacity, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken);

    /// <summary>Anota o id da cobrança no agendamento esperando pagamento.</summary>
    Task AttachPaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Confirma um agendamento esperando pagamento. Com o horário travado, confere de novo a vaga
    /// (o Pix pode ter caído depois do prazo da reserva): sem vaga, devolve <see cref="WellnessSpotOutcome.Full"/>.
    /// </summary>
    Task<WellnessSpotOutcome> TryConfirmAsync(Guid bookingId, int capacity, DateTime paidAtUtc, DateTime nowUtc, OutboxMessage? notification, CancellationToken cancellationToken);

    /// <summary>Grava o cancelamento se o agendamento ainda estava em <paramref name="expectedStatus"/>.</summary>
    Task<bool> TryCancelBookingAsync(WellnessBooking cancelled, WellnessBookingStatus expectedStatus, IReadOnlyList<OutboxMessage> notifications, CancellationToken cancellationToken);

    /// <summary>
    /// Cancela o horário (se ainda marcado) e os agendamentos dele, com os avisos, numa transação. Recusa
    /// tudo se alguma vaga ativa mudou de estado (ou surgiu) desde a leitura: o chamador lê de novo.
    /// </summary>
    Task<bool> TryCancelSessionAsync(
        WellnessSession session,
        IReadOnlyList<WellnessCancellation> cancellations,
        IReadOnlyList<OutboxMessage> notifications,
        CancellationToken cancellationToken);

    /// <summary>
    /// Pix que caiu num agendamento já cancelado (e ainda sem pagamento registrado): anota o pagamento e
    /// abre o estorno do valor inteiro. False se já estava registrado.
    /// </summary>
    Task<bool> TryRecordLatePaymentAsync(Guid bookingId, string gatewayPaymentId, DateTime paidAtUtc, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Estornos ainda pendentes, atualizados antes de <paramref name="olderThanUtc"/> (para tentar de novo).</summary>
    Task<IReadOnlyList<WellnessBooking>> ListPendingRefundsAsync(DateTime olderThanUtc, int take, CancellationToken cancellationToken);

    /// <summary>Marca o estorno como feito.</summary>
    Task MarkRefundedAsync(Guid bookingId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Serviços de outros profissionais esperando a resposta do espaço.</summary>
    Task<IReadOnlyList<WellnessOffering>> ListPendingForSpaceAsync(Guid spaceId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Quantos pedidos o espaço tem esperando resposta.</summary>
    Task<int> CountPendingForSpaceAsync(Guid spaceId, CancellationToken cancellationToken);

    /// <summary>
    /// Responde o pedido só se ele ainda estiver pendente para este espaço (o profissional pode ter mudado de
    /// espaço ou alguém já respondido). Grava na hora; devolve se mudou.
    /// </summary>
    Task<bool> TryDecideSpaceRequestAsync(Guid offeringId, Guid spaceId, WellnessSpaceApproval decision, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Grava a avaliação se o agendamento ainda não tiver uma (uma por agendamento).</summary>
    Task<bool> TryAddReviewAsync(WellnessReview review, CancellationToken cancellationToken);

    /// <summary>Avaliações de um serviço, mais recentes primeiro, sem as de <paramref name="excludedUserIds"/>.</summary>
    Task<IReadOnlyList<WellnessReview>> ListReviewsAsync(Guid offeringId, IReadOnlyCollection<Guid> excludedUserIds, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Média e quantidade de avaliações por serviço.</summary>
    Task<IReadOnlyDictionary<Guid, (double Average, int Count)>> RatingsAsync(IReadOnlyCollection<Guid> offeringIds, IReadOnlyCollection<Guid> excludedUserIds, CancellationToken cancellationToken);

    /// <summary>Quais destes agendamentos já foram avaliados.</summary>
    Task<IReadOnlySet<Guid>> ReviewedBookingIdsAsync(IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken);

    /// <summary>Todos os agendamentos da pessoa (qualquer território), para exportação e exclusão da conta.</summary>
    Task<IReadOnlyList<WellnessBooking>> ListAllBookingsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Avaliações que a pessoa escreveu (exportação).</summary>
    Task<IReadOnlyList<WellnessReview>> ListReviewsByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Apaga as avaliações que a pessoa escreveu (exclusão da conta). Grava na hora.</summary>
    Task<int> DeleteReviewsByUserAsync(Guid userId, CancellationToken cancellationToken);
}
