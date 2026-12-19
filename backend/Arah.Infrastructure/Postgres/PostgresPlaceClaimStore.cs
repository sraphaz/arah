using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Pedidos de "esta loja é minha" sobre lugares do mapa (<c>place_claims</c>), por SQL.</summary>
public sealed class PostgresPlaceClaimStore : IPlaceClaimStore
{
    private const string Columns =
        "\"Id\", \"TerritoryId\", \"MapEntityId\", \"ClaimantUserId\", \"StoreId\", \"Status\", \"CreatedAtUtc\", \"DecidedAtUtc\", \"DecidedByUserId\"";

    private readonly string _connectionString;

    public PostgresPlaceClaimStore(string connectionString) => _connectionString = connectionString;

    public async Task<PlaceClaim> AddAsync(PlaceClaim claim, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO place_claims ({Columns})
            VALUES (@id, @territory, @place, @claimant, @store, @status, @created, NULL, NULL);
            """,
            connection);
        command.Parameters.AddWithValue("id", claim.Id);
        command.Parameters.AddWithValue("territory", claim.TerritoryId);
        command.Parameters.AddWithValue("place", claim.MapEntityId);
        command.Parameters.AddWithValue("claimant", claim.ClaimantUserId);
        command.Parameters.AddWithValue("store", claim.StoreId);
        command.Parameters.AddWithValue("status", (short)claim.Status);
        command.Parameters.AddWithValue("created", DateTime.SpecifyKind(claim.CreatedAtUtc, DateTimeKind.Utc));
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return claim;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Pedido aberto igual chegou junto: fica o primeiro, e é ele que volta.
            var open = await QueryAsync(
                $"SELECT {Columns} FROM place_claims WHERE \"MapEntityId\" = @place AND \"ClaimantUserId\" = @claimant AND \"Status\" = 1;",
                p =>
                {
                    p.AddWithValue("place", claim.MapEntityId);
                    p.AddWithValue("claimant", claim.ClaimantUserId);
                },
                cancellationToken);
            return open.FirstOrDefault() ?? throw new InvalidOperationException("Place claim conflict without an open claim.", e);
        }
    }

    public async Task<PlaceClaim?> GetAsync(Guid claimId, CancellationToken cancellationToken)
    {
        var list = await QueryAsync($"SELECT {Columns} FROM place_claims WHERE \"Id\" = @id;",
            p => p.AddWithValue("id", claimId), cancellationToken);
        return list.FirstOrDefault();
    }

    public Task<IReadOnlyList<PlaceClaim>> ListByTerritoryAsync(Guid territoryId, PlaceClaimStatus? status, CancellationToken cancellationToken) =>
        QueryAsync(
            $"""
            SELECT {Columns} FROM place_claims
            WHERE "TerritoryId" = @territory AND (@status = 0 OR "Status" = @status)
            ORDER BY "CreatedAtUtc", "Id" LIMIT 500;
            """,
            p =>
            {
                p.AddWithValue("territory", territoryId);
                p.AddWithValue("status", (short)(status ?? 0));
            },
            cancellationToken);

    public Task<IReadOnlyList<PlaceClaim>> ListByPlaceAsync(Guid mapEntityId, CancellationToken cancellationToken) =>
        QueryAsync($"SELECT {Columns} FROM place_claims WHERE \"MapEntityId\" = @place ORDER BY \"CreatedAtUtc\", \"Id\";",
            p => p.AddWithValue("place", mapEntityId), cancellationToken);

    public Task<IReadOnlyList<PlaceClaim>> ListByClaimantAsync(Guid claimantUserId, Guid territoryId, CancellationToken cancellationToken) =>
        QueryAsync(
            $"SELECT {Columns} FROM place_claims WHERE \"ClaimantUserId\" = @claimant AND \"TerritoryId\" = @territory ORDER BY \"CreatedAtUtc\" DESC LIMIT 100;",
            p =>
            {
                p.AddWithValue("claimant", claimantUserId);
                p.AddWithValue("territory", territoryId);
            },
            cancellationToken);

    public async Task<bool> DecideAsync(Guid claimId, PlaceClaimStatus status, DateTime decidedAtUtc, Guid decidedByUserId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            UPDATE place_claims SET "Status" = @status, "DecidedAtUtc" = @decided, "DecidedByUserId" = @by
            WHERE "Id" = @id AND "Status" = 1;
            """,
            connection);
        command.Parameters.AddWithValue("id", claimId);
        command.Parameters.AddWithValue("status", (short)status);
        command.Parameters.AddWithValue("decided", DateTime.SpecifyKind(decidedAtUtc, DateTimeKind.Utc));
        command.Parameters.AddWithValue("by", decidedByUserId);
        try
        {
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Outro pedido do mesmo lugar foi confirmado antes: este não vira dono.
            return false;
        }
    }

    private async Task<IReadOnlyList<PlaceClaim>> QueryAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        var list = new List<PlaceClaim>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new PlaceClaim(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetGuid(2),
                reader.GetGuid(3),
                reader.GetGuid(4),
                (PlaceClaimStatus)reader.GetInt16(5),
                DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc),
                reader.IsDBNull(7) ? null : DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc),
                reader.IsDBNull(8) ? null : reader.GetGuid(8)));
        }

        return list;
    }
}
