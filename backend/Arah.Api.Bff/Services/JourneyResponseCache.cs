using Arah.Bff.Journeys;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Arah.Bff.Services;

/// <summary>
/// Cache de respostas HTTP das jornadas (GET 2xx) para reduzir chamadas à API.
/// Chave inclui path, query e autorização para respostas por usuário.
/// </summary>
public interface IJourneyResponseCache
{
    bool TryGet(string key, out CachedJourneyResponse? cached);
    void Set(string key, CachedJourneyResponse response, TimeSpan ttl);
    bool ShouldCache(string method, string pathAndQuery, int statusCode);
    int GetTtlSeconds(string pathAndQuery);

    /// <summary>
    /// Descarta todas as respostas guardadas. Chamado depois de uma escrita bem-sucedida (POST, PUT,
    /// PATCH, DELETE): sem isso o app mostrava "cadastrado" e a lista seguinte vinha do cache, sem o
    /// registro novo (até 90 s no mapa, 60 s no vínculo com o território).
    /// </summary>
    void InvalidateAll();

    /// <summary>
    /// Chave da geração atual. Pegue no começo do GET e use a mesma no <see cref="Set"/>: se uma escrita
    /// invalidar o cache enquanto o GET ainda busca na API, a resposta (já velha) fica na geração antiga
    /// e nunca é lida.
    /// </summary>
    string Versioned(string key);
}

public sealed record CachedJourneyResponse(
    int StatusCode,
    IReadOnlyDictionary<string, string[]> Headers,
    string? ContentType,
    byte[] Body);

public sealed class JourneyResponseCache : IJourneyResponseCache
{
    private const string CacheKeyPrefix = "bff:journey:";

    /// <summary>Geração atual do cache; trocar a geração invalida todas as chaves de uma vez.</summary>
    private sealed class Generation
    {
        public long Value;
    }
    private readonly IMemoryCache _cache;
    private readonly IOptions<BffOptions> _options;

    public JourneyResponseCache(IMemoryCache cache, IOptions<BffOptions> options)
    {
        _cache = cache;
        _options = options;
    }

    /// <summary>
    /// Uma geração por instância de <see cref="IMemoryCache"/> (no app, uma por processo), criada de forma
    /// atômica: com GetOrCreate, dois primeiros pedidos simultâneos podiam publicar geradores diferentes e
    /// tornar a ler uma resposta anterior a uma escrita.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IMemoryCache, Generation> Generations = new();

    private Generation CurrentGeneration() => Generations.GetValue(_cache, _ => new Generation());

    public string Versioned(string key) =>
        Interlocked.Read(ref CurrentGeneration().Value) + ":" + key;

    private static string FullKey(string versionedKey) => CacheKeyPrefix + versionedKey;

    public void InvalidateAll() => Interlocked.Increment(ref CurrentGeneration().Value);

    public bool TryGet(string key, out CachedJourneyResponse? cached)
    {
        var fullKey = FullKey(key);
        if (_cache.TryGetValue(fullKey, out CachedJourneyResponse? value) && value is not null)
        {
            cached = value;
            return true;
        }
        cached = null;
        return false;
    }

    public void Set(string key, CachedJourneyResponse response, TimeSpan ttl)
    {
        var fullKey = FullKey(key);
        _cache.Set(fullKey, response, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
            Size = 1
        });
    }

    public bool ShouldCache(string method, string pathAndQuery, int statusCode)
    {
        if (!_options.Value.EnableCache)
            return false;
        if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            return false;
        if (statusCode < 200 || statusCode >= 300)
            return false;
        var normalized = pathAndQuery.TrimStart('/');
        var pathOnly = normalized.Split('?', 2)[0].TrimEnd('/');
        var journey = pathOnly.Split('/', 2)[0];
        foreach (var nonCacheable in BffJourneyRegistry.NonCacheableJourneys)
        {
            if (string.Equals(journey, nonCacheable, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        foreach (var path in NeverCachedPaths)
        {
            if (string.Equals(pathOnly, path, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        foreach (var suffix in NeverCachedSuffixes)
        {
            if (pathOnly.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        foreach (var prefix in NeverCachedPrefixes)
        {
            if (pathOnly.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        foreach (var segment in NeverCachedSegments)
        {
            if (pathOnly.Contains(segment, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    private const string CourierLocationSuffix = "/courier-location";

    /// <summary>
    /// Se uma escrita aceita pode ter deixado velho o que está guardado. A posição do entregador não está em nenhuma
    /// resposta guardada: sem esta exceção, cada envio (a cada poucos segundos) esvaziaria o cache de todos.
    /// </summary>
    public static bool ChangesCachedResponses(string pathAndQuery) =>
        !pathAndQuery.Split('?', 2)[0].TrimEnd('/').EndsWith(CourierLocationSuffix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Trechos de caminho com id no meio ou no fim: pedidos de "esta loja é minha" (lista da curadoria,
    /// meus pedidos e a loja confirmada de um lugar) mudam a cada decisão e precisam aparecer na hora.
    /// </summary>
    private static readonly string[] NeverCachedSegments =
    {
        "/place-claims",
        // Insights do território: dependem de quem vê (membro, curadoria) e são calculados na hora.
        "/insights"
    };

    /// <summary>
    /// GETs que mudam logo após uma ação do próprio usuário (aceite de termos) ou que são
    /// exportações completas de dados pessoais (LGPD): nunca servir do cache.
    /// </summary>
    /// <summary>
    /// Avaliações de produto/loja (o próprio usuário avalia e precisa ver na hora), por id:
    /// marketplace-v1/items/{id}/ratings, …/ratings/average.
    /// </summary>
    private static readonly string[] NeverCachedSuffixes =
    {
        "/ratings",
        "/ratings/average",
        // Saldo e vendas da minha loja mudam a cada pagamento.
        "/seller-balance/me",
        "/seller-balance/me/transactions",
        // Números do mês de quem vende ou hospeda: mudam a cada venda e estadia, e são só da pessoa.
        "/my-numbers",
        // Taxas do Mercado: a curadoria muda e quem vende precisa ver a taxa nova na hora.
        "/market-fees",
        // Dados de demonstração: depende de quem pede.
        "/market-demo",
        // Conversa: mensagem nova precisa aparecer na hora para os dois lados.
        "/messages",
        // Onde o entregador está: muda a cada poucos segundos.
        CourierLocationSuffix,
        // Alertas oficiais: um perigo novo (ou vencido) precisa aparecer na hora, igual ao feed.
        "/official-alerts",
        // Fundação do território: muda quando alguém funda ou um morador entra.
        "/founding",
        // Cadastro fiscal da loja: a dona precisa ver na hora o que enviou e a conferência.
        "/fiscal-profile",
        // Finanças do território: números e gestão mudam a cada venda e nomeação.
        "/finance",
        "/finance/managers",
        "/finance/managers/candidates"
    };

    /// <summary>Perguntas enviadas e recebidas no mercado (mudam a cada pergunta).</summary>
    private static readonly string[] NeverCachedPrefixes =
    {
        "marketplace-v1/inquiries",
        // Fila da conferência fiscal: muda a cada aprovação.
        "admin/merchant-fiscal-profiles"
    };

    private static readonly string[] NeverCachedPaths =
    {
        "terms/pending",
        "terms/required",
        "terms/acceptances",
        "privacy/pending",
        "privacy/required",
        "privacy/acceptances",
        "me/export",
        // Perfil e preferências: o usuário edita e precisa ver na hora.
        "me/profile",
        "me/preferences",
        "me/interests",
        // Salvos: o marcador muda a lista na hora.
        "me/saved-posts",
        "me/saved-items",
        // Compras: "recebi o pedido" muda o estado na hora.
        "me/purchases",
        // Conta de recebimento: dados financeiros, sempre do servidor.
        "me/receiving-account",
        // Conexões: aceitar, remover e a privacidade mudam a lista na hora.
        "connections",
        "connections/pending",
        "connections/privacy",
        // Caixa de entrada de DMs.
        "chat/direct"
    };

    public int GetTtlSeconds(string pathAndQuery)
    {
        var byPath = _options.Value.CacheTtlByPath;
        if (byPath is not null && byPath.Count > 0)
        {
            var normalized = pathAndQuery.TrimStart('/');
            var bestTtl = _options.Value.CacheTtlSeconds;
            var bestLength = -1;
            foreach (var (prefix, ttl) in byPath)
            {
                var p = prefix.TrimStart('/');
                if (p.Length > bestLength && normalized.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    bestLength = p.Length;
                    bestTtl = ttl;
                }
            }
            if (bestLength >= 0)
                return bestTtl;
        }
        return _options.Value.CacheTtlSeconds;
    }
}
