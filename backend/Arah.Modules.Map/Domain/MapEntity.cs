namespace Arah.Modules.Map.Domain;

public sealed class MapEntity
{
    public MapEntity(
        Guid id,
        Guid territoryId,
        Guid createdByUserId,
        string name,
        string category,
        double latitude,
        double longitude,
        MapEntityStatus status,
        MapEntityVisibility visibility,
        int confirmationCount,
        DateTime createdAtUtc,
        string? kind = null)
    {
        if (territoryId == Guid.Empty)
        {
            throw new ArgumentException("Territory ID is required.", nameof(territoryId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        if (!MapEntityCategory.TryNormalize(category, out var normalizedCategory))
        {
            throw new ArgumentException(
                $"Category must be one of: {MapEntityCategory.AllowedList}.",
                nameof(category));
        }

        if (!Arah.Domain.Geo.GeoCoordinate.IsValid(latitude, longitude))
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude/longitude is invalid.");
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user ID is required.", nameof(createdByUserId));
        }

        Id = id;
        TerritoryId = territoryId;
        CreatedByUserId = createdByUserId;
        Name = name.Trim();
        Category = category.Trim();
        Latitude = latitude;
        Longitude = longitude;
        Status = status;
        Visibility = visibility;
        ConfirmationCount = confirmationCount > int.MaxValue ? int.MaxValue : confirmationCount;
        CreatedAtUtc = createdAtUtc;
        Kind = MapPlaceKind.Normalize(kind);
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid CreatedByUserId { get; }
    public string Name { get; }
    public string Category { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public MapEntityStatus Status { get; }
    public MapEntityVisibility Visibility { get; }
    public int ConfirmationCount { get; }
    public DateTime CreatedAtUtc { get; }

    /// <summary>
    /// Tipo específico do lugar para o ícone e os filtros do mapa (cachoeira, comida, hospedagem...);
    /// nulo quando não se sabe. Ver <see cref="MapPlaceKind"/>.
    /// </summary>
    public string? Kind { get; }
}
