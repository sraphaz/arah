using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>Transforma avisos da compra coletiva em notificações (via outbox).</summary>
public sealed class GroupBuyNotificationHandler : IEventHandler<GroupBuyNotificationEvent>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly IOutbox _outbox;

    public GroupBuyNotificationHandler(IOutbox outbox) => _outbox = outbox;

    public async Task HandleAsync(GroupBuyNotificationEvent appEvent, CancellationToken cancellationToken)
    {
        var message = BuildMessage(appEvent);
        if (message is not null)
        {
            await _outbox.EnqueueAsync(message, cancellationToken);
        }
    }

    /// <summary>Monta a mensagem do outbox do aviso (null quando não há para quem avisar).</summary>
    public static OutboxMessage? BuildMessage(GroupBuyNotificationEvent appEvent)
    {
        if (appEvent.RecipientUserIds.Count == 0)
        {
            return null;
        }

        var (kind, title, body) = appEvent.Kind switch
        {
            GroupBuyNotificationKind.GoalReached => (
                "groupbuy.goal", "A meta foi alcançada", $"\"{appEvent.Title}\" chegou à meta. Você já pode fechar a compra."),
            GroupBuyNotificationKind.Confirmed => (
                "groupbuy.confirmed", "Compra coletiva fechada",
                (appEvent.PriceLabel is null
                    ? $"\"{appEvent.Title}\" foi fechada. Combine o pagamento e a entrega com quem organizou."
                    : $"\"{appEvent.Title}\" foi fechada a {appEvent.PriceLabel} por unidade. Combine o pagamento e a entrega com quem organizou.")
                + (appEvent.NextRoundOpened ? " A próxima rodada já está aberta: entre de novo se quiser participar." : string.Empty)),
            GroupBuyNotificationKind.PickupChanged => (
                "groupbuy.pickup", "Onde e quando retirar", $"Quem organizou \"{appEvent.Title}\" disse onde e quando retirar. Veja na compra."),
            _ => (
                "groupbuy.cancelled", "Compra coletiva cancelada", $"\"{appEvent.Title}\" foi cancelada por quem organizou.")
        };

        var payload = new NotificationDispatchPayload(
            kind,
            appEvent.RecipientUserIds,
            title,
            body,
            new Dictionary<string, string>
            {
                ["groupBuyId"] = appEvent.GroupBuyId.ToString(),
                ["territoryId"] = appEvent.TerritoryId.ToString()
            });

        return new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc);
    }
}
