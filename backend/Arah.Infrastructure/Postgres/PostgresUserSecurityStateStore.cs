using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Estado de segurança da conta no Postgres (tabela <c>user_security_state</c>, uma linha por pessoa).</summary>
public sealed class PostgresUserSecurityStateStore : IUserSecurityStateStore
{
    private readonly string _connectionString;

    public PostgresUserSecurityStateStore(string connectionString) => _connectionString = connectionString;

    public async Task<UserSecurityState> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "EmailConfirmedAtUtc", "SessionsRevokedAtUtc" FROM user_security_state WHERE "UserId" = @user;""",
            connection);
        command.Parameters.AddWithValue("user", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return UserSecurityState.Empty;
        return new UserSecurityState(
            reader.IsDBNull(0) ? null : reader.GetDateTime(0),
            reader.IsDBNull(1) ? null : reader.GetDateTime(1));
    }

    public Task MarkEmailConfirmedAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            INSERT INTO user_security_state ("UserId", "EmailConfirmedAtUtc") VALUES (@user, @at)
            ON CONFLICT ("UserId") DO UPDATE SET "EmailConfirmedAtUtc" = COALESCE(user_security_state."EmailConfirmedAtUtc", EXCLUDED."EmailConfirmedAtUtc");
            """, userId, atUtc, cancellationToken);

    public Task RevokeSessionsAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            INSERT INTO user_security_state ("UserId", "SessionsRevokedAtUtc") VALUES (@user, @at)
            ON CONFLICT ("UserId") DO UPDATE SET "SessionsRevokedAtUtc" = EXCLUDED."SessionsRevokedAtUtc";
            """, userId, atUtc, cancellationToken);

    private async Task ExecuteAsync(string sql, Guid userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("at", DateTime.SpecifyKind(atUtc, DateTimeKind.Utc));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
