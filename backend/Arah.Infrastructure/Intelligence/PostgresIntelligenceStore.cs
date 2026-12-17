using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;
using Npgsql;

namespace Arah.Infrastructure.Intelligence;

/// <summary>
/// Inteligência territorial no Postgres (tabelas da migração AddIntelligenceFoundation). Lida só por
/// SQL; o modelo do EF não muda. Cota e desligamento de emergência ficam no banco, então valem para
/// todas as instâncias da API.
/// </summary>
public sealed class PostgresIntelligenceStore : IIntelligenceStore
{
    private const string EmergencyOffKey = "emergency_off";

    private const string SignalColumns =
        """
        "Id", "ProviderKey", "ExternalId", "ContentHash", "Category", "Hazard", "Severity", "Title", "Summary",
        "SourceName", "SourceUrl", "Attribution", "Confidence", "West", "South", "East", "North", "GeometryJson",
        "PlaceHints", "PublishedAtUtc", "StartsAtUtc", "ExpiresAtUtc", "ReceivedAtUtc"
        """;

    private readonly string _connectionString;

    public PostgresIntelligenceStore(string connectionString) => _connectionString = connectionString;

    public async Task<bool> TryAddSignalAsync(ExternalSignal s, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        // Repetido (mesmo provedor e id, ou mesmo hash) é ignorado pelas chaves únicas.
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO external_signals ({SignalColumns})
            VALUES (@id, @provider, @externalId, @hash, @category, @hazard, @severity, @title, @summary,
                    @sourceName, @sourceUrl, @attribution, @confidence, @west, @south, @east, @north, @geometry,
                    @hints, @published, @starts, @expires, @received)
            ON CONFLICT DO NOTHING;
            """, connection);
        command.Parameters.AddWithValue("id", s.Id);
        command.Parameters.AddWithValue("provider", s.ProviderKey);
        command.Parameters.AddWithValue("externalId", s.ExternalId);
        command.Parameters.AddWithValue("hash", s.ContentHash);
        command.Parameters.AddWithValue("category", s.Category);
        command.Parameters.AddWithValue("hazard", (object?)s.Hazard ?? DBNull.Value);
        command.Parameters.AddWithValue("severity", s.Severity);
        command.Parameters.AddWithValue("title", s.Title);
        command.Parameters.AddWithValue("summary", (object?)s.Summary ?? DBNull.Value);
        command.Parameters.AddWithValue("sourceName", (object?)s.SourceName ?? DBNull.Value);
        command.Parameters.AddWithValue("sourceUrl", (object?)s.SourceUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("attribution", s.Attribution);
        command.Parameters.AddWithValue("confidence", (object?)s.Confidence ?? DBNull.Value);
        command.Parameters.AddWithValue("west", s.Area.West);
        command.Parameters.AddWithValue("south", s.Area.South);
        command.Parameters.AddWithValue("east", s.Area.East);
        command.Parameters.AddWithValue("north", s.Area.North);
        command.Parameters.AddWithValue("geometry", (object?)s.GeometryJson ?? DBNull.Value);
        command.Parameters.AddWithValue("hints", s.PlaceHints.ToArray());
        command.Parameters.AddWithValue("published", (object?)s.PublishedAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("starts", (object?)s.StartsAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("expires", (object?)s.ExpiresAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("received", s.ReceivedAtUtc);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<IReadOnlyList<ExternalSignal>> ListSignalsAsync(int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""SELECT {SignalColumns} FROM external_signals ORDER BY "ReceivedAtUtc" DESC LIMIT @limit;""", connection);
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var list = new List<ExternalSignal>();
        while (await reader.ReadAsync(cancellationToken))
        {
            string? Text(int i) => reader.IsDBNull(i) ? null : reader.GetString(i);
            DateTime? When(int i) => reader.IsDBNull(i) ? null : DateTime.SpecifyKind(reader.GetDateTime(i), DateTimeKind.Utc);
            list.Add(new ExternalSignal(
                reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                Text(5), reader.GetString(6), reader.GetString(7), Text(8), Text(9), Text(10), reader.GetString(11),
                reader.IsDBNull(12) ? null : reader.GetDouble(12),
                new GeoBoundingBox(reader.GetDouble(13), reader.GetDouble(14), reader.GetDouble(15), reader.GetDouble(16)),
                Text(17),
                reader.IsDBNull(18) ? Array.Empty<string>() : reader.GetFieldValue<string[]>(18),
                When(19), When(20), When(21),
                DateTime.SpecifyKind(reader.GetDateTime(22), DateTimeKind.Utc)));
        }

        return list;
    }

    public async Task<int> GetQuotaUsageAsync(string providerKey, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "Calls" FROM provider_quota_ledger WHERE "ProviderKey" = @provider AND "Day" = @day;""", connection);
        command.Parameters.AddWithValue("provider", providerKey.ToLowerInvariant());
        command.Parameters.AddWithValue("day", day);
        return await command.ExecuteScalarAsync(cancellationToken) is int calls ? calls : 0;
    }

    public async Task<(bool Reserved, int Used)> TryReserveQuotaAsync(string providerKey, DateOnly day, int calls, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        // Confere o teto e soma numa instrução só: o UPDATE do conflito só acontece se couber (e a linha
        // nova só entra se couber), então instâncias concorrentes nunca passam do teto.
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO provider_quota_ledger ("ProviderKey", "Day", "Calls", "UpdatedAtUtc")
            SELECT @provider, @day, @calls, now() WHERE @calls <= @limit
            ON CONFLICT ("ProviderKey", "Day")
            DO UPDATE SET "Calls" = provider_quota_ledger."Calls" + EXCLUDED."Calls", "UpdatedAtUtc" = now()
                WHERE provider_quota_ledger."Calls" + EXCLUDED."Calls" <= @limit
            RETURNING "Calls";
            """, connection);
        command.Parameters.AddWithValue("provider", providerKey.ToLowerInvariant());
        command.Parameters.AddWithValue("day", day);
        command.Parameters.AddWithValue("calls", calls);
        command.Parameters.AddWithValue("limit", limit);
        if (await command.ExecuteScalarAsync(cancellationToken) is int used)
            return (true, used);
        return (false, await GetQuotaUsageAsync(providerKey, day, cancellationToken));
    }

    public async Task<bool> IsEmergencyOffAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "BoolValue" FROM intelligence_policies WHERE "Key" = @key;""", connection);
        command.Parameters.AddWithValue("key", EmergencyOffKey);
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    public async Task SetEmergencyOffAsync(bool off, Guid? changedByUserId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO intelligence_policies ("Key", "BoolValue", "UpdatedAtUtc", "UpdatedByUserId")
            VALUES (@key, @value, now(), @user)
            ON CONFLICT ("Key") DO UPDATE SET "BoolValue" = EXCLUDED."BoolValue",
                "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc", "UpdatedByUserId" = EXCLUDED."UpdatedByUserId";
            """, connection);
        command.Parameters.AddWithValue("key", EmergencyOffKey);
        command.Parameters.AddWithValue("value", off);
        command.Parameters.AddWithValue("user", (object?)changedByUserId ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RecordProviderHealthAsync(string providerKey, ProviderHealth health, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO signal_providers ("ProviderKey", "LastHealthStatus", "LastHealthDetail", "LastCheckedAtUtc")
            VALUES (@provider, @status, @detail, @checked)
            ON CONFLICT ("ProviderKey") DO UPDATE SET "LastHealthStatus" = EXCLUDED."LastHealthStatus",
                "LastHealthDetail" = EXCLUDED."LastHealthDetail", "LastCheckedAtUtc" = EXCLUDED."LastCheckedAtUtc";
            """, connection);
        command.Parameters.AddWithValue("provider", providerKey.ToLowerInvariant());
        command.Parameters.AddWithValue("status", health.Status.ToString());
        command.Parameters.AddWithValue("detail", (object?)Clip(health.Detail, 500) ?? DBNull.Value);
        command.Parameters.AddWithValue("checked", health.CheckedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, ProviderHealth>> ListProviderHealthAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "ProviderKey", "LastHealthStatus", "LastHealthDetail", "LastCheckedAtUtc" FROM signal_providers;""", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new Dictionary<string, ProviderHealth>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync(cancellationToken))
        {
            var status = Enum.TryParse<ProviderHealthStatus>(reader.GetString(1), out var s) ? s : ProviderHealthStatus.Unhealthy;
            result[reader.GetString(0)] = new ProviderHealth(status, reader.IsDBNull(2) ? null : reader.GetString(2),
                DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc));
        }

        return result;
    }

    private static string? Clip(string? v, int max) => v is null ? null : v.Length <= max ? v : v[..max];

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
