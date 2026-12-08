using Arah.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Tentativas de login em memória (desenvolvimento e testes; com Postgres ficam no banco).</summary>
public sealed class LoginAttemptMemory : ILoginAttemptStore
{
    private readonly Dictionary<string, (int Count, DateTime WindowStartUtc)> _attempts = new(StringComparer.Ordinal);

    public Task<int> RegisterAttemptAsync(string key, DateTime nowUtc, TimeSpan window, CancellationToken cancellationToken)
    {
        lock (_attempts)
        {
            var count = _attempts.TryGetValue(key, out var current) && nowUtc - current.WindowStartUtc < window
                ? (current.Count + 1, current.WindowStartUtc)
                : (1, nowUtc);
            _attempts[key] = count;
            return Task.FromResult(count.Item1);
        }
    }

    public Task ResetAsync(string key, CancellationToken cancellationToken)
    {
        lock (_attempts)
        {
            _attempts.Remove(key);
        }

        return Task.CompletedTask;
    }
}
