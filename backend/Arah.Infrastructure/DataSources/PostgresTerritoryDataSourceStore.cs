using Arah.Application.Interfaces.DataSources;
using Arah.Domain.DataSources;
using Npgsql;

namespace Arah.Infrastructure.DataSources;

/// <summary>
/// Fontes de dados por território no Postgres (tabelas <c>territory_data_sources</c> e
/// <c>seeded_map_entity_links</c>, da migração AddTerritoryDataSources). Lidas só por SQL.
/// </summary>
public sealed class PostgresTerritoryDataSourceStore : ITerritoryDataSourceStore
{
    private const string SettingColumns =
        """
        "TerritoryId", "SourceCode", "Enabled", "RefreshMinutes", "LastRunAtUtc", "NextRunAtUtc",
        "LastStatus", "LastError", "LastItemCount", "ConsecutiveFailures", "UpdatedAtUtc", "UpdatedByUserId"
        """;

    private readonly string _connectionString;

    public PostgresTerritoryDataSourceStore(string connectionString) => _connectionString = connectionString;

    private static string Key(string code) => code.Trim().ToLowerInvariant();

    public async Task<IReadOnlyList<TerritoryDataSourceSetting>> ListSettingsAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""SELECT {SettingColumns} FROM territory_data_sources WHERE "TerritoryId" = @territory;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var list = new List<TerritoryDataSourceSetting>();
        while (await reader.ReadAsync(cancellationToken))
            list.Add(ReadSetting(reader));
        return list;
    }

    public async Task<TerritoryDataSourceSetting?> GetSettingAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""SELECT {SettingColumns} FROM territory_data_sources WHERE "TerritoryId" = @territory AND "SourceCode" = @code;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSetting(reader) : null;
    }

    public Task UpsertSettingAsync(TerritoryDataSourceSetting setting, CancellationToken cancellationToken) =>
        WriteAsync(setting,
            """
            "Enabled" = EXCLUDED."Enabled",
            "RefreshMinutes" = EXCLUDED."RefreshMinutes",
            "NextRunAtUtc" = EXCLUDED."NextRunAtUtc",
            "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc",
            "UpdatedByUserId" = EXCLUDED."UpdatedByUserId"
            """,
            cancellationToken);

    public Task RecordRunAsync(TerritoryDataSourceSetting run, CancellationToken cancellationToken) =>
        WriteAsync(run,
            """
            "LastRunAtUtc" = EXCLUDED."LastRunAtUtc",
            "NextRunAtUtc" = EXCLUDED."NextRunAtUtc",
            "LastStatus" = EXCLUDED."LastStatus",
            "LastError" = EXCLUDED."LastError",
            "LastItemCount" = EXCLUDED."LastItemCount",
            "ConsecutiveFailures" = EXCLUDED."ConsecutiveFailures",
            "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            """,
            cancellationToken);

    /// <summary>Insere a linha inteira; se já existe, atualiza só as colunas de <paramref name="updateSet"/>.</summary>
    private async Task WriteAsync(TerritoryDataSourceSetting setting, string updateSet, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO territory_data_sources ({SettingColumns})
            VALUES (@territory, @code, @enabled, @refresh, @lastRun, @nextRun, @status, @error, @count, @failures, @updatedAt, @updatedBy)
            ON CONFLICT ("TerritoryId", "SourceCode") DO UPDATE SET
            {updateSet};
            """, connection);
        command.Parameters.AddWithValue("territory", setting.TerritoryId);
        command.Parameters.AddWithValue("code", Key(setting.SourceCode));
        command.Parameters.AddWithValue("enabled", (object?)setting.Enabled ?? DBNull.Value);
        command.Parameters.AddWithValue("refresh", (object?)setting.RefreshMinutes ?? DBNull.Value);
        command.Parameters.AddWithValue("lastRun", (object?)setting.LastRunAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("nextRun", (object?)setting.NextRunAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("status", (object?)setting.LastStatus ?? DBNull.Value);
        command.Parameters.AddWithValue("error", (object?)setting.LastError ?? DBNull.Value);
        command.Parameters.AddWithValue("count", setting.LastItemCount);
        command.Parameters.AddWithValue("failures", setting.ConsecutiveFailures);
        command.Parameters.AddWithValue("updatedAt", setting.UpdatedAtUtc);
        command.Parameters.AddWithValue("updatedBy", (object?)setting.UpdatedByUserId ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> ListExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "ExternalId" FROM seeded_map_entity_links WHERE "TerritoryId" = @territory AND "SourceCode" = @code;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
            ids.Add(reader.GetString(0));
        return ids;
    }

    public async Task AddLinksAsync(IReadOnlyList<SeededMapEntityLink> links, CancellationToken cancellationToken)
    {
        if (links.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection);
        foreach (var link in links)
        {
            var command = new NpgsqlBatchCommand(
                """
                INSERT INTO seeded_map_entity_links ("TerritoryId", "SourceCode", "ExternalId", "MapEntityId", "CreatedAtUtc", "LastSeenAtUtc")
                VALUES ($1, $2, $3, $4, $5, $6)
                ON CONFLICT ("TerritoryId", "SourceCode", "ExternalId") DO NOTHING;
                """);
            command.Parameters.AddWithValue(link.TerritoryId);
            command.Parameters.AddWithValue(Key(link.SourceCode));
            command.Parameters.AddWithValue(link.ExternalId);
            command.Parameters.AddWithValue(link.MapEntityId);
            command.Parameters.AddWithValue(link.CreatedAtUtc);
            command.Parameters.AddWithValue(link.LastSeenAtUtc);
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task TouchLinksAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<string> externalIds, DateTime seenAtUtc, CancellationToken cancellationToken)
    {
        if (externalIds.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            UPDATE seeded_map_entity_links SET "LastSeenAtUtc" = @seen
            WHERE "TerritoryId" = @territory AND "SourceCode" = @code AND "ExternalId" = ANY(@ids);
            """, connection);
        command.Parameters.AddWithValue("seen", seenAtUtc);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        command.Parameters.AddWithValue("ids", externalIds.ToArray());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> ListMapEntityIdsAsync(Guid territoryId, IReadOnlyCollection<string> sourceCodes, CancellationToken cancellationToken)
    {
        if (sourceCodes.Count == 0)
            return new HashSet<Guid>();

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT DISTINCT "MapEntityId" FROM seeded_map_entity_links WHERE "TerritoryId" = @territory AND "SourceCode" = ANY(@codes);""",
            connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("codes", sourceCodes.Select(Key).ToArray());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new HashSet<Guid>();
        while (await reader.ReadAsync(cancellationToken))
            ids.Add(reader.GetGuid(0));
        return ids;
    }

    public async Task<IReadOnlySet<string>> ListAlertExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "ExternalId" FROM territory_source_alerts WHERE "TerritoryId" = @territory AND "SourceCode" = @code;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
            ids.Add(reader.GetString(0));
        return ids;
    }

    public async Task AddAlertsAsync(IReadOnlyList<TerritorySourceAlert> alerts, CancellationToken cancellationToken)
    {
        if (alerts.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection);
        foreach (var alert in alerts)
        {
            var command = new NpgsqlBatchCommand(
                """
                INSERT INTO territory_source_alerts ("TerritoryId", "SourceCode", "ExternalId", "PostId", "ExpiresAtUtc", "CreatedAtUtc", "Hidden", "Severity")
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
                ON CONFLICT ("TerritoryId", "SourceCode", "ExternalId") DO NOTHING;
                """);
            command.Parameters.AddWithValue(alert.TerritoryId);
            command.Parameters.AddWithValue(Key(alert.SourceCode));
            command.Parameters.AddWithValue(alert.ExternalId);
            command.Parameters.AddWithValue(alert.PostId);
            command.Parameters.AddWithValue(alert.ExpiresAtUtc);
            command.Parameters.AddWithValue(alert.CreatedAtUtc);
            command.Parameters.AddWithValue(alert.Hidden);
            command.Parameters.Add(new NpgsqlParameter { Value = (object?)alert.Severity ?? DBNull.Value, NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Varchar });
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ListVisibleAlertPostIdsAsync(Guid territoryId, string sourceCode, DateTime? expiredBeforeUtc, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "PostId" FROM territory_source_alerts
            WHERE "TerritoryId" = @territory AND "SourceCode" = @code AND NOT "Hidden"
            GROUP BY "PostId"
            HAVING @before::timestamptz IS NULL OR MAX("ExpiresAtUtc") <= @before::timestamptz;
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        command.Parameters.Add(new NpgsqlParameter("before", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = (object?)expiredBeforeUtc ?? DBNull.Value });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(cancellationToken))
            ids.Add(reader.GetGuid(0));
        return ids;
    }

    public async Task<IReadOnlyList<TerritorySourceAlert>> ListOpenAlertsAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "SourceCode", "ExternalId", "PostId", "ExpiresAtUtc", "CreatedAtUtc", "Severity" FROM territory_source_alerts
            WHERE "TerritoryId" = @territory AND NOT "Hidden" AND "ExpiresAtUtc" > @now;
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("now", nowUtc);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var alerts = new List<TerritorySourceAlert>();
        while (await reader.ReadAsync(cancellationToken))
        {
            alerts.Add(new TerritorySourceAlert(
                territoryId,
                reader.GetString(0),
                reader.GetString(1),
                reader.GetGuid(2),
                DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc),
                DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc),
                false,
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }

        return alerts;
    }

    public async Task MarkAlertPostsHiddenAsync(Guid territoryId, IReadOnlyCollection<Guid> postIds, CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """UPDATE territory_source_alerts SET "Hidden" = TRUE WHERE "TerritoryId" = @territory AND "PostId" = ANY(@posts);""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("posts", postIds.ToArray());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static TerritoryDataSourceSetting ReadSetting(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetString(1),
        reader.IsDBNull(2) ? (bool?)null : reader.GetBoolean(2),
        reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
        ReadUtc(reader, 4),
        ReadUtc(reader, 5),
        reader.IsDBNull(6) ? null : reader.GetString(6),
        reader.IsDBNull(7) ? null : reader.GetString(7),
        reader.GetInt32(8),
        reader.GetInt32(9),
        DateTime.SpecifyKind(reader.GetDateTime(10), DateTimeKind.Utc),
        reader.IsDBNull(11) ? (Guid?)null : reader.GetGuid(11));

    private static DateTime? ReadUtc(NpgsqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);

    public async Task<IReadOnlyDictionary<string, Guid>> ListLinksAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """SELECT "ExternalId", "MapEntityId" FROM seeded_map_entity_links WHERE "TerritoryId" = @territory AND "SourceCode" = @code;""", connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var links = new Dictionary<string, Guid>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
            links[reader.GetString(0)] = reader.GetGuid(1);
        return links;
    }

    public async Task UpsertPlaceDetailsAsync(IReadOnlyList<MapPlaceDetails> details, CancellationToken cancellationToken)
    {
        if (details.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection);
        foreach (var item in details)
        {
            var command = new NpgsqlBatchCommand(
                """
                INSERT INTO map_place_details ("MapEntityId", "TerritoryId", "SourceCode", "Description", "ImageUrl", "ImageCredit",
                    "Address", "Phone", "Website", "OpeningHours", "UpdatedAtUtc")
                VALUES (@entity, @territory, @code, @description, @image, @credit, @address, @phone, @website, @hours, @updated)
                ON CONFLICT ("MapEntityId") DO UPDATE SET
                    "SourceCode" = EXCLUDED."SourceCode", "Description" = EXCLUDED."Description", "ImageUrl" = EXCLUDED."ImageUrl",
                    "ImageCredit" = EXCLUDED."ImageCredit", "Address" = EXCLUDED."Address", "Phone" = EXCLUDED."Phone",
                    "Website" = EXCLUDED."Website", "OpeningHours" = EXCLUDED."OpeningHours", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc";
                """);
            command.Parameters.AddWithValue("entity", item.MapEntityId);
            command.Parameters.AddWithValue("territory", item.TerritoryId);
            command.Parameters.AddWithValue("code", Key(item.SourceCode));
            command.Parameters.AddWithValue("description", (object?)item.Description ?? DBNull.Value);
            command.Parameters.AddWithValue("image", (object?)item.ImageUrl ?? DBNull.Value);
            command.Parameters.AddWithValue("credit", (object?)item.ImageCredit ?? DBNull.Value);
            command.Parameters.AddWithValue("address", (object?)item.Address ?? DBNull.Value);
            command.Parameters.AddWithValue("phone", (object?)item.Phone ?? DBNull.Value);
            command.Parameters.AddWithValue("website", (object?)item.Website ?? DBNull.Value);
            command.Parameters.AddWithValue("hours", (object?)item.OpeningHours ?? DBNull.Value);
            command.Parameters.AddWithValue("updated", item.UpdatedAtUtc);
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeletePlaceDetailsAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<Guid> mapEntityIds, CancellationToken cancellationToken)
    {
        if (mapEntityIds.Count == 0)
            return;

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            DELETE FROM map_place_details
            WHERE "TerritoryId" = @territory AND "SourceCode" = @code AND "MapEntityId" = ANY(@ids);
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("code", Key(sourceCode));
        command.Parameters.AddWithValue("ids", mapEntityIds.ToArray());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<MapPlaceDetails?> GetPlaceDetailsAsync(Guid mapEntityId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "MapEntityId", "TerritoryId", "SourceCode", "Description", "ImageUrl", "ImageCredit",
                   "Address", "Phone", "Website", "OpeningHours", "UpdatedAtUtc"
            FROM map_place_details WHERE "MapEntityId" = @entity;
            """, connection);
        command.Parameters.AddWithValue("entity", mapEntityId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        string? Text(int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        return new MapPlaceDetails(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            Text(3),
            Text(4),
            Text(5),
            Text(6),
            Text(7),
            Text(8),
            Text(9),
            DateTime.SpecifyKind(reader.GetDateTime(10), DateTimeKind.Utc));
    }
}
