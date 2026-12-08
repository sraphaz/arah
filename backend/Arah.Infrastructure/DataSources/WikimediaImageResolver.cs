using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services.DataSources;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.DataSources;

/// <summary>
/// Completa os detalhes dos lugares com a foto pública e a descrição curta do Wikimedia: o OpenStreetMap
/// aponta para um item do Wikidata (foto P18) ou para um arquivo do Commons. O app recebe a URL da
/// miniatura (800 px, servida pelo upload.wikimedia.org) e o crédito pronto (autor · licença · Commons).
/// Falhas aqui nunca derrubam a importação: o lugar fica sem foto.
/// </summary>
public sealed partial class WikimediaImageResolver
{
    /// <summary>A API aceita até 50 itens por consulta.</summary>
    private const int BatchSize = 50;

    /// <summary>Teto de consultas por execução (cada uma cobre 50 lugares).</summary>
    private const int MaxBatches = 10;

    private static readonly HashSet<string> RasterExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<WikimediaImageResolver> _logger;
    private readonly DataSourcesOptions _options;

    public WikimediaImageResolver(HttpClient httpClient, ILogger<WikimediaImageResolver> logger, DataSourcesOptions? options = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options ?? new DataSourcesOptions();
    }

    /// <summary>Lugares com foto e descrição completadas quando o Wikimedia tem.</summary>
    public async Task<IReadOnlyList<ExternalPlace>> EnrichAsync(IReadOnlyList<ExternalPlace> places, CancellationToken cancellationToken)
    {
        if (!_options.EnrichPlaceImages)
            return places;

        try
        {
            // 1) Wikidata: foto (P18) e descrição curta para quem ainda não tem.
            var wikidataIds = places
                .Select(p => p.Details)
                .Where(d => d?.WikidataId is not null && (d.CommonsFile is null && d.ImageUrl is null || d.Description is null))
                .Select(d => d!.WikidataId!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(BatchSize * MaxBatches)
                .ToList();
            var wikidata = await FetchWikidataAsync(wikidataIds, cancellationToken);

            var merged = places.Select(p =>
            {
                if (p.Details?.WikidataId is not { } qid || !wikidata.TryGetValue(qid, out var item))
                    return p;
                var d = p.Details;
                return p with
                {
                    Details = d with
                    {
                        CommonsFile = d.CommonsFile ?? (d.ImageUrl is null ? item.File : null),
                        Description = d.Description ?? item.Description
                    }
                };
            }).ToList();

            // 1b) Pontos de referência sem foto (cachoeira, mirante, igreja, praça...): foto do Commons tirada
            // ali perto cujo nome cita o lugar. Comércio fica de fora: foto por perto não é a da loja.
            merged = await FindNearbyPhotosAsync(merged, cancellationToken);

            // 2) Commons: miniatura e crédito de cada arquivo.
            var files = merged
                .Select(p => p.Details?.CommonsFile)
                .OfType<string>()
                .Where(IsRaster)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(BatchSize * MaxBatches)
                .ToList();
            var images = await FetchCommonsAsync(files, cancellationToken);

            return merged.Select(p =>
            {
                if (p.Details?.CommonsFile is not { } file || !images.TryGetValue(NormalizeFile(file), out var image))
                    return p;
                return p with { Details = p.Details with { ImageUrl = image.Url, ImageCredit = image.Credit } };
            }).ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "Wikimedia enrichment failed; places keep no photo");
            return places;
        }
    }

    /// <summary>Tipos de lugar que costumam ter foto no Commons pelo nome (pontos de referência).</summary>
    public static readonly IReadOnlySet<string> LandmarkKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "waterfall", "peak", "viewpoint", "nature", "park", "beach", "attraction", "worship", "government"
    };

    /// <summary>Teto de buscas por proximidade numa execução (uma consulta por lugar).</summary>
    private const int MaxNearbyLookups = 60;

    private async Task<List<ExternalPlace>> FindNearbyPhotosAsync(List<ExternalPlace> places, CancellationToken cancellationToken)
    {
        var lookups = 0;
        var result = new List<ExternalPlace>(places.Count);
        foreach (var place in places)
        {
            var details = place.Details;
            if (lookups >= MaxNearbyLookups || place.Kind is null || !LandmarkKinds.Contains(place.Kind) ||
                details?.CommonsFile is not null || details?.ImageUrl is not null)
            {
                result.Add(place);
                continue;
            }

            lookups++;
            var url = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{_options.CommonsApiUrl}?action=query&format=json&formatversion=2&list=geosearch&gsnamespace=6&gsradius=200&gslimit=30&gscoord={place.Latitude:0.######}%7C{place.Longitude:0.######}");
            string? file;
            try
            {
                using var document = await GetJsonAsync(url, cancellationToken);
                file = MatchNearbyFile(place.Name, ParseGeoSearch(document.RootElement));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException
                                       || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                // Limite de uso (429) ou fora do ar: para de buscar nesta execução e fica com o que já tem.
                _logger.LogWarning(ex, "Commons nearby search stopped after {Lookups} lookups", lookups);
                lookups = MaxNearbyLookups;
                file = null;
            }

            result.Add(file is null
                ? place
                : place with { Details = (details ?? new ExternalPlaceDetails()) with { CommonsFile = file } });
        }

        return result;
    }

    /// <summary>Títulos de arquivo da busca por proximidade (separado para teste).</summary>
    public static IReadOnlyList<string> ParseGeoSearch(JsonElement root)
    {
        if (!root.TryGetProperty("query", out var query) || !query.TryGetProperty("geosearch", out var items) ||
            items.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        return items.EnumerateArray()
            .Select(i => Text(i, "title"))
            .OfType<string>()
            .ToList();
    }

    /// <summary>
    /// Primeira foto por perto cujo nome tem as palavras que identificam o lugar ("Cachoeira do Pico" →
    /// "pico"; "Igreja Matriz Nossa Senhora do Perpétuo Socorro" → "matriz", "perpetuo"...). Sem acento,
    /// ignorando o tipo genérico ("cachoeira", "igreja", "praça") e palavras curtas.
    /// </summary>
    public static string? MatchNearbyFile(string placeName, IEnumerable<string> files)
    {
        var words = Words(placeName).Where(w => w.Length >= 4 && !GenericWords.Contains(w)).Distinct().ToList();
        if (words.Count == 0)
            return null;
        // Nome com várias palavras próprias: pede pelo menos duas (evita "Socorro" casar com qualquer foto da cidade).
        var needed = Math.Min(2, words.Count);
        foreach (var title in files)
        {
            if (!IsRaster(title))
                continue;
            var titleWords = Words(NormalizeFile(title)).ToHashSet();
            if (words.Count(titleWords.Contains) >= needed)
                return title;
        }

        return null;
    }

    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal)
    {
        "cachoeira", "cachoeiras", "igreja", "capela", "praca", "parque", "mirante", "pico", "morro", "serra",
        "pedra", "trilha", "rio", "lago", "praia", "ponte", "nossa", "senhora", "santo", "santa", "sao",
        "municipal", "estadual", "publica", "jpg", "jpeg", "png", "webp", "file", "arquivo", "foto",
        "vista", "view"
    };

    private static IEnumerable<string> Words(string text)
    {
        var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private async Task<Dictionary<string, (string? File, string? Description)>> FetchWikidataAsync(
        IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, (string? File, string? Description)>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in ids.Chunk(BatchSize))
        {
            var url = $"{_options.WikidataApiUrl}?action=wbgetentities&format=json&props=claims%7Cdescriptions" +
                      $"&languages=pt-br%7Cpt%7Cen&ids={string.Join("%7C", batch.Select(Uri.EscapeDataString))}";
            using var document = await GetJsonAsync(url, cancellationToken);
            foreach (var (id, item) in ParseWikidata(document.RootElement))
                result[id] = item;
        }

        return result;
    }

    private async Task<Dictionary<string, (string Url, string Credit)>> FetchCommonsAsync(
        IReadOnlyList<string> files, CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, (string Url, string Credit)>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in files.Chunk(BatchSize))
        {
            var titles = string.Join("%7C", batch.Select(f => Uri.EscapeDataString("File:" + NormalizeFile(f))));
            var url = $"{_options.CommonsApiUrl}?action=query&format=json&formatversion=2&prop=imageinfo" +
                      "&iiprop=url%7Cextmetadata&iiurlwidth=800&iiextmetadatafilter=Artist%7CLicenseShortName" +
                      $"&titles={titles}";
            using var document = await GetJsonAsync(url, cancellationToken);
            foreach (var (file, image) in ParseCommons(document.RootElement))
                result[file] = image;
        }

        return result;
    }

    private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    /// <summary>Foto (P18) e descrição curta por item do Wikidata (separado para teste).</summary>
    public static IEnumerable<(string Id, (string? File, string? Description) Item)> ParseWikidata(JsonElement root)
    {
        if (!root.TryGetProperty("entities", out var entities) || entities.ValueKind != JsonValueKind.Object)
            yield break;

        foreach (var entity in entities.EnumerateObject())
        {
            string? file = null;
            if (entity.Value.TryGetProperty("claims", out var claims) &&
                claims.TryGetProperty("P18", out var p18) && p18.ValueKind == JsonValueKind.Array)
            {
                foreach (var claim in p18.EnumerateArray())
                {
                    if (claim.TryGetProperty("mainsnak", out var snak) &&
                        snak.TryGetProperty("datavalue", out var value) &&
                        value.TryGetProperty("value", out var name) && name.ValueKind == JsonValueKind.String)
                    {
                        file = name.GetString();
                        break;
                    }
                }
            }

            string? description = null;
            if (entity.Value.TryGetProperty("descriptions", out var descriptions))
            {
                foreach (var language in new[] { "pt-br", "pt", "en" })
                {
                    if (descriptions.TryGetProperty(language, out var d) && d.TryGetProperty("value", out var text))
                    {
                        description = Capitalize(text.GetString());
                        break;
                    }
                }
            }

            if (file is not null || description is not null)
                yield return (entity.Name, (file, description));
        }
    }

    /// <summary>Miniatura e crédito por arquivo do Commons, pelo nome normalizado (separado para teste).</summary>
    public static IEnumerable<(string File, (string Url, string Credit) Image)> ParseCommons(JsonElement root)
    {
        if (!root.TryGetProperty("query", out var query) || !query.TryGetProperty("pages", out var pages) ||
            pages.ValueKind != JsonValueKind.Array)
            yield break;

        foreach (var page in pages.EnumerateArray())
        {
            if (!page.TryGetProperty("title", out var titleElement) || titleElement.GetString() is not { } title)
                continue;
            if (!page.TryGetProperty("imageinfo", out var infos) || infos.ValueKind != JsonValueKind.Array ||
                infos.GetArrayLength() == 0)
                continue;

            var info = infos[0];
            var url = Text(info, "thumburl") ?? Text(info, "url");
            if (url is null || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                continue;

            string? artist = null, license = null;
            if (info.TryGetProperty("extmetadata", out var meta))
            {
                artist = meta.TryGetProperty("Artist", out var a) ? StripHtml(Text(a, "value")) : null;
                license = meta.TryGetProperty("LicenseShortName", out var l) ? StripHtml(Text(l, "value")) : null;
            }

            var credit = string.Join(" · ", new[] { artist, license, "Wikimedia Commons" }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
            yield return (NormalizeFile(title), (url, "Foto: " + credit));
        }
    }

    /// <summary>"File:Igreja matriz.jpg" e "Igreja_matriz.jpg" viram "Igreja matriz.jpg".</summary>
    public static string NormalizeFile(string file)
    {
        var name = file.Trim();
        var colon = name.IndexOf(':');
        if (colon > 0 && name[..colon].Trim() is var prefix &&
            (prefix.Equals("File", StringComparison.OrdinalIgnoreCase) || prefix.Equals("Arquivo", StringComparison.OrdinalIgnoreCase) ||
             prefix.Equals("Image", StringComparison.OrdinalIgnoreCase) || prefix.Equals("Imagem", StringComparison.OrdinalIgnoreCase)))
            name = name[(colon + 1)..];
        name = name.Replace('_', ' ').Trim();
        return name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static bool IsRaster(string file) => RasterExtensions.Contains(Path.GetExtension(NormalizeFile(file)));

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? StripHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var text = WebUtility.HtmlDecode(TagRegex().Replace(html, " "));
        text = SpaceRegex().Replace(text, " ").Trim();
        return text.Length == 0 ? null : text.Length > 120 ? text[..120].TrimEnd() + "…" : text;
    }

    private static string? Capitalize(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : char.ToUpperInvariant(text.Trim()[0]) + text.Trim()[1..];

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex("\\s+")]
    private static partial Regex SpaceRegex();
}
