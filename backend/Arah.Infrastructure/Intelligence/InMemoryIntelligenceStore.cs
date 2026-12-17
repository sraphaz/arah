using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;

namespace Arah.Infrastructure.Intelligence;

/// <summary>Inteligência territorial em memória (testes e ambiente sem Postgres).</summary>
public sealed class InMemoryIntelligenceStore : IIntelligenceStore
{
    private readonly object _lock = new();
    private readonly List<ExternalSignal> _signals = new();
    private readonly Dictionary<(string, DateOnly), int> _quota = new();
    private readonly Dictionary<string, ProviderHealth> _health = new(StringComparer.OrdinalIgnoreCase);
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
}
