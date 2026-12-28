namespace Arah.Domain.Events;

public sealed class EventParticipation
{
    public const int MaxBringingLength = 200;

    public EventParticipation(
        Guid eventId,
        Guid userId,
        EventParticipationStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        string? bringing = null)
    {
        if (eventId == Guid.Empty)
        {
            throw new ArgumentException("Event ID is required.", nameof(eventId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        EventId = eventId;
        UserId = userId;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        Bringing = bringing;
    }

    public Guid EventId { get; }
    public Guid UserId { get; }
    public EventParticipationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>O que a pessoa vai levar para a feira de trocas (null se não disse).</summary>
    public string? Bringing { get; private set; }

    public void UpdateStatus(EventParticipationStatus status, DateTime updatedAtUtc)
    {
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Diz ou muda o que a pessoa vai levar; vazio apaga.</summary>
    public void SetBringing(string bringing)
    {
        var text = bringing.Trim();
        if (text.Length > MaxBringingLength)
        {
            throw new ArgumentException($"Bringing must have at most {MaxBringingLength} characters.", nameof(bringing));
        }

        Bringing = text.Length == 0 ? null : text;
    }
}
