using System.Collections.Concurrent;
using Arah.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Desafios de 2FA em memória (desenvolvimento e testes; com Postgres ficam no banco). Seguro para acesso simultâneo.</summary>
public sealed class TwoFactorChallengeMemory : ITwoFactorChallengeStore
{
    private readonly ConcurrentDictionary<string, TwoFactorChallenge> _challenges = new();

    public Task<string> CreateAsync(Guid userId, DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        foreach (var expired in _challenges.Where(c => c.Value.ExpiresAtUtc <= now).Select(c => c.Key).ToList())
        {
            _challenges.TryRemove(expired, out _);
        }

        var id = Guid.NewGuid().ToString("N");
        _challenges[id] = new TwoFactorChallenge(id, userId, expiresAtUtc, 0);
        return Task.FromResult(id);
    }

    public Task<TwoFactorChallenge?> GetAsync(string challengeId, CancellationToken cancellationToken) =>
        Task.FromResult(_challenges.TryGetValue(challengeId, out var c) && c.ExpiresAtUtc > DateTime.UtcNow ? c : null);

    public Task<int> RegisterFailureAsync(string challengeId, CancellationToken cancellationToken)
    {
        var updated = _challenges.AddOrUpdate(
            challengeId,
            _ => new TwoFactorChallenge(challengeId, Guid.Empty, DateTime.MinValue, 1),
            (_, c) => c with { FailedAttempts = c.FailedAttempts + 1 });
        return Task.FromResult(updated.FailedAttempts);
    }

    public Task DeleteAsync(string challengeId, CancellationToken cancellationToken)
    {
        _challenges.TryRemove(challengeId, out _);
        return Task.CompletedTask;
    }
}
