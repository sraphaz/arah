using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Models;
using Arah.Domain.Wellness;

namespace Arah.Application.Events;

/// <summary>Tipos de aviso do bem-estar.</summary>
public enum WellnessNotificationKind
{
    /// <summary>Para o profissional: alguém agendou (vaga confirmada).</summary>
    Booked,

    /// <summary>Para quem agendou: vaga confirmada (pagamento caiu).</summary>
    Confirmed,

    /// <summary>Para o profissional: quem agendou cancelou.</summary>
    CancelledByParticipant,

    /// <summary>Para quem agendou: o profissional cancelou a vaga ou o horário (com reembolso, se pagou).</summary>
    CancelledByProvider,

    /// <summary>Para quem agendou: o Pix caiu depois que as vagas acabaram; o valor volta.</summary>
    PaidButFull
}

/// <summary>Monta os avisos do bem-estar (FASE51) como mensagens do outbox.</summary>
public static class WellnessNotifications
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public static OutboxMessage Build(
        WellnessNotificationKind kind,
        Guid recipientUserId,
        WellnessBooking booking,
        string offeringTitle,
        DateTime sessionStartsAtUtc,
        DateTime nowUtc,
        TimeZoneInfo? timeZone = null)
    {
        var when = When(sessionStartsAtUtc, timeZone ?? TimeZoneInfo.Utc);
        var refund = booking.RefundCents > 0 ? $" O valor de {Money(booking.RefundCents)} volta para você." : string.Empty;
        var (type, title, body) = kind switch
        {
            WellnessNotificationKind.Booked => (
                "wellness.booked", "Novo agendamento",
                $"Uma vaga em \"{offeringTitle}\" ({when}) foi confirmada."),
            WellnessNotificationKind.Confirmed => (
                "wellness.confirmed", "Agendamento confirmado",
                $"Sua vaga em \"{offeringTitle}\" ({when}) está confirmada."),
            WellnessNotificationKind.CancelledByParticipant => (
                "wellness.booking_cancelled", "Agendamento cancelado",
                $"Uma vaga em \"{offeringTitle}\" ({when}) foi cancelada por quem agendou."),
            WellnessNotificationKind.PaidButFull => (
                "wellness.full", "As vagas acabaram",
                $"O pagamento de \"{offeringTitle}\" ({when}) chegou depois que as vagas acabaram.{refund}"),
            _ => (
                "wellness.cancelled", "Atendimento cancelado",
                $"\"{offeringTitle}\" ({when}) foi cancelado pelo profissional.{refund}")
        };

        var payload = new NotificationDispatchPayload(
            type,
            new[] { recipientUserId },
            title,
            body,
            new Dictionary<string, string>
            {
                ["bookingId"] = booking.Id.ToString(),
                ["sessionId"] = booking.SessionId.ToString(),
                ["offeringId"] = booking.OfferingId.ToString(),
                ["territoryId"] = booking.TerritoryId.ToString()
            });
        return new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), nowUtc);
    }

    /// <summary>Para quem cuida do espaço: um profissional quer atender ali.</summary>
    public static OutboxMessage BuildSpaceRequest(Guid ownerUserId, WellnessOffering offering, WellnessSpace space, string providerName, DateTime nowUtc) =>
        Message("wellness.space_request", ownerUserId, "Pedido para atender no seu espaço",
            $"{(string.IsNullOrWhiteSpace(providerName) ? "Um profissional" : providerName)} quer oferecer \"{offering.Title}\" em {space.Name}.",
            new Dictionary<string, string>
            {
                ["offeringId"] = offering.Id.ToString(),
                ["spaceId"] = space.Id.ToString(),
                ["territoryId"] = offering.TerritoryId.ToString()
            },
            nowUtc);

    /// <summary>Para o profissional: o espaço aceitou (ou recusou) o serviço.</summary>
    public static OutboxMessage BuildSpaceDecision(Guid providerUserId, WellnessOffering offering, string spaceName, bool approved, DateTime nowUtc) =>
        Message(approved ? "wellness.space_approved" : "wellness.space_rejected", providerUserId,
            approved ? "Espaço aceitou seu serviço" : "Espaço recusou seu serviço",
            approved
                ? $"{spaceName} aceitou \"{offering.Title}\". Você já pode abrir horários lá."
                : $"{spaceName} não vai receber \"{offering.Title}\". Escolha outro lugar para o serviço.",
            new Dictionary<string, string>
            {
                ["offeringId"] = offering.Id.ToString(),
                ["territoryId"] = offering.TerritoryId.ToString()
            },
            nowUtc);

    private static OutboxMessage Message(string kind, Guid recipient, string title, string body, Dictionary<string, string> data, DateTime nowUtc)
    {
        var payload = new NotificationDispatchPayload(kind, new[] { recipient }, title, body, data);
        return new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), nowUtc);
    }

    // O texto do push usa o fuso configurado (Wellness:NotificationTimeZone); o app mostra no fuso do aparelho.
    private static string When(DateTime startsAtUtc, TimeZoneInfo timeZone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc), timeZone);
        return local.ToString("dd/MM 'às' HH'h'mm", CultureInfo.InvariantCulture);
    }

    private static string Money(long cents) =>
        string.Create(CultureInfo.GetCultureInfo("pt-BR"), $"R$ {cents / 100m:N2}");
}
