using Arah.Application.Interfaces;

namespace Arah.Application.Services.Insights;

/// <summary>Retratos mensais em memória (dev e testes).</summary>
public sealed class InsightSnapshotMemory : ITerritoryInsightSnapshotStore
{
    private readonly object _gate = new();
    private readonly Dictionary<(Guid TerritoryId, DateOnly Month, string Key), int> _values = new();

    public Task SaveAsync(Guid territoryId, DateOnly month, IReadOnlyDictionary<string, int> values, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            foreach (var (key, value) in values) _values[(territoryId, month, key)] = value;
        }

        return Task.CompletedTask;
    }

    public Task<InsightSnapshot> GetAsync(Guid territoryId, DateOnly month, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var mine = _values.Where(v => v.Key.TerritoryId == territoryId).ToList();
            return Task.FromResult(new InsightSnapshot(
                mine.Where(v => v.Key.Month == month).ToDictionary(v => v.Key.Key, v => v.Value, StringComparer.Ordinal),
                mine.Count == 0 ? null : mine.Min(v => v.Key.Month)));
        }
    }
}
