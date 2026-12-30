using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>Transforma avisos da carteira territorial em notificações (via outbox).</summary>
public sealed class WalletNotificationHandler : IEventHandler<WalletNotificationEvent>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly IOutbox _outbox;

    public WalletNotificationHandler(IOutbox outbox) => _outbox = outbox;

    /// <summary>Tipo, título e texto do aviso.</summary>
    public static (string Kind, string Title, string Body) BuildMessage(WalletNotificationEvent e)
    {
        var value = $"{e.CurrencySymbol} {e.Amount}";
        var note = string.IsNullOrWhiteSpace(e.Note) ? string.Empty : $": \"{e.Note}\"";
        return e.Kind switch
        {
            WalletNotificationKind.Credited => ("wallet.credited", $"Você ganhou {value}", $"Crédito comunitário dado por {e.FromName}{note}."),
            WalletNotificationKind.FundAllocated => ("wallet.fund", $"Você recebeu {value} da caixa comum", $"{e.FromName} liberou o apoio{note}."),
            _ => ("wallet.received", $"Você recebeu {value}", $"{e.FromName} enviou {e.CurrencyName}{note}.")
        };
    }

    public async Task HandleAsync(WalletNotificationEvent appEvent, CancellationToken cancellationToken)
    {
        var (kind, title, body) = BuildMessage(appEvent);
        var payload = new NotificationDispatchPayload(
            kind,
            new[] { appEvent.RecipientUserId },
            title,
            body,
            new Dictionary<string, string> { ["territoryId"] = appEvent.TerritoryId.ToString() });

        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc),
            cancellationToken);
    }
}
