using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Domain.Projects;
using Npgsql;
using NpgsqlTypes;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Projetos do território (FASE63) por SQL: <c>projects</c>, <c>project_participants</c>,
/// <c>project_followers</c>, <c>project_needs</c>, <c>project_commitments</c> e <c>project_history</c>.
/// Cada chamada grava na hora; mudanças de estado são condicionais.
/// </summary>
public sealed class PostgresProjectRepository : IProjectRepository
{
    private const string ProjectColumns =
        "\"Id\", \"TerritoryId\", \"CreatedByUserId\", \"Title\", \"Goal\", \"Area\", \"Status\", \"Steps\", \"HiddenByModeration\", \"CreatedAtUtc\", \"UpdatedAtUtc\", " +
        "\"Latitude\", \"Longitude\", \"LocationLabel\", \"IsPublic\"";

    private const string NeedColumns = "\"Id\", \"ProjectId\", \"Title\", \"Kind\", \"Requested\", \"Unit\", \"Order\"";

    private const string CommitmentColumns =
        "\"Id\", \"ProjectId\", \"NeedId\", \"UserId\", \"Quantity\", \"Note\", \"Status\", \"CreatedAtUtc\", \"UpdatedAtUtc\"";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString;

    public PostgresProjectRepository(string connectionString) => _connectionString = connectionString;

    public Task AddAsync(Project project, CancellationToken cancellationToken) =>
        ExecuteAsync(
            $"""
            INSERT INTO projects ({ProjectColumns})
            VALUES (@id, @territory, @creator, @title, @goal, @area, @status, @steps, @hidden, @created, @updated, @lat, @lng, @label, @public);
            """,
            p => BindProject(p, project),
            cancellationToken);

    public async Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken) =>
        (await QueryProjectsAsync($"SELECT {ProjectColumns} FROM projects WHERE \"Id\" = @id;",
            p => p.AddWithValue("id", projectId), cancellationToken)).FirstOrDefault();

    public Task UpdateAsync(Project project, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            UPDATE projects SET "Title" = @title, "Goal" = @goal, "Area" = @area, "Status" = @status,
                "Steps" = @steps, "HiddenByModeration" = @hidden, "UpdatedAtUtc" = @updated,
                "Latitude" = @lat, "Longitude" = @lng, "LocationLabel" = @label, "IsPublic" = @public
            WHERE "Id" = @id;
            """,
            p => BindProject(p, project),
            cancellationToken);

    public async Task<bool> TryActivateAsync(Guid projectId, DateTime nowUtc, CancellationToken cancellationToken) =>
        // Forming = 1 → Active = 2; entre entradas simultâneas, só uma muda a linha.
        await ExecuteAsync(
            """UPDATE projects SET "Status" = 2, "UpdatedAtUtc" = @now WHERE "Id" = @id AND "Status" = 1;""",
            p =>
            {
                p.AddWithValue("id", projectId);
                p.AddWithValue("now", Utc(nowUtc));
            },
            cancellationToken) == 1;

    public Task<IReadOnlyList<Project>> ListByTerritoryAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken) =>
        QueryProjectsAsync(
            $"""
            SELECT {ProjectColumns} FROM projects
            WHERE "TerritoryId" = @territory AND "HiddenByModeration" = false
            ORDER BY "UpdatedAtUtc" DESC, "Id" OFFSET @skip LIMIT @take;
            """,
            p =>
            {
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("skip", Math.Max(skip, 0));
                p.AddWithValue("take", Math.Max(take, 0));
            },
            cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> ListProjectIdsForUserAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        var ids = await QueryAsync(
            """
            SELECT p."Id" FROM projects p
            WHERE p."TerritoryId" = @territory AND (
                EXISTS (SELECT 1 FROM project_participants x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user) OR
                EXISTS (SELECT 1 FROM project_followers x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user) OR
                EXISTS (SELECT 1 FROM project_commitments x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user));
            """,
            p =>
            {
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("user", userId);
            },
            r => r.GetGuid(0),
            cancellationToken);
        return ids.ToHashSet();
    }

    public async Task<IReadOnlyCollection<Guid>> ListProjectIdsInvolvingUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = await QueryAsync(
            """
            SELECT p."Id" FROM projects p
            WHERE p."CreatedByUserId" = @user OR
                EXISTS (SELECT 1 FROM project_participants x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user) OR
                EXISTS (SELECT 1 FROM project_followers x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user) OR
                EXISTS (SELECT 1 FROM project_commitments x WHERE x."ProjectId" = p."Id" AND x."UserId" = @user);
            """,
            p => p.AddWithValue("user", userId),
            r => r.GetGuid(0),
            cancellationToken);
        return ids.ToHashSet();
    }

    public async Task<bool> TryAddParticipantAsync(ProjectParticipant participant, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            """
            INSERT INTO project_participants ("ProjectId", "UserId", "Role", "JoinedAtUtc")
            VALUES (@project, @user, @role, @at) ON CONFLICT ("ProjectId", "UserId") DO NOTHING;
            """,
            p =>
            {
                p.AddWithValue("project", participant.ProjectId);
                p.AddWithValue("user", participant.UserId);
                p.AddWithValue("role", (short)participant.Role);
                p.AddWithValue("at", Utc(participant.JoinedAtUtc));
            },
            cancellationToken) == 1;

    public async Task<bool> RemoveParticipantAsync(Guid projectId, Guid userId, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            "DELETE FROM project_participants WHERE \"ProjectId\" = @project AND \"UserId\" = @user;",
            p =>
            {
                p.AddWithValue("project", projectId);
                p.AddWithValue("user", userId);
            },
            cancellationToken) == 1;

    public async Task<bool> PromoteToOrganizerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            "UPDATE project_participants SET \"Role\" = @role WHERE \"ProjectId\" = @project AND \"UserId\" = @user AND \"Role\" <> @role;",
            p =>
            {
                p.AddWithValue("project", projectId);
                p.AddWithValue("user", userId);
                p.AddWithValue("role", (short)ProjectRole.Organizer);
            },
            cancellationToken) == 1;

    public Task<IReadOnlyList<ProjectParticipant>> ListParticipantsAsync(Guid projectId, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT "ProjectId", "UserId", "Role", "JoinedAtUtc" FROM project_participants
            WHERE "ProjectId" = @project ORDER BY "JoinedAtUtc", "UserId";
            """,
            p => p.AddWithValue("project", projectId),
            r => new ProjectParticipant(r.GetGuid(0), r.GetGuid(1), (ProjectRole)r.GetInt16(2), Utc(r.GetDateTime(3))),
            cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, int>> CountParticipantsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken cancellationToken)
    {
        if (projectIds.Count == 0) return new Dictionary<Guid, int>();
        var rows = await QueryAsync(
            """
            SELECT "ProjectId", COUNT(*)::int FROM project_participants
            WHERE "ProjectId" = ANY(@ids) GROUP BY "ProjectId";
            """,
            p => p.AddWithValue("ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid, projectIds.ToArray()),
            r => (Id: r.GetGuid(0), Count: r.GetInt32(1)),
            cancellationToken);
        return rows.ToDictionary(x => x.Id, x => x.Count);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountRecentParticipantsAsync(
        IReadOnlyCollection<Guid> projectIds, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        if (projectIds.Count == 0) return new Dictionary<Guid, int>();
        var rows = await QueryAsync(
            """
            SELECT "ProjectId", COUNT(*)::int FROM project_participants
            WHERE "ProjectId" = ANY(@ids) AND "JoinedAtUtc" >= @since GROUP BY "ProjectId";
            """,
            p =>
            {
                p.AddWithValue("ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid, projectIds.ToArray());
                p.AddWithValue("since", Utc(sinceUtc));
            },
            r => (Id: r.GetGuid(0), Count: r.GetInt32(1)),
            cancellationToken);
        return rows.ToDictionary(x => x.Id, x => x.Count);
    }

    public async Task<bool> TryAddFollowerAsync(ProjectFollower follower, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            """
            INSERT INTO project_followers ("ProjectId", "UserId", "FollowedAtUtc")
            VALUES (@project, @user, @at) ON CONFLICT ("ProjectId", "UserId") DO NOTHING;
            """,
            p =>
            {
                p.AddWithValue("project", follower.ProjectId);
                p.AddWithValue("user", follower.UserId);
                p.AddWithValue("at", Utc(follower.FollowedAtUtc));
            },
            cancellationToken) == 1;

    public async Task<bool> RemoveFollowerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            "DELETE FROM project_followers WHERE \"ProjectId\" = @project AND \"UserId\" = @user;",
            p =>
            {
                p.AddWithValue("project", projectId);
                p.AddWithValue("user", userId);
            },
            cancellationToken) == 1;

    public async Task<bool> IsFollowingAsync(Guid projectId, Guid userId, CancellationToken cancellationToken) =>
        (await QueryAsync(
            "SELECT 1 FROM project_followers WHERE \"ProjectId\" = @project AND \"UserId\" = @user;",
            p =>
            {
                p.AddWithValue("project", projectId);
                p.AddWithValue("user", userId);
            },
            r => r.GetInt32(0),
            cancellationToken)).Count > 0;

    public Task AddNeedAsync(ProjectNeed need, CancellationToken cancellationToken) =>
        ExecuteAsync(
            $"INSERT INTO project_needs ({NeedColumns}) VALUES (@id, @project, @title, @kind, @requested, @unit, @order);",
            p => BindNeed(p, need),
            cancellationToken);

    public Task UpdateNeedAsync(ProjectNeed need, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            UPDATE project_needs SET "Title" = @title, "Kind" = @kind, "Requested" = @requested, "Unit" = @unit, "Order" = @order
            WHERE "Id" = @id AND "ProjectId" = @project;
            """,
            p => BindNeed(p, need),
            cancellationToken);

    public async Task<bool> RemoveNeedAsync(Guid needId, CancellationToken cancellationToken) =>
        // Uma instrução só: não apaga se houver compromisso em aberto (Offered = 1, Confirmed = 2).
        await ExecuteAsync(
            """
            DELETE FROM project_needs n WHERE n."Id" = @id
              AND NOT EXISTS (SELECT 1 FROM project_commitments c WHERE c."NeedId" = n."Id" AND c."Status" IN (1, 2));
            """,
            p => p.AddWithValue("id", needId),
            cancellationToken) == 1;

    public async Task<ProjectNeed?> GetNeedAsync(Guid needId, CancellationToken cancellationToken) =>
        (await QueryAsync($"SELECT {NeedColumns} FROM project_needs WHERE \"Id\" = @id;",
            p => p.AddWithValue("id", needId), ReadNeed, cancellationToken)).FirstOrDefault();

    public Task<IReadOnlyList<ProjectNeed>> ListNeedsAsync(Guid projectId, CancellationToken cancellationToken) =>
        QueryAsync($"SELECT {NeedColumns} FROM project_needs WHERE \"ProjectId\" = @project ORDER BY \"Order\", \"Title\";",
            p => p.AddWithValue("project", projectId), ReadNeed, cancellationToken);

    public async Task<bool> TryAddCommitmentAsync(ProjectCommitment commitment, CancellationToken cancellationToken) =>
        // O índice único parcial (NeedId, UserId) WHERE Status IN (Offered, Confirmed) barra o segundo
        // compromisso em aberto da mesma pessoa, mesmo em pedidos simultâneos.
        await ExecuteAsync(
            $"""
            INSERT INTO project_commitments ({CommitmentColumns})
            VALUES (@id, @project, @need, @user, @quantity, @note, @status, @created, @updated)
            ON CONFLICT ("NeedId", "UserId") WHERE "Status" IN (1, 2) DO NOTHING;
            """,
            p =>
            {
                p.AddWithValue("id", commitment.Id);
                p.AddWithValue("project", commitment.ProjectId);
                p.AddWithValue("need", commitment.NeedId);
                p.AddWithValue("user", commitment.UserId);
                p.AddWithValue("quantity", commitment.Quantity);
                p.AddWithValue("note", (object?)commitment.Note ?? DBNull.Value);
                p.AddWithValue("status", (short)commitment.Status);
                p.AddWithValue("created", Utc(commitment.CreatedAtUtc));
                p.AddWithValue("updated", Utc(commitment.UpdatedAtUtc));
            },
            cancellationToken) == 1;

    public async Task<bool> TryChangeCommitmentStatusAsync(
        Guid commitmentId,
        IReadOnlyCollection<ProjectCommitmentStatus> from,
        ProjectCommitmentStatus to,
        DateTime nowUtc,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(
            """
            UPDATE project_commitments SET "Status" = @to, "UpdatedAtUtc" = @now
            WHERE "Id" = @id AND "Status" = ANY(@from);
            """,
            p =>
            {
                p.AddWithValue("id", commitmentId);
                p.AddWithValue("to", (short)to);
                p.AddWithValue("now", Utc(nowUtc));
                p.AddWithValue("from", NpgsqlDbType.Array | NpgsqlDbType.Smallint, from.Select(s => (short)s).ToArray());
            },
            cancellationToken) == 1;

    public async Task<ProjectCommitment?> GetCommitmentAsync(Guid commitmentId, CancellationToken cancellationToken) =>
        (await QueryAsync($"SELECT {CommitmentColumns} FROM project_commitments WHERE \"Id\" = @id;",
            p => p.AddWithValue("id", commitmentId), ReadCommitment, cancellationToken)).FirstOrDefault();

    public Task<IReadOnlyList<ProjectCommitment>> ListCommitmentsAsync(Guid projectId, CancellationToken cancellationToken) =>
        QueryAsync($"SELECT {CommitmentColumns} FROM project_commitments WHERE \"ProjectId\" = @project ORDER BY \"CreatedAtUtc\", \"Id\";",
            p => p.AddWithValue("project", projectId), ReadCommitment, cancellationToken);

    public Task AddHistoryAsync(ProjectHistoryEntry entry, CancellationToken cancellationToken) =>
        ExecuteAsync(
            """
            INSERT INTO project_history ("Id", "ProjectId", "ActorUserId", "Change", "AtUtc")
            VALUES (@id, @project, @actor, @change, @at);
            """,
            p =>
            {
                p.AddWithValue("id", entry.Id);
                p.AddWithValue("project", entry.ProjectId);
                p.AddWithValue("actor", entry.ActorUserId);
                p.AddWithValue("change", entry.Change);
                p.AddWithValue("at", Utc(entry.AtUtc));
            },
            cancellationToken);

    public Task<IReadOnlyList<ProjectHistoryEntry>> ListHistoryAsync(Guid projectId, int take, CancellationToken cancellationToken) =>
        QueryAsync(
            """
            SELECT "Id", "ProjectId", "ActorUserId", "Change", "AtUtc" FROM project_history
            WHERE "ProjectId" = @project ORDER BY "AtUtc" DESC, "Id" LIMIT @take;
            """,
            p =>
            {
                p.AddWithValue("project", projectId);
                p.AddWithValue("take", Math.Max(take, 0));
            },
            r => new ProjectHistoryEntry(r.GetGuid(0), r.GetGuid(1), r.GetGuid(2), r.GetString(3), Utc(r.GetDateTime(4))),
            cancellationToken);

    private static void BindProject(NpgsqlParameterCollection p, Project project)
    {
        p.AddWithValue("id", project.Id);
        p.AddWithValue("territory", project.TerritoryId);
        p.AddWithValue("creator", project.CreatedByUserId);
        p.AddWithValue("title", project.Title);
        p.AddWithValue("goal", project.Goal);
        p.AddWithValue("area", (short)project.Area);
        p.AddWithValue("status", (short)project.Status);
        p.AddWithValue("steps", NpgsqlDbType.Jsonb,
            JsonSerializer.Serialize(project.Steps.Select(s => new StepJson(s.Title, (int)s.Status)).ToList(), Json));
        p.AddWithValue("hidden", project.HiddenByModeration);
        p.AddWithValue("created", Utc(project.CreatedAtUtc));
        p.AddWithValue("updated", Utc(project.UpdatedAtUtc));
        p.AddWithValue("lat", NpgsqlDbType.Double, (object?)project.Location?.Latitude ?? DBNull.Value);
        p.AddWithValue("lng", NpgsqlDbType.Double, (object?)project.Location?.Longitude ?? DBNull.Value);
        p.AddWithValue("label", NpgsqlDbType.Varchar, (object?)project.Location?.Label ?? DBNull.Value);
        p.AddWithValue("public", project.IsPublic);
    }

    private static void BindNeed(NpgsqlParameterCollection p, ProjectNeed need)
    {
        p.AddWithValue("id", need.Id);
        p.AddWithValue("project", need.ProjectId);
        p.AddWithValue("title", need.Title);
        p.AddWithValue("kind", (short)need.Kind);
        p.AddWithValue("requested", need.Requested);
        p.AddWithValue("unit", need.Unit);
        p.AddWithValue("order", need.Order);
    }

    private static Project ReadProject(NpgsqlDataReader r)
    {
        var steps = JsonSerializer.Deserialize<List<StepJson>>(r.GetString(7), Json) ?? new List<StepJson>();
        return new Project(
            r.GetGuid(0), r.GetGuid(1), r.GetGuid(2), r.GetString(3), r.GetString(4),
            (ProjectArea)r.GetInt16(5), (ProjectStatus)r.GetInt16(6),
            steps.Select(s => new ProjectStep(s.Title, (ProjectStepStatus)s.Status)),
            r.GetBoolean(8), Utc(r.GetDateTime(9)), Utc(r.GetDateTime(10)),
            r.IsDBNull(11) || r.IsDBNull(12)
                ? null
                : new ProjectLocation(r.GetDouble(11), r.GetDouble(12), r.IsDBNull(13) ? null : r.GetString(13)),
            r.GetBoolean(14));
    }

    private static ProjectNeed ReadNeed(NpgsqlDataReader r) =>
        new(r.GetGuid(0), r.GetGuid(1), r.GetString(2), (ProjectNeedKind)r.GetInt16(3), r.GetInt32(4), r.GetString(5), r.GetInt32(6));

    private static ProjectCommitment ReadCommitment(NpgsqlDataReader r) =>
        new(r.GetGuid(0), r.GetGuid(1), r.GetGuid(2), r.GetGuid(3), r.GetInt32(4),
            r.IsDBNull(5) ? null : r.GetString(5), (ProjectCommitmentStatus)r.GetInt16(6),
            Utc(r.GetDateTime(7)), Utc(r.GetDateTime(8)));

    private Task<IReadOnlyList<Project>> QueryProjectsAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken) =>
        QueryAsync(sql, bind, ReadProject, cancellationToken);

    private async Task<int> ExecuteAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Action<NpgsqlParameterCollection> bind,
        Func<NpgsqlDataReader, T> read,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        var list = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(read(reader));
        }

        return list;
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private sealed record StepJson(string Title, int Status);
}
