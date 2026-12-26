using Arah.Application.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace Arah.Infrastructure.Postgres;

/// <summary>Retratos mensais da Visão do território (<c>territory_insight_snapshots</c>), por SQL.</summary>
public sealed class PostgresTerritoryInsightSnapshotStore : ITerritoryInsightSnapshotStore
{
    private readonly string _connectionString;

    public PostgresTerritoryInsightSnapshotStore(string connectionString) => _connectionString = connectionString;

    public async Task SaveAsync(Guid territoryId, DateOnly month, IReadOnlyDictionary<string, int> values, CancellationToken cancellationToken)
    {
        if (values.Count == 0) return;
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO territory_insight_snapshots ("TerritoryId", "Month", "Key", "Value")
            SELECT @territory, @month, k, v FROM unnest(@keys, @values) AS t(k, v)
            ON CONFLICT ("TerritoryId", "Month", "Key") DO UPDATE SET "Value" = EXCLUDED."Value";
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("month", NpgsqlDbType.Date, month);
        command.Parameters.AddWithValue("keys", NpgsqlDbType.Array | NpgsqlDbType.Text, values.Keys.ToArray());
        command.Parameters.AddWithValue("values", NpgsqlDbType.Array | NpgsqlDbType.Integer, values.Values.ToArray());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<InsightSnapshot> GetAsync(Guid territoryId, DateOnly month, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        DateOnly? since;
        await using (var first = new NpgsqlCommand(
            """SELECT MIN("Month") FROM territory_insight_snapshots WHERE "TerritoryId" = @territory;""", connection))
        {
            first.Parameters.AddWithValue("territory", territoryId);
            await using var reader = await first.ExecuteReaderAsync(cancellationToken);
            since = await reader.ReadAsync(cancellationToken) && !reader.IsDBNull(0) ? reader.GetFieldValue<DateOnly>(0) : null;
        }

        var values = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand(
            """SELECT "Key", "Value" FROM territory_insight_snapshots WHERE "TerritoryId" = @territory AND "Month" = @month;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("month", NpgsqlDbType.Date, month);
        await using var rows = await command.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken)) values[rows.GetString(0)] = rows.GetInt32(1);
        return new InsightSnapshot(values, since);
    }
}
