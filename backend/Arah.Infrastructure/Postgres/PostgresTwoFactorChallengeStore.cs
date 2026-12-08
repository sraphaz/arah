using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Desafios de 2FA no Postgres (tabela <c>two_factor_challenges</c>): valem em qualquer instância da API
/// e a contagem de tentativas é atômica.
/// </summary>
public sealed class PostgresTwoFactorChallengeStore : ITwoFactorChallengeStore
{
    private readonly string _connectionString;

    public PostgresTwoFactorChallengeStore(string connectionString) => _connectionString = connectionString;

    public async Task<string> CreateAsync(Guid userId, DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            DELETE FROM two_factor_challenges WHERE "ExpiresAtUtc" < now();
            INSERT INTO two_factor_challenges ("Id", "UserId", "ExpiresAtUtc", "FailedAttempts") VALUES (@id, @user, @expires, 0);
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("expires", expiresAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    public async Task<TwoFactorChallenge?> GetAsync(string challengeId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "UserId", "ExpiresAtUtc", "FailedAttempts" FROM two_factor_challenges WHERE "Id" = @id AND "ExpiresAtUtc" > now();""",
            connection);
        command.Parameters.AddWithValue("id", challengeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new TwoFactorChallenge(challengeId, reader.GetGuid(0), reader.GetDateTime(1), reader.GetInt32(2));
    }

    public async Task<int> RegisterFailureAsync(string challengeId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """UPDATE two_factor_challenges SET "FailedAttempts" = "FailedAttempts" + 1 WHERE "Id" = @id RETURNING "FailedAttempts";""",
            connection);
        command.Parameters.AddWithValue("id", challengeId);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is int attempts ? attempts : int.MaxValue;
    }

    public async Task DeleteAsync(string challengeId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""DELETE FROM two_factor_challenges WHERE "Id" = @id;""", connection);
        command.Parameters.AddWithValue("id", challengeId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
