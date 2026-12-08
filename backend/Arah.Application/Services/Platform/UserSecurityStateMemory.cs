using System.Collections.Concurrent;
using Arah.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Estado de segurança da conta em memória (desenvolvimento e testes; com Postgres fica no banco).</summary>
public sealed class UserSecurityStateMemory : IUserSecurityStateStore
{
    private readonly ConcurrentDictionary<Guid, UserSecurityState> _states = new();

    public Task<UserSecurityState> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(_states.TryGetValue(userId, out var state) ? state : UserSecurityState.Empty);

    public Task MarkEmailConfirmedAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        _states.AddOrUpdate(userId, _ => new UserSecurityState(atUtc, null), (_, s) => s with { EmailConfirmedAtUtc = s.EmailConfirmedAtUtc ?? atUtc });
        return Task.CompletedTask;
    }

    public Task RevokeSessionsAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        _states.AddOrUpdate(userId, _ => new UserSecurityState(null, atUtc), (_, s) => s with { SessionsRevokedAtUtc = atUtc });
        return Task.CompletedTask;
    }
}
