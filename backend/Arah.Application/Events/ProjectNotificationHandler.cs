using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>Transforma avisos de projetos em notificações (via outbox).</summary>
public sealed class ProjectNotificationHandler : IEventHandler<ProjectNotificationEvent>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly IOutbox _outbox;

    public ProjectNotificationHandler(IOutbox outbox) => _outbox = outbox;

    public async Task HandleAsync(ProjectNotificationEvent appEvent, CancellationToken cancellationToken)
    {
        var need = appEvent.NeedTitle is null ? string.Empty : $" ({appEvent.NeedTitle})";
        var (kind, title, body) = appEvent.Kind switch
        {
            ProjectNotificationKind.Activated => (
                "project.activated", "Projeto começou", $"\"{appEvent.ProjectTitle}\" já tem gente suficiente e está ativo."),
            ProjectNotificationKind.CommitmentOffered => (
                "project.commitment.offered", "Ofereceram ajuda", $"Alguém quer ajudar em \"{appEvent.ProjectTitle}\"{need}."),
            ProjectNotificationKind.CommitmentConfirmed => (
                "project.commitment.confirmed", "Ajuda confirmada", $"A organização de \"{appEvent.ProjectTitle}\" confirmou a sua ajuda{need}."),
            ProjectNotificationKind.CommitmentFulfilled => (
                "project.commitment.fulfilled", "Obrigado pela ajuda", $"Sua ajuda em \"{appEvent.ProjectTitle}\"{need} foi registrada."),
            ProjectNotificationKind.NeedMatchesOffer => (
                MatchNotices.Project, "Um projeto precisa do que você oferece",
                $"\"{appEvent.ProjectTitle}\" procura \"{appEvent.NeedTitle}\", que combina com uma oferta sua."),
            _ => (
                "project.commitment.withdrawn", "Ajuda retirada", $"Uma pessoa não vai mais ajudar em \"{appEvent.ProjectTitle}\"{need}.")
        };

        var payload = new NotificationDispatchPayload(
            kind,
            new[] { appEvent.RecipientUserId },
            title,
            body,
            new Dictionary<string, string>
            {
                ["projectId"] = appEvent.ProjectId.ToString(),
                ["territoryId"] = appEvent.TerritoryId.ToString()
            });

        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, JsonOptions), appEvent.OccurredAtUtc),
            cancellationToken);
    }
}
