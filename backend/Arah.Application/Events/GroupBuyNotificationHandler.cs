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
        if (appEvent.RecipientUserIds.Count == 0)
        {
            return;
        }

        var (kind, title, body) = appEvent.Kind switch
        {
            GroupBuyNotificationKind.GoalReached => (
                "groupbuy.goal", "A meta foi alcançada", $"\"{appEvent.Title}\" chegou à meta. Você já pode fechar a compra."),
            GroupBuyNotificationKind.Confirmed => (
                "groupbuy.confirmed", "Compra coletiva fechada",
                appEvent.PriceLabel is null
                    ? $"\"{appEvent.Title}\" foi fechada. Combine o pagamento e a entrega com quem organizou."
                    : $"\"{appEvent.Title}\" foi fechada a {appEvent.PriceLabel} por unidade. Combine o pagamento e a entrega com quem organizou."),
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

        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc),
            cancellationToken);
    }
}
