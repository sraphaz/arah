using System.Collections.Concurrent;
using System.Text.Json;

namespace Arah.Infrastructure.Geo;

/// <summary>
/// Regra de uso do Nominatim público: no máximo um pedido por segundo, e o mesmo ponto não é pedido
/// de novo. Todas as consultas do processo passam por aqui (bairro e município).
/// </summary>
public static class NominatimGate
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan CacheFor = TimeSpan.FromHours(24);

    /// <summary>Espera máxima na fila mais o pedido: passou disso, quem chamou segue sem a resposta (cai no município ou na busca).</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(10);

    private static readonly NominatimRequestGate Shared = new(MinInterval, CacheFor, MaxWait);

    /// <summary>
    /// Chave de cache: tipo de consulta + coordenada com 5 casas (~1 m, abaixo da precisão do GPS). Pontos
    /// diferentes de verdade não dividem resposta (um limite de bairro pode passar entre eles); o mesmo ponto
    /// pedido de novo vem do cache.
    /// </summary>
    public static string Key(string kind, double latitude, double longitude) =>
        FormattableString.Invariant($"{kind}:{Math.Round(latitude, 5):F5}:{Math.Round(longitude, 5):F5}");

    /// <inheritdoc cref="NominatimRequestGate.GetAsync"/>
    public static Task<string?> GetAsync(string key, Func<CancellationToken, Task<string?>> fetch, CancellationToken cancellationToken) =>
        Shared.GetAsync(key, fetch, cancellationToken);
}

/// <summary>Fila com intervalo mínimo entre pedidos, prazo máximo e cache só de respostas JSON válidas.</summary>
public sealed class NominatimRequestGate
{
    private const int MaxEntries = 20_000;

    private readonly TimeSpan _minInterval;
    private readonly TimeSpan _cacheFor;
    private readonly TimeSpan _maxWait;
    private readonly Func<DateTime> _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<string, (DateTime At, string Body)> _cache = new();
    private DateTime _lastRequestUtc = DateTime.MinValue;

    public NominatimRequestGate(TimeSpan minInterval, TimeSpan cacheFor, TimeSpan maxWait, Func<DateTime>? clock = null)
    {
        _minInterval = minInterval;
        _cacheFor = cacheFor;
        _maxWait = maxWait;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>
    /// Corpo da resposta para a chave: do cache, ou pedido ao Nominatim respeitando o intervalo.
    /// <paramref name="fetch"/> devolve null quando o Nominatim respondeu erro. Erro, JSON inválido, fila
    /// cheia demais ou pedido lento além de <c>maxWait</c>: nada vai para o cache e quem chamou recebe null
    /// (ou o corpo inválido, que ele mesmo descarta) para seguir com a alternativa.
    /// </summary>
    public async Task<string?> GetAsync(string key, Func<CancellationToken, Task<string?>> fetch, CancellationToken cancellationToken)
    {
        if (TryCached(key, out var cached)) return cached;

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_maxWait);
        try
        {
            await _gate.WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null; // Fila longa demais: segue sem o Nominatim.
        }

        try
        {
            if (TryCached(key, out cached)) return cached;

            string? body;
            try
            {
                var wait = _lastRequestUtc + _minInterval - _clock();
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, deadline.Token);
                }

                body = await fetch(deadline.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return null; // Nominatim lento além do prazo.
            }
            finally
            {
                _lastRequestUtc = _clock();
            }

            if (body is not null && IsJson(body))
            {
                if (_cache.Count >= MaxEntries)
                {
                    _cache.Clear();
                }

                _cache[key] = (_clock(), body);
            }

            return body;
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool TryCached(string key, out string? body)
    {
        if (_cache.TryGetValue(key, out var hit) && _clock() - hit.At < _cacheFor)
        {
            body = hit.Body;
            return true;
        }

        body = null;
        return false;
    }

    private static bool IsJson(string body)
    {
        try
        {
            using var _ = JsonDocument.Parse(body);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
