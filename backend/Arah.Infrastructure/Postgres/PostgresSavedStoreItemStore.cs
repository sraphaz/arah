using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>Itens do Mercado salvos (<c>saved_store_items</c>), lidos e gravados por SQL.</summary>
public sealed class PostgresSavedStoreItemStore : ISavedStoreItemStore
{
    private readonly string _connectionString;

    public PostgresSavedStoreItemStore(string connectionString) => _connectionString = connectionString;

    public async Task SaveAsync(Guid userId, Guid itemId, Guid territoryId, DateTime savedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO saved_store_items ("UserId", "ItemId", "TerritoryId", "SavedAtUtc")
            VALUES (@user, @item, @territory, @saved)
            ON CONFLICT ("UserId", "ItemId") DO NOTHING;
            """,
            connection);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("item", itemId);
        command.Parameters.AddWithValue("territory", territoryId);
        command.Parameters.AddWithValue("saved", DateTime.SpecifyKind(savedAtUtc, DateTimeKind.Utc));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """DELETE FROM saved_store_items WHERE "UserId" = @user AND "ItemId" = @item;""",
            connection);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("item", itemId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SavedStoreItemEntry>> ListAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "ItemId", "TerritoryId", "SavedAtUtc" FROM saved_store_items
            WHERE "UserId" = @user
            ORDER BY "SavedAtUtc" DESC, "ItemId"
            OFFSET @skip LIMIT @take;
            """,
            connection);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("skip", skip);
        command.Parameters.AddWithValue("take", take);
        var list = new List<SavedStoreItemEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new SavedStoreItemEntry(
                reader.GetGuid(0),
                reader.GetGuid(1),
                DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc)));
        }
        return list;
    }
}
