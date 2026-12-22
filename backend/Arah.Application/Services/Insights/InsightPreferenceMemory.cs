using Arah.Application.Interfaces;

namespace Arah.Application.Services.Insights;

/// <summary>Sugestões dispensadas e regras desligadas em memória (dev e testes).</summary>
public sealed class InsightPreferenceMemory : IInsightPreferenceStore
{
    private readonly object _gate = new();
    private readonly HashSet<(Guid UserId, Guid TerritoryId, string Key)> _dismissed = new();
    private readonly HashSet<(Guid TerritoryId, string Rule)> _disabled = new();

    public Task DismissAsync(Guid userId, Guid territoryId, string insightKey, DateTime atUtc, CancellationToken cancellationToken)
    {
        lock (_gate) _dismissed.Add((userId, territoryId, insightKey));
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> ListDismissedAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlySet<string> keys = _dismissed.Where(d => d.UserId == userId && d.TerritoryId == territoryId)
                .Select(d => d.Key).ToHashSet(StringComparer.Ordinal);
            return Task.FromResult(keys);
        }
    }

    public Task<IReadOnlySet<string>> ListDisabledRulesAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlySet<string> rules = _disabled.Where(d => d.TerritoryId == territoryId).Select(d => d.Rule).ToHashSet(StringComparer.Ordinal);
            return Task.FromResult(rules);
        }
    }

    public Task SetRuleEnabledAsync(Guid territoryId, string rule, bool enabled, Guid byUserId, DateTime atUtc, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (enabled) _disabled.Remove((territoryId, rule));
            else _disabled.Add((territoryId, rule));
        }

        return Task.CompletedTask;
    }

    public Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        lock (_gate) _dismissed.RemoveWhere(d => d.UserId == userId);
        return Task.CompletedTask;
    }
}
