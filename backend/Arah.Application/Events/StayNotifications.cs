using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Models;
using Arah.Domain.Stays;

namespace Arah.Application.Events;

/// <summary>Tipos de aviso da hospedagem.</summary>
public enum StayNotificationKind
{
    /// <summary>Para quem hospeda: chegou um pedido.</summary>
    Requested,

    /// <summary>Para quem pediu: a estadia foi aceita.</summary>
    Accepted,

    /// <summary>Para quem pediu: a estadia foi recusada.</summary>
    Declined,

    /// <summary>Para a outra parte: a estadia foi cancelada.</summary>
    Cancelled,

    /// <summary>Para quem hospeda: reserva automática confirmada (sem precisar aceitar).</summary>
    Booked,

    /// <summary>Para quem hospeda: o hóspede chegou.</summary>
    CheckedIn,

    /// <summary>Para a outra parte: a saída foi marcada.</summary>
    CheckedOut
}

/// <summary>
/// Monta os avisos da hospedagem (FASE18) como mensagens do outbox. Os repositórios gravam a
/// mensagem na mesma transação da mudança do pedido.
/// </summary>
public static class StayNotifications
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public static OutboxMessage Build(StayNotificationKind kind, Guid recipientUserId, StayRequest request, string listingTitle, DateTime nowUtc)
    {
        var dates = $"{Day(request.CheckIn)} a {Day(request.CheckOut)}";
        var (type, title, body) = kind switch
        {
            StayNotificationKind.Requested => (
                "stay.requested", "Novo pedido de estadia",
                $"Pedido para \"{listingTitle}\", de {dates}, {request.Guests} {(request.Guests == 1 ? "pessoa" : "pessoas")}."),
            StayNotificationKind.Accepted => (
                "stay.accepted", "Estadia aceita",
                $"Sua estadia em \"{listingTitle}\", de {dates}, foi aceita. Combine o pagamento e a chegada com quem hospeda."),
            StayNotificationKind.Declined => (
                "stay.declined", "Pedido de estadia recusado",
                $"Quem hospeda \"{listingTitle}\" não pode receber você de {dates}."),
            StayNotificationKind.Booked => (
                "stay.booked", "Nova reserva confirmada",
                $"Reserva automática em \"{listingTitle}\", de {dates}, {request.Guests} {(request.Guests == 1 ? "pessoa" : "pessoas")}. As datas já estão ocupadas."),
            StayNotificationKind.CheckedIn => (
                "stay.checkedin", "Hóspede chegou",
                $"O check-in em \"{listingTitle}\" foi feito pelo app."),
            StayNotificationKind.CheckedOut => (
                "stay.checkedout", "Estadia encerrada",
                $"O check-out em \"{listingTitle}\" foi marcado. Obrigado por usar o Arah."),
            _ => (
                "stay.cancelled", "Estadia cancelada",
                $"A estadia em \"{listingTitle}\", de {dates}, foi cancelada.")
        };

        var payload = new NotificationDispatchPayload(
            type,
            new[] { recipientUserId },
            title,
            body,
            new Dictionary<string, string>
            {
                ["stayRequestId"] = request.Id.ToString(),
                ["listingId"] = request.ListingId.ToString(),
                ["territoryId"] = request.TerritoryId.ToString()
            });
        return new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), nowUtc);
    }

    private static string Day(DateOnly date) => date.ToString("dd/MM", CultureInfo.InvariantCulture);
}
