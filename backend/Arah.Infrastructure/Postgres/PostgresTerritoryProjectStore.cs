using Arah.Application.Interfaces;
using Arah.Application.Services.Projects;
using Arah.Domain.Projects;
using Npgsql;
using NpgsqlTypes;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Projetos do território (<c>territory_projects</c>), por SQL: o agregado vai em <c>Document</c> (jsonb) e as
/// colunas de filtro ficam ao lado. Gravar exige a versão esperada (concorrência otimista).
/// </summary>
public sealed class PostgresTerritoryProjectStore : ITerritoryProjectStore
{
    private readonly string _connectionString;

    public PostgresTerritoryProjectStore(string connectionString) => _connectionString = connectionString;

    public async Task AddAsync(TerritoryProject project, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO territory_projects
                ("Id", "TerritoryId", "Status", "Category", "Visibility", "CreatedAtUtc", "UpdatedAtUtc", "Version", "ParticipantIds", "Document")
            VALUES (@id, @territory, @status, @category, @visibility, @created, @updated, @version, @participants, @document);
            """,
            connection);
        Bind(command.Parameters, project, project.Version);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<TerritoryProject?> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var list = await QueryAsync(
            """SELECT "Document"::text, "Version" FROM territory_projects WHERE "Id" = @id;""",
            p => p.AddWithValue("id", projectId),
            cancellationToken);
        return list.FirstOrDefault();
    }

    public async Task<bool> SaveAsync(TerritoryProject project, int expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            UPDATE territory_projects SET
                "Status" = @status, "Category" = @category, "Visibility" = @visibility, "UpdatedAtUtc" = @updated,
                "Version" = @version, "ParticipantIds" = @participants, "Document" = @document
            WHERE "Id" = @id AND "Version" = @expected;
            """,
            connection);
        var previous = project.Version;
        project.Version = expectedVersion + 1;
        Bind(command.Parameters, project, project.Version);
        command.Parameters.AddWithValue("expected", expectedVersion);
        var saved = await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        if (!saved)
        {
            project.Version = previous;
        }

        return saved;
    }

    public async Task<(IReadOnlyList<TerritoryProject> Items, int Total)> ListAsync(
        Guid territoryId, TerritoryProjectQuery query, CancellationToken cancellationToken)
    {
        var statuses = query.Statuses.Select(s => (short)s).ToArray();
        void BindFilter(NpgsqlParameterCollection p)
        {
            p.AddWithValue("territory", territoryId);
            p.AddWithValue("statuses", statuses);
            p.AddWithValue("anyStatus", statuses.Length == 0);
            p.AddWithValue("category", (short)(query.Category ?? 0));
            p.AddWithValue("residents", query.IncludeResidentsOnly);
        }

        const string where = """
            WHERE "TerritoryId" = @territory
              AND (@anyStatus OR "Status" = ANY(@statuses))
              AND (@category = 0 OR "Category" = @category)
              AND (@residents OR "Visibility" = 1)
            """;

        var items = await QueryAsync(
            $"""
            SELECT "Document"::text, "Version" FROM territory_projects
            {where}
            ORDER BY "UpdatedAtUtc" DESC, "Id"
            OFFSET @skip LIMIT @take;
            """,
            p =>
            {
                BindFilter(p);
                p.AddWithValue("skip", Math.Max(0, query.Skip));
                p.AddWithValue("take", Math.Clamp(query.Take, 1, 100));
            },
            cancellationToken);

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var count = new NpgsqlCommand($"SELECT COUNT(*) FROM territory_projects {where};", connection);
        BindFilter(count.Parameters);
        var total = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken));
        return (items, total);
    }

    public Task<IReadOnlyList<TerritoryProject>> ListByParticipantAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT "Document"::text, "Version" FROM territory_projects
            WHERE "TerritoryId" = @territory AND @user = ANY("ParticipantIds")
            ORDER BY "UpdatedAtUtc" DESC, "Id" LIMIT 200;
            """,
            p =>
            {
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("user", userId);
            },
            cancellationToken);

    public Task<IReadOnlyList<TerritoryProject>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT "Document"::text, "Version" FROM territory_projects
            WHERE @user = ANY("ParticipantIds")
               OR "Document"->>'createdByUserId' = @userText
               OR "Document" @> jsonb_build_object('contributions', jsonb_build_array(jsonb_build_object('userId', @userText)))
               OR "Document" @> jsonb_build_object('updates', jsonb_build_array(jsonb_build_object('authorUserId', @userText)))
            ORDER BY "CreatedAtUtc", "Id";
            """,
            p =>
            {
                p.AddWithValue("user", userId);
                // O documento guarda o id como texto em minúsculas (System.Text.Json, formato "D").
                p.AddWithValue("userText", userId.ToString("D"));
            },
            cancellationToken);

    private static void Bind(NpgsqlParameterCollection p, TerritoryProject project, int version)
    {
        p.AddWithValue("id", project.Id);
        p.AddWithValue("territory", project.TerritoryId);
        p.AddWithValue("status", (short)project.Status);
        p.AddWithValue("category", (short)project.Category);
        p.AddWithValue("visibility", (short)project.Visibility);
        p.AddWithValue("created", DateTime.SpecifyKind(project.CreatedAtUtc, DateTimeKind.Utc));
        p.AddWithValue("updated", DateTime.SpecifyKind(project.UpdatedAtUtc, DateTimeKind.Utc));
        p.AddWithValue("version", version);
        p.AddWithValue("participants", project.Participants.Select(x => x.UserId).Distinct().ToArray());
        p.Add(new NpgsqlParameter("document", NpgsqlDbType.Jsonb) { Value = TerritoryProjectJson.Serialize(project) });
    }

    private async Task<IReadOnlyList<TerritoryProject>> QueryAsync(
        string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        var list = new List<TerritoryProject>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var project = TerritoryProjectJson.Deserialize(reader.GetString(0));
            // A coluna manda: o documento pode ter sido gravado antes de a versão subir.
            project.Version = reader.GetInt32(1);
            list.Add(project);
        }

        return list;
    }
}
