using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;
using System.Text.Json;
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
        return await ReadSignalsAsync(command, cancellationToken);
    }

    public async Task<ExternalSignal?> GetSignalAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"""SELECT {SignalColumns} FROM external_signals WHERE "Id" = @id;""", connection);
        command.Parameters.AddWithValue("id", id);
        return (await ReadSignalsAsync(command, cancellationToken)).FirstOrDefault();
    }

    private static async Task<IReadOnlyList<ExternalSignal>> ReadSignalsAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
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

    public async Task<TerritoryIntelligencePolicy?> GetPolicyAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "EnabledCategories", "ReviewThreshold", "ReviewSlaMinutes", "MinNotifySeverity", "AutoPublishCategories", "UpdatedAtUtc", "UpdatedByUserId"
            FROM territory_intelligence_policies WHERE "TerritoryId" = @territory;
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new TerritoryIntelligencePolicy(territoryId,
            reader.GetFieldValue<string[]>(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetString(3),
            reader.GetFieldValue<string[]>(4), DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc), reader.GetGuid(6));
    }

    public async Task<bool> TryReplacePolicyAsync(TerritoryIntelligencePolicy policy, IntelligencePolicyChange change, DateTime? expectedUpdatedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);
        // Sem política ainda: só insere se ninguém inseriu antes. Com política: só troca a que foi lida.
        var sql = expectedUpdatedAtUtc is null
            ? """
              INSERT INTO territory_intelligence_policies ("TerritoryId", "EnabledCategories", "ReviewThreshold", "ReviewSlaMinutes",
                  "MinNotifySeverity", "AutoPublishCategories", "UpdatedAtUtc", "UpdatedByUserId")
              VALUES (@territory, @enabled, @threshold, @sla, @severity, @auto, @at, @by)
              ON CONFLICT ("TerritoryId") DO NOTHING;
              """
            : """
              UPDATE territory_intelligence_policies SET "EnabledCategories" = @enabled, "ReviewThreshold" = @threshold,
                  "ReviewSlaMinutes" = @sla, "MinNotifySeverity" = @severity, "AutoPublishCategories" = @auto,
                  "UpdatedAtUtc" = @at, "UpdatedByUserId" = @by
              WHERE "TerritoryId" = @territory AND "UpdatedAtUtc" = @expected;
              """;
        await using (var command = new NpgsqlCommand(sql, connection, tx))
        {
            if (expectedUpdatedAtUtc is { } expected)
                command.Parameters.Add(new NpgsqlParameter("expected", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = expected });
            command.Parameters.AddWithValue("territory", policy.TerritoryId);
            command.Parameters.AddWithValue("enabled", policy.EnabledCategories.ToArray());
            command.Parameters.AddWithValue("threshold", policy.ReviewThreshold);
            command.Parameters.AddWithValue("sla", policy.ReviewSlaMinutes);
            command.Parameters.AddWithValue("severity", policy.MinNotifySeverity);
            command.Parameters.AddWithValue("auto", policy.AutoPublishCategories.ToArray());
            command.Parameters.AddWithValue("at", policy.UpdatedAtUtc ?? change.ChangedAtUtc);
            command.Parameters.AddWithValue("by", policy.UpdatedByUserId ?? change.ChangedByUserId);
            if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                await tx.RollbackAsync(cancellationToken);
                return false;
            }
        }

        await using (var command = new NpgsqlCommand(
            """
            INSERT INTO territory_intelligence_policy_changes ("Id", "TerritoryId", "ChangedByUserId", "ChangedAtUtc", "BeforeJson", "AfterJson")
            VALUES (@id, @territory, @by, @at, @before, @after);
            """, connection, tx))
        {
            command.Parameters.AddWithValue("id", change.Id);
            command.Parameters.AddWithValue("territory", change.TerritoryId);
            command.Parameters.AddWithValue("by", change.ChangedByUserId);
            command.Parameters.AddWithValue("at", change.ChangedAtUtc);
            command.Parameters.AddWithValue("before", change.BeforeJson);
            command.Parameters.AddWithValue("after", change.AfterJson);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<IntelligencePolicyChange>> ListPolicyChangesAsync(Guid territoryId, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "ChangedByUserId", "ChangedAtUtc", "BeforeJson", "AfterJson" FROM territory_intelligence_policy_changes
            WHERE "TerritoryId" = @territory ORDER BY "ChangedAtUtc" DESC LIMIT @limit;
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new List<IntelligencePolicyChange>();
        while (await reader.ReadAsync(cancellationToken))
            result.Add(new IntelligencePolicyChange(reader.GetGuid(0), territoryId, reader.GetGuid(1),
                DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc), reader.GetString(3), reader.GetString(4)));
        return result;
    }

    public async Task RecordProviderRunAsync(ProviderRun run, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO signal_provider_runs ("ProviderKey", "RanAtUtc", "Fetched", "Stored", "Duplicates", "Rejected", "ContractDrift", "DriftDetail")
            VALUES (@provider, @at, @fetched, @stored, @duplicates, @rejected, @drift, @detail)
            ON CONFLICT ("ProviderKey") DO UPDATE SET "RanAtUtc" = EXCLUDED."RanAtUtc", "Fetched" = EXCLUDED."Fetched",
                "Stored" = EXCLUDED."Stored", "Duplicates" = EXCLUDED."Duplicates", "Rejected" = EXCLUDED."Rejected",
                "ContractDrift" = EXCLUDED."ContractDrift", "DriftDetail" = EXCLUDED."DriftDetail"
            WHERE signal_provider_runs."RanAtUtc" <= EXCLUDED."RanAtUtc";
            """, connection);
        command.Parameters.AddWithValue("provider", run.ProviderKey.ToLowerInvariant());
        command.Parameters.AddWithValue("at", run.RanAtUtc);
        command.Parameters.AddWithValue("fetched", run.Fetched);
        command.Parameters.AddWithValue("stored", run.Stored);
        command.Parameters.AddWithValue("duplicates", run.Duplicates);
        command.Parameters.AddWithValue("rejected", run.Rejected);
        command.Parameters.AddWithValue("drift", run.ContractDrift);
        command.Parameters.AddWithValue("detail", (object?)Clip(run.DriftDetail, 500) ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<ProviderRun?> GetProviderRunAsync(string providerKey, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "RanAtUtc", "Fetched", "Stored", "Duplicates", "Rejected", "ContractDrift", "DriftDetail"
            FROM signal_provider_runs WHERE "ProviderKey" = @provider;
            """, connection);
        command.Parameters.AddWithValue("provider", providerKey.ToLowerInvariant());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new ProviderRun(providerKey, DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc), reader.GetInt32(1),
            reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetBoolean(5), reader.IsDBNull(6) ? null : reader.GetString(6));
    }

    private const string MatchColumns =
        """
        "Id", "SignalId", "TerritoryId", "Score", "ScorePartsJson", "Status", "WorkItemId", "CreatedAtUtc",
        "DecidedByUserId", "DecidedAtUtc", "Justification", "AdjustedTitle", "AdjustedSummary", "AdjustedSeverity",
        "PolicySnapshotJson", "SlaAlertedAtUtc", "PublishedPostId", "ValidUntilUtc"
        """;

    public async Task<bool> TryAddMatchAsync(SignalTerritoryMatch m, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO signal_territory_matches ({MatchColumns})
            VALUES (@id, @signal, @territory, @score, @parts, @status, @workItem, @created, @decidedBy, @decidedAt,
                    @why, @title, @summary, @severity, @policy, @sla, @post, @validUntil)
            ON CONFLICT ("SignalId", "TerritoryId") DO NOTHING;
            """, connection);
        AddMatchParameters(command, m);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public Task<SignalTerritoryMatch?> GetMatchAsync(Guid id, CancellationToken cancellationToken) =>
        ReadMatchAsync("\"Id\" = @key", id, cancellationToken);

    public Task<SignalTerritoryMatch?> GetMatchByWorkItemAsync(Guid workItemId, CancellationToken cancellationToken) =>
        ReadMatchAsync("\"WorkItemId\" = @key", workItemId, cancellationToken);

    public async Task<bool> TryUpdateMatchAsync(SignalTerritoryMatch m, SignalMatchStatus expectedStatus, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        // Só grava se ninguém mudou a situação antes (duas decisões ao mesmo tempo: a segunda não grava).
        await using var command = new NpgsqlCommand(
            """
            UPDATE signal_territory_matches SET "Score" = @score, "ScorePartsJson" = @parts, "Status" = @status,
                "WorkItemId" = @workItem, "DecidedByUserId" = @decidedBy, "DecidedAtUtc" = @decidedAt,
                "Justification" = @why, "AdjustedTitle" = @title, "AdjustedSummary" = @summary,
                "AdjustedSeverity" = @severity, "PolicySnapshotJson" = @policy, "SlaAlertedAtUtc" = @sla,
                "PublishedPostId" = @post, "ValidUntilUtc" = @validUntil
            WHERE "Id" = @id AND "Status" = @expected;
            """, connection);
        AddMatchParameters(command, m);
        command.Parameters.AddWithValue("expected", expectedStatus.ToString());
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesInReviewAsync((DateTime CreatedAtUtc, Guid Id)? after, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {MatchColumns} FROM signal_territory_matches
            WHERE "Status" = 'InReview' AND (@hasAfter = false OR ("CreatedAtUtc", "Id") > (@afterAt, @afterId))
            ORDER BY "CreatedAtUtc", "Id" LIMIT @limit;
            """, connection);
        command.Parameters.AddWithValue("hasAfter", after.HasValue);
        command.Parameters.Add(new NpgsqlParameter("afterAt", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = after?.CreatedAtUtc ?? DateTime.UnixEpoch });
        command.Parameters.AddWithValue("afterId", after?.Id ?? Guid.Empty);
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        return await ReadMatchesAsync(command, cancellationToken);
    }

    public async Task<SignalTerritoryMatch?> GetMatchByPairAsync(Guid signalId, Guid territoryId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""SELECT {MatchColumns} FROM signal_territory_matches WHERE "SignalId" = @signal AND "TerritoryId" = @territory;""", connection);
        command.Parameters.AddWithValue("signal", signalId);
        command.Parameters.AddWithValue("territory", territoryId);
        return (await ReadMatchesAsync(command, cancellationToken)).FirstOrDefault();
    }

    public async Task<IReadOnlyList<ExternalSignal>> ListUnassessedSignalsAsync(DateTime receivedAfterUtc, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {SignalColumns} FROM external_signals
            WHERE "AssessedAtUtc" IS NULL AND "ReceivedAtUtc" > @after
            ORDER BY "ReceivedAtUtc" LIMIT @limit;
            """, connection);
        command.Parameters.Add(new NpgsqlParameter("after", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = receivedAfterUtc });
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        return await ReadSignalsAsync(command, cancellationToken);
    }

    public async Task MarkSignalAssessedAsync(Guid signalId, DateTime assessedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """UPDATE external_signals SET "AssessedAtUtc" = @at WHERE "Id" = @id;""", connection);
        command.Parameters.AddWithValue("id", signalId);
        command.Parameters.Add(new NpgsqlParameter("at", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = assessedAtUtc });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByTerritoryAsync(Guid territoryId, IReadOnlyCollection<SignalMatchStatus> statuses, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {MatchColumns} FROM signal_territory_matches
            WHERE "TerritoryId" = @territory AND "Status" = ANY(@statuses)
            ORDER BY COALESCE("DecidedAtUtc", "CreatedAtUtc") DESC LIMIT @limit;
            """, connection);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("statuses", statuses.Select(x => x.ToString()).ToArray());
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        return await ReadMatchesAsync(command, cancellationToken);
    }

    public async Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByStatusAsync(IReadOnlyCollection<SignalMatchStatus> statuses, DateTime? validUntilAtOrBefore, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {MatchColumns} FROM signal_territory_matches
            WHERE "Status" = ANY(@statuses)
              AND (@before::timestamptz IS NULL OR "ValidUntilUtc" IS NULL OR "ValidUntilUtc" <= @before::timestamptz)
            ORDER BY "ValidUntilUtc" NULLS FIRST, "CreatedAtUtc" LIMIT @limit;
            """, connection);
        command.Parameters.AddWithValue("statuses", statuses.Select(x => x.ToString()).ToArray());
        command.Parameters.Add(new NpgsqlParameter("before", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = (object?)validUntilAtOrBefore ?? DBNull.Value });
        command.Parameters.AddWithValue("limit", Math.Max(0, limit));
        return await ReadMatchesAsync(command, cancellationToken);
    }

    public Task<SignalTerritoryMatch?> GetMatchByPostAsync(Guid postId, CancellationToken cancellationToken) =>
        ReadMatchAsync("\"PublishedPostId\" = @key", postId, cancellationToken);

    public async Task AddAlertUpdateAsync(AlertUpdate u, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO alert_updates ("Id", "MatchId", "TerritoryId", "Kind", "Text", "AuthorUserId", "CreatedAtUtc")
            VALUES (@id, @match, @territory, @kind, @text, @author, @created);
            """, connection);
        command.Parameters.AddWithValue("id", u.Id);
        command.Parameters.AddWithValue("match", u.MatchId);
        command.Parameters.AddWithValue("territory", u.TerritoryId);
        command.Parameters.AddWithValue("kind", u.Kind.ToString());
        command.Parameters.AddWithValue("text", u.Text);
        command.Parameters.AddWithValue("author", u.AuthorUserId);
        command.Parameters.AddWithValue("created", u.CreatedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AlertUpdate>> ListAlertUpdatesAsync(Guid matchId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "MatchId", "TerritoryId", "Kind", "Text", "AuthorUserId", "CreatedAtUtc"
            FROM alert_updates WHERE "MatchId" = @match ORDER BY "CreatedAtUtc";
            """, connection);
        command.Parameters.AddWithValue("match", matchId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var list = new List<AlertUpdate>();
        while (await reader.ReadAsync(cancellationToken))
            list.Add(new AlertUpdate(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2),
                Enum.Parse<AlertUpdateKind>(reader.GetString(3)), reader.GetString(4), reader.GetGuid(5),
                DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc)));
        return list;
    }

    private async Task<SignalTerritoryMatch?> ReadMatchAsync(string where, Guid key, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"SELECT {MatchColumns} FROM signal_territory_matches WHERE {where};", connection);
        command.Parameters.AddWithValue("key", key);
        return (await ReadMatchesAsync(command, cancellationToken)).FirstOrDefault();
    }

    private static void AddMatchParameters(NpgsqlCommand command, SignalTerritoryMatch m)
    {
        command.Parameters.AddWithValue("id", m.Id);
        command.Parameters.AddWithValue("signal", m.SignalId);
        command.Parameters.AddWithValue("territory", m.TerritoryId);
        command.Parameters.AddWithValue("score", m.Score);
        command.Parameters.AddWithValue("parts", JsonSerializer.Serialize(m.ScoreParts));
        command.Parameters.AddWithValue("status", m.Status.ToString());
        command.Parameters.AddWithValue("workItem", (object?)m.WorkItemId ?? DBNull.Value);
        command.Parameters.AddWithValue("created", m.CreatedAtUtc);
        command.Parameters.AddWithValue("decidedBy", (object?)m.DecidedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("decidedAt", (object?)m.DecidedAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("why", (object?)m.Justification ?? DBNull.Value);
        command.Parameters.AddWithValue("title", (object?)m.AdjustedTitle ?? DBNull.Value);
        command.Parameters.AddWithValue("summary", (object?)m.AdjustedSummary ?? DBNull.Value);
        command.Parameters.AddWithValue("severity", (object?)m.AdjustedSeverity ?? DBNull.Value);
        command.Parameters.AddWithValue("policy", (object?)m.PolicySnapshotJson ?? DBNull.Value);
        command.Parameters.AddWithValue("sla", (object?)m.SlaAlertedAtUtc ?? DBNull.Value);
        command.Parameters.AddWithValue("post", (object?)m.PublishedPostId ?? DBNull.Value);
        command.Parameters.AddWithValue("validUntil", (object?)m.ValidUntilUtc ?? DBNull.Value);
    }

    private static async Task<IReadOnlyList<SignalTerritoryMatch>> ReadMatchesAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var list = new List<SignalTerritoryMatch>();
        while (await reader.ReadAsync(cancellationToken))
        {
            string? Text(int i) => reader.IsDBNull(i) ? null : reader.GetString(i);
            Guid? Id(int i) => reader.IsDBNull(i) ? null : reader.GetGuid(i);
            DateTime? When(int i) => reader.IsDBNull(i) ? null : DateTime.SpecifyKind(reader.GetDateTime(i), DateTimeKind.Utc);
            list.Add(new SignalTerritoryMatch(
                reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetInt32(3),
                JsonSerializer.Deserialize<List<ScorePart>>(reader.GetString(4)) ?? new List<ScorePart>(),
                Enum.Parse<SignalMatchStatus>(reader.GetString(5)),
                Id(6), DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc),
                Id(8), When(9), Text(10), Text(11), Text(12), Text(13), Text(14), When(15), Id(16), When(17)));
        }

        return list;
    }

    private static string? Clip(string? v, int max) => v is null ? null : v.Length <= max ? v : v[..max];

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
