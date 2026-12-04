using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>Transforma avisos de entregas em notificações (via outbox).</summary>
public sealed class DeliveryNotificationHandler : IEventHandler<DeliveryNotificationEvent>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly IOutbox _outbox;

    public DeliveryNotificationHandler(IOutbox outbox) => _outbox = outbox;

    /// <summary>Tipo, título e texto do aviso.</summary>
    public static (string Kind, string Title, string Body) BuildMessage(DeliveryNotificationEvent e)
    {
        var route = $"{e.Pickup} → {e.Dropoff}";
        return e.Kind switch
        {
            DeliveryNotificationKind.NewRequest => ("delivery.new", "Nova entrega no território", route),
            DeliveryNotificationKind.Accepted => ("delivery.accepted", "Um entregador aceitou", $"{route}: vai buscar."),
            DeliveryNotificationKind.PickedUp => ("delivery.pickedup", "A caminho", $"{route}: já foi retirado."),
            DeliveryNotificationKind.Delivered => ("delivery.delivered", "Entregue", $"{route}: entrega concluída."),
            DeliveryNotificationKind.Released => ("delivery.released", "Entrega aberta de novo", $"{route}: o entregador não pôde ir; outro pode aceitar."),
            _ => ("delivery.cancelled", "Entrega cancelada", $"{route}: quem pediu cancelou.")
        };
    }

    public async Task HandleAsync(DeliveryNotificationEvent appEvent, CancellationToken cancellationToken)
    {
        var (kind, title, body) = BuildMessage(appEvent);
        var payload = new NotificationDispatchPayload(
            kind,
            new[] { appEvent.RecipientUserId },
            title,
            body,
            new Dictionary<string, string>
            {
                ["deliveryId"] = appEvent.RequestId.ToString(),
                ["territoryId"] = appEvent.TerritoryId.ToString()
            });

        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc),
            cancellationToken);
    }
}
