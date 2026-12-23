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
}
