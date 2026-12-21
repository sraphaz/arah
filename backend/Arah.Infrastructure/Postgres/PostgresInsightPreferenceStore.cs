using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Sugestões dispensadas (<c>insight_dismissals</c>) e regras desligadas (<c>territory_insight_rules</c>), por SQL.</summary>
public sealed class PostgresInsightPreferenceStore : IInsightPreferenceStore
{
    private readonly string _connectionString;

    public PostgresInsightPreferenceStore(string connectionString) => _connectionString = connectionString;

    public Task DismissAsync(Guid userId, Guid territoryId, string insightKey, DateTime atUtc, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            INSERT INTO insight_dismissals ("UserId", "TerritoryId", "Key", "CreatedAtUtc")
            VALUES (@user, @territory, @key, @at) ON CONFLICT DO NOTHING;
            """,
            p =>
            {
                p.AddWithValue("user", userId);
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("key", insightKey);
                p.AddWithValue("at", DateTime.SpecifyKind(atUtc, DateTimeKind.Utc));
            },
            cancellationToken);

    public Task<IReadOnlySet<string>> ListDismissedAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        StringsAsync(
            """SELECT "Key" FROM insight_dismissals WHERE "UserId" = @user AND "TerritoryId" = @territory;""",
            p =>
            {
                p.AddWithValue("user", userId);
                p.AddWithValue("territory", territoryId);
            },
            cancellationToken);

    public Task<IReadOnlySet<string>> ListDisabledRulesAsync(Guid territoryId, CancellationToken cancellationToken) =>
        StringsAsync(
            """SELECT "Rule" FROM territory_insight_rules WHERE "TerritoryId" = @territory AND NOT "Enabled";""",
            p => p.AddWithValue("territory", territoryId),
            cancellationToken);

    public Task SetRuleEnabledAsync(Guid territoryId, string rule, bool enabled, Guid byUserId, DateTime atUtc, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            INSERT INTO territory_insight_rules ("TerritoryId", "Rule", "Enabled", "UpdatedByUserId", "UpdatedAtUtc")
            VALUES (@territory, @rule, @enabled, @by, @at)
            ON CONFLICT ("TerritoryId", "Rule") DO UPDATE SET
                "Enabled" = EXCLUDED."Enabled", "UpdatedByUserId" = EXCLUDED."UpdatedByUserId", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc";
            """,
            p =>
            {
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("rule", rule);
                p.AddWithValue("enabled", enabled);
                p.AddWithValue("by", byUserId);
                p.AddWithValue("at", DateTime.SpecifyKind(atUtc, DateTimeKind.Utc));
            },
            cancellationToken);

    public Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        ExecuteAsync("""DELETE FROM insight_dismissals WHERE "UserId" = @user;""", p => p.AddWithValue("user", userId), cancellationToken);

    private async Task ExecuteAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<IReadOnlySet<string>> StringsAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        var set = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            set.Add(reader.GetString(0));
        }

        return set;
    }
}
