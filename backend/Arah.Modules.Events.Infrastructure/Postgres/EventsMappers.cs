using Arah.Application.Models;
using Arah.Domain.Events;
using Arah.Modules.Events.Infrastructure.Postgres.Entities;

namespace Arah.Modules.Events.Infrastructure.Postgres;

public static class EventsMappers
{
    public static TerritoryEventRecord ToRecord(this TerritoryEvent territoryEvent)
    {
        return new TerritoryEventRecord
        {
            Id = territoryEvent.Id,
            TerritoryId = territoryEvent.TerritoryId,
            Title = territoryEvent.Title,
            Description = territoryEvent.Description,
            StartsAtUtc = territoryEvent.StartsAtUtc,
            EndsAtUtc = territoryEvent.EndsAtUtc,
            Latitude = territoryEvent.Latitude,
            Longitude = territoryEvent.Longitude,
            LocationLabel = territoryEvent.LocationLabel,
            CreatedByUserId = territoryEvent.CreatedByUserId,
            CreatedByMembership = territoryEvent.CreatedByMembership,
            Status = territoryEvent.Status,
            Kind = territoryEvent.Kind,
            CreatedAtUtc = territoryEvent.CreatedAtUtc,
            UpdatedAtUtc = territoryEvent.UpdatedAtUtc
        };
    }

    public static TerritoryEvent ToDomain(this TerritoryEventRecord record)
    {
        return new TerritoryEvent(
            record.Id,
            record.TerritoryId,
            record.Title,
            record.Description,
            record.StartsAtUtc,
            record.EndsAtUtc,
            record.Latitude,
            record.Longitude,
            record.LocationLabel,
            record.CreatedByUserId,
            record.CreatedByMembership,
            record.Status,
            record.CreatedAtUtc,
            record.UpdatedAtUtc,
            record.Kind);
    }

    public static EventParticipationRecord ToRecord(this EventParticipation participation)
    {
        return new EventParticipationRecord
        {
            EventId = participation.EventId,
            UserId = participation.UserId,
            Status = participation.Status,
            Bringing = participation.Bringing,
            CreatedAtUtc = participation.CreatedAtUtc,
            UpdatedAtUtc = participation.UpdatedAtUtc
        };
    }

    public static EventParticipation ToDomain(this EventParticipationRecord record) =>
        new(record.EventId, record.UserId, record.Status, record.CreatedAtUtc, record.UpdatedAtUtc, record.Bringing);
}
