using System.Text.Json;
using Arah.Application.Interfaces.Geo;
using Arah.Application.Services;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Geo;

/// <summary>
/// Municípios do IBGE (localidades, visão nivelada), baixados uma vez e guardados em memória
/// enquanto a API estiver de pé. Busca por nome sem acento, começo do nome primeiro.
/// </summary>
public sealed class IbgeMunicipalityDirectory : IIbgeMunicipalityDirectory
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IReadOnlyList<(IbgeMunicipality Municipality, string Slug)>? _cache;

    private readonly HttpClient _httpClient;
    private readonly GeoServicesOptions _options;
    private readonly ILogger<IbgeMunicipalityDirectory> _logger;

    public IbgeMunicipalityDirectory(HttpClient httpClient, GeoServicesOptions options, ILogger<IbgeMunicipalityDirectory> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task<IReadOnlyList<IbgeMunicipality>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default)
    {
        var q = TerritoryEntryService.Slug(query);
        if (q.Length < 2) return Array.Empty<IbgeMunicipality>();
        var all = await LoadAsync(cancellationToken);
        return all
            .Where(m => m.Slug.Contains(q, StringComparison.Ordinal))
            .OrderBy(m => m.Slug.StartsWith(q, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(m => m.Municipality.Name, StringComparer.Create(new System.Globalization.CultureInfo("pt-BR"), true))
            .Take(limit)
            .Select(m => m.Municipality)
            .ToList();
    }

    private async Task<IReadOnlyList<(IbgeMunicipality Municipality, string Slug)>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_cache is { } cached) return cached;
        await Gate.WaitAsync(cancellationToken);
        try
        {
            if (_cache is { } again) return again;
            var baseUrl = _options.IbgeLocalidadesBaseUrl.EndsWith('/') ? _options.IbgeLocalidadesBaseUrl : _options.IbgeLocalidadesBaseUrl + "/";
            using var response = await _httpClient.GetAsync($"{baseUrl}municipios?view=nivelado", cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var list = Parse(doc.RootElement);
            _logger.LogInformation("Municípios do IBGE carregados: {Count}", list.Count);
            _cache = list;
            return list;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static IReadOnlyList<(IbgeMunicipality Municipality, string Slug)> Parse(JsonElement root)
    {
        var list = new List<(IbgeMunicipality Municipality, string Slug)>();
        if (root.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in root.EnumerateArray())
        {
            if (!item.TryGetProperty("municipio-id", out var idProp) ||
                !item.TryGetProperty("municipio-nome", out var nameProp) ||
                !item.TryGetProperty("UF-sigla", out var ufProp)) continue;
            var name = nameProp.GetString();
            var uf = ufProp.GetString();
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(uf)) continue;
            var id = idProp.ValueKind == JsonValueKind.Number ? idProp.GetInt32() : int.Parse(idProp.GetString()!);
            list.Add((new IbgeMunicipality(id, name, uf), TerritoryEntryService.Slug(name)));
        }

        return list;
    }
}
