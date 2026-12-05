using Arah.Application.Interfaces;
using Npgsql;

namespace Arah.Infrastructure.Locks;

/// <summary>
/// Trava por chave entre instâncias, com advisory locks do Postgres numa conexão própria (fora das transações
/// da requisição). A trava vale enquanto a conexão estiver aberta; liberar fecha a conexão, o que também solta
/// tudo se o processo cair.
/// </summary>
public sealed class PostgresResourceLock : IResourceLock
{
    private readonly string _connectionString;

    public PostgresResourceLock(string connectionString) => _connectionString = connectionString;

    public async Task<IAsyncDisposable> AcquireAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            foreach (var key in keys.Distinct().OrderBy(k => k, StringComparer.Ordinal))
            {
                await using var command = new NpgsqlCommand("SELECT pg_advisory_lock(hashtextextended(@key, 0))", connection);
                command.Parameters.AddWithValue("key", key);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        return new Releaser(connection);
    }

    private sealed class Releaser(NpgsqlConnection connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await using var command = new NpgsqlCommand("SELECT pg_advisory_unlock_all()", connection);
                await command.ExecuteNonQueryAsync();
            }
            catch
            {
                // Fechar a conexão já solta as travas.
            }

            await connection.DisposeAsync();
        }
    }
}
