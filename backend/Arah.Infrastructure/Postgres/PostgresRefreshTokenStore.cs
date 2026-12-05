using System.Security.Cryptography;
using System.Text;
using Arah.Application.Interfaces;
using Arah.Infrastructure.InMemory;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Arah.Infrastructure.Postgres;

/// <summary>
/// Refresh tokens no Postgres (tabela <c>refresh_tokens</c>, só o hash): as sessões sobrevivem a reinícios e valem
/// em qualquer instância da API. Usar o token o apaga na mesma instrução (uso único, sem corrida).
/// </summary>
public sealed class PostgresRefreshTokenStore : IRefreshTokenStore
{
    private readonly string _connectionString;
    private readonly TimeSpan _validity;

    public PostgresRefreshTokenStore(string connectionString, IOptions<RefreshTokenOptions>? options = null)
    {
        _connectionString = connectionString;
        _validity = options?.Value.RefreshTokenValidity ?? TimeSpan.FromDays(7);
    }

    public (string Token, DateTime ExpiresAt) Issue(Guid userId)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var expiresAt = DateTime.UtcNow.Add(_validity);
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var command = new NpgsqlCommand(
            """
            DELETE FROM refresh_tokens WHERE "UserId" = @user AND "ExpiresAtUtc" < now();
            INSERT INTO refresh_tokens ("TokenHash", "UserId", "ExpiresAtUtc") VALUES (@hash, @user, @expires);
            """, connection);
        command.Parameters.AddWithValue("hash", Hash(token));
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("expires", expiresAt);
        command.ExecuteNonQuery();
        return (token, expiresAt);
    }

    public async Task<Guid?> ConsumeAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """DELETE FROM refresh_tokens WHERE "TokenHash" = @hash RETURNING "UserId", "ExpiresAtUtc";""", connection);
        command.Parameters.AddWithValue("hash", Hash(token));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var userId = reader.GetGuid(0);
        var expiresAt = reader.GetDateTime(1);
        return expiresAt < DateTime.UtcNow ? null : userId;
    }

    public void RevokeAll(Guid userId)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var command = new NpgsqlCommand("""DELETE FROM refresh_tokens WHERE "UserId" = @user;""", connection);
        command.Parameters.AddWithValue("user", userId);
        command.ExecuteNonQuery();
    }

    private static string Hash(string value) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
