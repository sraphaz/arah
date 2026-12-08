namespace Arah.Application.Interfaces;

/// <summary>
/// Desafios de 2FA entre a senha e o código. Ficam fora da memória do processo (valem em qualquer
/// instância e sobrevivem a reinícios) e contam as tentativas erradas.
/// </summary>
public interface ITwoFactorChallengeStore
{
    /// <summary>Cria o desafio e devolve o id (aleatório, 128 bits).</summary>
    Task<string> CreateAsync(Guid userId, DateTime expiresAtUtc, CancellationToken cancellationToken);

    /// <summary>O desafio, se existe e não venceu.</summary>
    Task<TwoFactorChallenge?> GetAsync(string challengeId, CancellationToken cancellationToken);

    /// <summary>Soma uma tentativa errada e devolve o total.</summary>
    Task<int> RegisterFailureAsync(string challengeId, CancellationToken cancellationToken);

    Task DeleteAsync(string challengeId, CancellationToken cancellationToken);
}

public sealed record TwoFactorChallenge(string Id, Guid UserId, DateTime ExpiresAtUtc, int FailedAttempts);
