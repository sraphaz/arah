using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Tentativas de login no Postgres (<c>login_attempts</c>): um upsert só conta e devolve o total.</summary>
public sealed class PostgresLoginAttemptStore : ILoginAttemptStore
{
    private readonly string _connectionString;

    public PostgresLoginAttemptStore(string connectionString) => _connectionString = connectionString;

    public async Task<int> RegisterAttemptAsync(string key, DateTime nowUtc, TimeSpan window, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO login_attempts ("Key", "Count", "WindowStartUtc") VALUES (@key, 1, @now)
            ON CONFLICT ("Key") DO UPDATE SET
                "Count" = CASE WHEN login_attempts."WindowStartUtc" <= @expired THEN 1 ELSE login_attempts."Count" + 1 END,
                "WindowStartUtc" = CASE WHEN login_attempts."WindowStartUtc" <= @expired THEN @now ELSE login_attempts."WindowStartUtc" END
            RETURNING "Count";
            """,
            connection);
        var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("now", now);
        command.Parameters.AddWithValue("expired", now - window);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task ResetAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""DELETE FROM login_attempts WHERE "Key" = @key;""", connection);
        command.Parameters.AddWithValue("key", key);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
