using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>Transforma avisos de pedidos e ofertas em notificações (via outbox).</summary>
public sealed class DemandNotificationHandler : IEventHandler<DemandNotificationEvent>
{
    /// <summary>Tipo do aviso de pedido que combina: a pessoa desliga em "Mercado e pedidos".</summary>
    public const string NeedMatchKind = "demand.match";

    /// <summary>Avisos de pedido que combina por pessoa em 24 horas.</summary>
    public const int MaxMatchNoticesPerDay = 3;

    /// <summary>
    /// A pessoa já recebeu o máximo do dia. Conferido na entrega, e não ao criar o pedido: vários pedidos podem
    /// entrar na fila antes de o primeiro aviso ser gravado.
    /// </summary>
    public static bool ReachedDailyMatchLimit(IEnumerable<UserNotification> recent, DateTime nowUtc) =>
        recent.Count(n => n.Kind == NeedMatchKind && n.CreatedAtUtc > nowUtc.AddDays(-1)) >= MaxMatchNoticesPerDay;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly IOutbox _outbox;

    public DemandNotificationHandler(IOutbox outbox) => _outbox = outbox;

    public async Task HandleAsync(DemandNotificationEvent appEvent, CancellationToken cancellationToken)
    {
        var (kind, title, body) = appEvent.Kind switch
        {
            DemandNotificationKind.NeedMatchesOffer => (
                NeedMatchKind, "Alguém precisa do que você oferece", $"\"{appEvent.DemandTitle}\" combina com uma oferta sua."),
            DemandNotificationKind.CounterProposed => (
                "demand.counter.proposed", "Nova contraproposta", $"Quem publicou \"{appEvent.DemandTitle}\" propôs outras condições para você."),
            DemandNotificationKind.CounterAccepted => (
                "demand.counter.accepted", "Contraproposta aceita", $"Sua contraproposta em \"{appEvent.DemandTitle}\" foi aceita. Está combinado."),
            DemandNotificationKind.CounterDeclined => (
                "demand.counter.declined", "Contraproposta recusada", $"Sua contraproposta em \"{appEvent.DemandTitle}\" não foi aceita. As condições de antes continuam em aberto."),
            DemandNotificationKind.OfferReceived when appEvent.IsTradePost => (
                "demand.offer.received", "Nova proposta de troca", $"Um vizinho propôs uma troca por \"{appEvent.DemandTitle}\"."),
            DemandNotificationKind.OfferAccepted when appEvent.IsTradePost => (
                "demand.offer.accepted", "Troca aceita", $"Quem publicou \"{appEvent.DemandTitle}\" aceitou a sua proposta."),
            DemandNotificationKind.OfferDeclined when appEvent.IsTradePost => (
                "demand.offer.declined", "Não foi desta vez", $"Sua proposta para \"{appEvent.DemandTitle}\" não foi escolhida."),
            DemandNotificationKind.DemandCancelled when appEvent.IsTradePost => (
                "demand.cancelled", "Troca encerrada", $"\"{appEvent.DemandTitle}\" foi encerrada por quem publicou."),
            DemandNotificationKind.OfferReceived when appEvent.IsOfferPost => (
                "demand.offer.received", "Alguém tem interesse", $"Um vizinho tem interesse na sua oferta \"{appEvent.DemandTitle}\"."),
            DemandNotificationKind.OfferReceived => (
                "demand.offer.received", "Nova oferta no seu pedido", $"Alguém respondeu a \"{appEvent.DemandTitle}\"."),
            DemandNotificationKind.OfferAccepted when appEvent.IsOfferPost => (
                "demand.offer.accepted", "Você foi escolhido", $"Quem ofereceu \"{appEvent.DemandTitle}\" quer combinar com você."),
            DemandNotificationKind.OfferAccepted => (
                "demand.offer.accepted", "Sua oferta foi escolhida", $"Quem pediu \"{appEvent.DemandTitle}\" escolheu a sua oferta."),
            DemandNotificationKind.OfferDeclined when appEvent.IsOfferPost => (
                "demand.offer.declined", "Não foi desta vez", $"Seu interesse em \"{appEvent.DemandTitle}\" não foi escolhido."),
            DemandNotificationKind.OfferDeclined => (
                "demand.offer.declined", "Sua oferta não foi escolhida", $"Sua oferta para \"{appEvent.DemandTitle}\" não foi escolhida."),
            DemandNotificationKind.DemandCancelled when appEvent.IsOfferPost => (
                "demand.cancelled", "Oferta encerrada", $"\"{appEvent.DemandTitle}\" foi encerrada por quem ofereceu."),
            _ => (
                "demand.cancelled", "Pedido cancelado", $"\"{appEvent.DemandTitle}\" foi cancelado por quem pediu.")
        };

        var payload = new NotificationDispatchPayload(
            kind,
            new[] { appEvent.RecipientUserId },
            title,
            body,
            new Dictionary<string, string>
            {
                ["demandId"] = appEvent.DemandId.ToString(),
                ["territoryId"] = appEvent.TerritoryId.ToString()
            });

        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc),
            cancellationToken);
    }
}
