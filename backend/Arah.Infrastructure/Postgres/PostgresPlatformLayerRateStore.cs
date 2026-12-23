using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Camada da plataforma com vigência (<c>platform_layer_rates</c>), por SQL.</summary>
public sealed class PostgresPlatformLayerRateStore : IPlatformLayerRateStore
{
    private readonly string _connectionString;

    public PostgresPlatformLayerRateStore(string connectionString) => _connectionString = connectionString;

    public async Task<IReadOnlyList<PlatformLayerRate>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "Id", "Percent", "EffectiveFromUtc", "CreatedAtUtc", "CreatedByUserId" FROM platform_layer_rates ORDER BY "EffectiveFromUtc";""",
            connection);
        var list = new List<PlatformLayerRate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new PlatformLayerRate(
                reader.GetGuid(0),
                reader.GetDecimal(1),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc)),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc)),
                reader.IsDBNull(4) ? null : reader.GetGuid(4)));
        }

        return list;
    }

    public async Task AddAsync(PlatformLayerRate rate, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO platform_layer_rates ("Id", "Percent", "EffectiveFromUtc", "CreatedAtUtc", "CreatedByUserId")
            VALUES (@id, @percent, @from, @created, @by);
            """,
            connection);
        command.Parameters.AddWithValue("id", rate.Id);
        command.Parameters.AddWithValue("percent", rate.Percent);
        command.Parameters.AddWithValue("from", rate.EffectiveFromUtc.UtcDateTime);
        command.Parameters.AddWithValue("created", rate.CreatedAtUtc.UtcDateTime);
        command.Parameters.AddWithValue("by", (object?)rate.CreatedByUserId ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> TryAddWhenNonePendingAsync(PlatformLayerRate rate, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        // Trava a tabela contra outras gravações até o fim da transação: a conferência e a gravação ficam atômicas.
        await using (var lockCommand = new NpgsqlCommand("LOCK TABLE platform_layer_rates IN SHARE ROW EXCLUSIVE MODE;", connection, transaction))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO platform_layer_rates ("Id", "Percent", "EffectiveFromUtc", "CreatedAtUtc", "CreatedByUserId")
            SELECT @id, @percent, @from, @created, @by
            WHERE NOT EXISTS (SELECT 1 FROM platform_layer_rates WHERE "EffectiveFromUtc" > @now);
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("id", rate.Id);
        command.Parameters.AddWithValue("percent", rate.Percent);
        command.Parameters.AddWithValue("from", rate.EffectiveFromUtc.UtcDateTime);
        command.Parameters.AddWithValue("created", rate.CreatedAtUtc.UtcDateTime);
        command.Parameters.AddWithValue("by", (object?)rate.CreatedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("now", nowUtc.UtcDateTime);
        var inserted = await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return inserted == 1;
    }
}
