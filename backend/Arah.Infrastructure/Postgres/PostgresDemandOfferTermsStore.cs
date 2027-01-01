using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Npgsql;
using NpgsqlTypes;

namespace Arah.Infrastructure.Postgres;

/// <summary>Condições das ofertas (<c>demand_offer_terms</c>), por SQL.</summary>
public sealed class PostgresDemandOfferTermsStore : IDemandOfferTermsStore
{
    private readonly string _connectionString;

    public PostgresDemandOfferTermsStore(string connectionString) => _connectionString = connectionString;

    public async Task UpsertAsync(DemandOfferTerms terms, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO demand_offer_terms ("DemandId", "OwnerUserId", "Mode", "Conditions", "CreatedAtUtc", "WeeklySlots")
            VALUES (@demand, @owner, @mode, @conditions, @created, @slots)
            ON CONFLICT ("DemandId") DO UPDATE
                SET "Mode" = EXCLUDED."Mode", "Conditions" = EXCLUDED."Conditions", "WeeklySlots" = EXCLUDED."WeeklySlots";
            """,
            connection);
        command.Parameters.AddWithValue("demand", terms.DemandId);
        command.Parameters.AddWithValue("owner", terms.OwnerUserId);
        command.Parameters.AddWithValue("mode", (short)terms.Mode);
        command.Parameters.AddWithValue("conditions", (object?)terms.Conditions ?? DBNull.Value);
        command.Parameters.AddWithValue("created", DateTime.SpecifyKind(terms.CreatedAtUtc, DateTimeKind.Utc));
        command.Parameters.AddWithValue("slots", NpgsqlDbType.Jsonb, SlotsJson(terms.WeeklySlots));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> TrySetWeeklySlotsAsync(
        Guid demandId, Guid ownerUserId, IReadOnlyList<WeeklySlot> slots, DateTime createdAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        // FOR SHARE: cancelar a oferta (a exclusão da conta faz isso antes de apagar as condições) espera esta gravação
        // ou faz com que ela não encontre a oferta aberta. Nenhum horário sobra de uma conta excluída.
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO demand_offer_terms ("DemandId", "OwnerUserId", "Mode", "Conditions", "CreatedAtUtc", "WeeklySlots")
            SELECT "Id", "CreatedByUserId", @mode, NULL, @created, @slots
            FROM demands WHERE "Id" = @demand AND "CreatedByUserId" = @owner AND "Status" = @active
            FOR SHARE
            ON CONFLICT ("DemandId") DO UPDATE SET "WeeklySlots" = EXCLUDED."WeeklySlots";
            """,
            connection);
        command.Parameters.AddWithValue("demand", demandId);
        command.Parameters.AddWithValue("owner", ownerUserId);
        command.Parameters.AddWithValue("mode", (short)OfferMode.Sell);
        command.Parameters.AddWithValue("active", (int)DemandStatus.Active);
        command.Parameters.AddWithValue("created", DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc));
        command.Parameters.AddWithValue("slots", NpgsqlDbType.Jsonb, SlotsJson(slots));
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static object SlotsJson(IReadOnlyList<WeeklySlot> slots) =>
        slots.Count == 0 ? DBNull.Value : JsonSerializer.Serialize(slots);

    public async Task<IReadOnlyDictionary<Guid, DemandOfferTerms>> GetManyAsync(IReadOnlyCollection<Guid> demandIds, CancellationToken cancellationToken)
    {
        if (demandIds.Count == 0) return new Dictionary<Guid, DemandOfferTerms>();
        var list = await QueryAsync(
            """SELECT "DemandId", "OwnerUserId", "Mode", "Conditions", "CreatedAtUtc", "WeeklySlots" FROM demand_offer_terms WHERE "DemandId" = ANY(@ids);""",
            p => p.AddWithValue("ids", demandIds.Distinct().ToArray()),
            cancellationToken);
        return list.ToDictionary(t => t.DemandId);
    }

    public Task<IReadOnlyList<DemandOfferTerms>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken) =>
        QueryAsync(
            """SELECT "DemandId", "OwnerUserId", "Mode", "Conditions", "CreatedAtUtc", "WeeklySlots" FROM demand_offer_terms WHERE "OwnerUserId" = @owner ORDER BY "CreatedAtUtc";""",
            p => p.AddWithValue("owner", ownerUserId),
            cancellationToken);

    public async Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""DELETE FROM demand_offer_terms WHERE "OwnerUserId" = @owner;""", connection);
        command.Parameters.AddWithValue("owner", ownerUserId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<DemandOfferTerms>> QueryAsync(string sql, Action<NpgsqlParameterCollection> bind, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        bind(command.Parameters);
        var list = new List<DemandOfferTerms>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new DemandOfferTerms(
                reader.GetGuid(0),
                reader.GetGuid(1),
                (OfferMode)reader.GetInt16(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc),
                reader.IsDBNull(5) ? [] : JsonSerializer.Deserialize<List<WeeklySlot>>(reader.GetString(5))!));
        }

        return list;
    }
}
