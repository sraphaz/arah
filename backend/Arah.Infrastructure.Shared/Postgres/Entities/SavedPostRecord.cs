namespace Arah.Infrastructure.Shared.Postgres.Entities;

public sealed class SavedPostRecord
{
    public Guid UserId { get; set; }
    public Guid PostId { get; set; }
    public Guid TerritoryId { get; set; }
    public DateTime SavedAtUtc { get; set; }
}
