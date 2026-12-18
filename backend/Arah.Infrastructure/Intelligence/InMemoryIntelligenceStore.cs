using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;

namespace Arah.Infrastructure.Intelligence;

/// <summary>Inteligência territorial em memória (testes e ambiente sem Postgres).</summary>
public sealed class InMemoryIntelligenceStore : IIntelligenceStore
{
    private readonly object _lock = new();
    private readonly List<ExternalSignal> _signals = new();
    private readonly HashSet<Guid> _assessed = new();
    private readonly Dictionary<Guid, TerritoryIntelligencePolicy> _policies = new();
    private readonly List<IntelligencePolicyChange> _policyChanges = new();
    private readonly Dictionary<string, ProviderRun> _runs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string, DateOnly), int> _quota = new();
    private readonly Dictionary<string, ProviderHealth> _health = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SignalTerritoryMatch> _matches = new();
    private readonly List<AlertUpdate> _updates = new();
    private bool _emergencyOff;

    public Task<bool> TryAddSignalAsync(ExternalSignal signal, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_signals.Any(s =>
                    s.ContentHash == signal.ContentHash ||
                    (string.Equals(s.ProviderKey, signal.ProviderKey, StringComparison.OrdinalIgnoreCase) && s.ExternalId == signal.ExternalId)))
                return Task.FromResult(false);
            _signals.Add(signal);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<ExternalSignal>> ListSignalsAsync(int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<ExternalSignal>>(
                _signals.OrderByDescending(s => s.ReceivedAtUtc).Take(Math.Max(0, limit)).ToList());
    }

    public Task<int> GetQuotaUsageAsync(string providerKey, DateOnly day, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult(_quota.TryGetValue((providerKey.ToLowerInvariant(), day), out var n) ? n : 0);
    }

    public Task<(bool Reserved, int Used)> TryReserveQuotaAsync(string providerKey, DateOnly day, int calls, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var key = (providerKey.ToLowerInvariant(), day);
            var used = _quota.TryGetValue(key, out var n) ? n : 0;
            if (used + calls > limit) return Task.FromResult((false, used));
            _quota[key] = used + calls;
            return Task.FromResult((true, used + calls));
        }
    }

    public Task<bool> IsEmergencyOffAsync(CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_emergencyOff);
    }

    public Task SetEmergencyOffAsync(bool off, Guid? changedByUserId, CancellationToken cancellationToken)
    {
        lock (_lock) _emergencyOff = off;
        return Task.CompletedTask;
    }

    public Task RecordProviderHealthAsync(string providerKey, ProviderHealth health, CancellationToken cancellationToken)
    {
        lock (_lock) _health[providerKey] = health;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, ProviderHealth>> ListProviderHealthAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyDictionary<string, ProviderHealth>>(
                new Dictionary<string, ProviderHealth>(_health, StringComparer.OrdinalIgnoreCase));
    }

    public Task<ExternalSignal?> GetSignalAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_signals.FirstOrDefault(s => s.Id == id));
    }

    public Task<bool> TryAddMatchAsync(SignalTerritoryMatch match, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_matches.Any(m => m.SignalId == match.SignalId && m.TerritoryId == match.TerritoryId)) return Task.FromResult(false);
            _matches.Add(match);
            return Task.FromResult(true);
        }
    }

    public Task<SignalTerritoryMatch?> GetMatchAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_matches.FirstOrDefault(m => m.Id == id));
    }

    public Task<SignalTerritoryMatch?> GetMatchByWorkItemAsync(Guid workItemId, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_matches.FirstOrDefault(m => m.WorkItemId == workItemId));
    }

    public Task<bool> TryUpdateMatchAsync(SignalTerritoryMatch match, SignalMatchStatus expectedStatus, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var i = _matches.FindIndex(m => m.Id == match.Id);
            if (i < 0 || _matches[i].Status != expectedStatus) return Task.FromResult(false);
            _matches[i] = match;
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesInReviewAsync((DateTime CreatedAtUtc, Guid Id)? after, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<SignalTerritoryMatch>>(_matches
                .Where(m => m.Status == SignalMatchStatus.InReview)
                .Where(m => after is null || m.CreatedAtUtc > after.Value.CreatedAtUtc
                    || (m.CreatedAtUtc == after.Value.CreatedAtUtc && m.Id.CompareTo(after.Value.Id) > 0))
                .OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id).Take(Math.Max(0, limit)).ToList());
    }

    public Task<SignalTerritoryMatch?> GetMatchByPairAsync(Guid signalId, Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_matches.FirstOrDefault(m => m.SignalId == signalId && m.TerritoryId == territoryId));
    }

    public Task<IReadOnlyList<ExternalSignal>> ListUnassessedSignalsAsync(DateTime receivedAfterUtc, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<ExternalSignal>>(_signals
                .Where(s => !_assessed.Contains(s.Id) && s.ReceivedAtUtc > receivedAfterUtc)
                .OrderBy(s => s.ReceivedAtUtc).Take(Math.Max(0, limit)).ToList());
    }

    public Task MarkSignalAssessedAsync(Guid signalId, DateTime assessedAtUtc, CancellationToken cancellationToken)
    {
        lock (_lock) _assessed.Add(signalId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByTerritoryAsync(Guid territoryId, IReadOnlyCollection<SignalMatchStatus> statuses, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<SignalTerritoryMatch>>(_matches
                .Where(m => m.TerritoryId == territoryId && statuses.Contains(m.Status))
                .OrderByDescending(m => m.DecidedAtUtc ?? m.CreatedAtUtc).Take(Math.Max(0, limit)).ToList());
    }

    public Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByStatusAsync(IReadOnlyCollection<SignalMatchStatus> statuses, DateTime? validUntilAtOrBefore, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<SignalTerritoryMatch>>(_matches
                .Where(m => statuses.Contains(m.Status)
                    && (validUntilAtOrBefore is null || m.ValidUntilUtc is null || m.ValidUntilUtc <= validUntilAtOrBefore))
                .OrderBy(m => m.ValidUntilUtc ?? DateTime.MinValue).ThenBy(m => m.CreatedAtUtc)
                .Take(Math.Max(0, limit)).ToList());
    }

    public Task<SignalTerritoryMatch?> GetMatchByPostAsync(Guid postId, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_matches.FirstOrDefault(m => m.PublishedPostId == postId));
    }

    public Task AddAlertUpdateAsync(AlertUpdate update, CancellationToken cancellationToken)
    {
        lock (_lock) _updates.Add(update);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AlertUpdate>> ListAlertUpdatesAsync(Guid matchId, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<AlertUpdate>>(_updates.Where(u => u.MatchId == matchId).OrderBy(u => u.CreatedAtUtc).ToList());
    }

    public Task<TerritoryIntelligencePolicy?> GetPolicyAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_policies.TryGetValue(territoryId, out var p) ? p : null);
    }

    public Task<bool> TryReplacePolicyAsync(TerritoryIntelligencePolicy policy, IntelligencePolicyChange change, DateTime? expectedUpdatedAtUtc, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var current = _policies.TryGetValue(policy.TerritoryId, out var p) ? p.UpdatedAtUtc : null;
            if (current != expectedUpdatedAtUtc) return Task.FromResult(false);
            _policies[policy.TerritoryId] = policy;
            _policyChanges.Add(change);
        }

        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<IntelligencePolicyChange>> ListPolicyChangesAsync(Guid territoryId, int limit, CancellationToken cancellationToken)
    {
        lock (_lock)
            return Task.FromResult<IReadOnlyList<IntelligencePolicyChange>>(_policyChanges
                .Where(c => c.TerritoryId == territoryId).OrderByDescending(c => c.ChangedAtUtc).Take(Math.Max(0, limit)).ToList());
    }

    public Task RecordProviderRunAsync(ProviderRun run, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            // Uma busca mais antiga (outra instância) não apaga o resumo de uma mais nova.
            if (!_runs.TryGetValue(run.ProviderKey, out var stored) || stored.RanAtUtc <= run.RanAtUtc)
                _runs[run.ProviderKey] = run;
        }

        return Task.CompletedTask;
    }

    public Task<ProviderRun?> GetProviderRunAsync(string providerKey, CancellationToken cancellationToken)
    {
        lock (_lock) return Task.FromResult(_runs.TryGetValue(providerKey, out var r) ? r : null);
    }
}
