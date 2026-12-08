using System.Collections.Concurrent;

namespace Arah.Infrastructure.Geo;

/// <summary>
/// Regra de uso do Nominatim público: no máximo um pedido por segundo, e o mesmo ponto não é pedido
/// de novo. Todas as consultas do processo passam por aqui (bairro e município). Respostas ficam em
/// memória por <see cref="CacheFor"/>, pela coordenada arredondada (~100 m).
/// </summary>
public static class NominatimGate
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan CacheFor = TimeSpan.FromHours(24);
    private const int MaxEntries = 20_000;

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _lastRequestUtc = DateTime.MinValue;
    private static readonly ConcurrentDictionary<string, (DateTime At, string? Body)> Cache = new();

    /// <summary>Chave de cache: tipo de consulta + coordenada com 3 casas (~100 m).</summary>
    public static string Key(string kind, double latitude, double longitude) =>
        FormattableString.Invariant($"{kind}:{Math.Round(latitude, 3):F3}:{Math.Round(longitude, 3):F3}");

    /// <summary>
    /// Corpo da resposta para a chave: do cache, ou pedido ao Nominatim respeitando o intervalo.
    /// <paramref name="fetch"/> devolve null quando o Nominatim respondeu erro (não vai para o cache).
    /// </summary>
    public static async Task<string?> GetAsync(string key, Func<CancellationToken, Task<string?>> fetch, CancellationToken cancellationToken)
    {
        if (Cache.TryGetValue(key, out var hit) && DateTime.UtcNow - hit.At < CacheFor)
        {
            return hit.Body;
        }

        await Gate.WaitAsync(cancellationToken);
        try
        {
            if (Cache.TryGetValue(key, out hit) && DateTime.UtcNow - hit.At < CacheFor)
            {
                return hit.Body;
            }

            var wait = _lastRequestUtc + MinInterval - DateTime.UtcNow;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken);
            }

            string? body;
            try
            {
                body = await fetch(cancellationToken);
            }
            finally
            {
                _lastRequestUtc = DateTime.UtcNow;
            }

            if (body is not null)
            {
                if (Cache.Count >= MaxEntries)
                {
                    Cache.Clear();
                }

                Cache[key] = (DateTime.UtcNow, body);
            }

            return body;
        }
        finally
        {
            Gate.Release();
        }
    }
}
