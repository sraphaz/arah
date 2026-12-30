namespace Arah.Application.Interfaces;

/// <summary>O retrato de um mês e desde quando o território é medido (nulo: ainda não começou).</summary>
public sealed record InsightSnapshot(IReadOnlyDictionary<string, int> Values, DateOnly? Since);

/// <summary>Retrato mensal dos números da Visão do território (FASE67): só contagens, sem pessoas.</summary>
public interface ITerritoryInsightSnapshotStore
{
    /// <summary>Grava ou troca os valores do mês; indicador ausente mantém o que já tinha.</summary>
    Task SaveAsync(Guid territoryId, DateOnly month, IReadOnlyDictionary<string, int> values, CancellationToken cancellationToken);

    Task<InsightSnapshot> GetAsync(Guid territoryId, DateOnly month, CancellationToken cancellationToken);
}
