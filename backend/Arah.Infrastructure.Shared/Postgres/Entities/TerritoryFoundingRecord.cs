namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Fundação de território (tabela territory_foundings). Um registro por território.</summary>
public sealed class TerritoryFoundingRecord
{
    public Guid TerritoryId { get; set; }
    public Guid FounderUserId { get; set; }
    public Guid FounderCapabilityId { get; set; }
    public int ResidentGoal { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateTime? EstablishedAtUtc { get; set; }
}

/// <summary>Município do IBGE ligado ao território (tabela municipality_territories).</summary>
public sealed class MunicipalityTerritoryRecord
{
    public int IbgeCode { get; set; }
    public Guid TerritoryId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
