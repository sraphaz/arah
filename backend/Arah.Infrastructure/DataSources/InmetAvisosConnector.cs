using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Arah.Application.Interfaces.DataSources;
using Arah.Domain.DataSources;
using Arah.Domain.Territories;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.DataSources;

/// <summary>
/// Avisos meteorológicos do INMET (domínio público): lista do RSS de avisos e, para cada aviso em vigor,
/// o documento CAP 1.2 com o polígono da área. Entra o aviso cujo polígono toca o território.
/// O RSS fica em memória alguns minutos e cada CAP (que não muda) até o aviso vencer.
/// </summary>
public sealed class InmetAvisosConnector : IAlertsSourceConnector
{
    private static readonly XNamespace Cap = "urn:oasis:names:tc:emergency:cap:1.2";
    private static readonly TimeSpan RssCacheFor = TimeSpan.FromMinutes(10);
    private static readonly Regex FimRegex = new(@"Fim\s*</th>\s*<td>\s*([^<]+)<", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly TimeZoneInfo Brasilia = ResolveBrasilia();

    private static (DateTime FetchedAtUtc, IReadOnlyList<RssItem> Items)? _rss;
    private static readonly ConcurrentDictionary<string, CapAlert?> CapCache = new();

    private readonly HttpClient _httpClient;
    private readonly ILogger<InmetAvisosConnector> _logger;

    public InmetAvisosConnector(HttpClient httpClient, ILogger<InmetAvisosConnector> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public string SourceCode => ExternalDataSourceCatalog.InmetAvisos;

    public bool GroupNewItems => false;

    public async Task<IReadOnlyList<ExternalAlert>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var items = await LoadRssAsync(now, cancellationToken);
        var alerts = new List<ExternalAlert>();
        var unread = 0;
        foreach (var item in items.Where(i => i.EndsAtUtc is null || i.EndsAtUtc > now))
        {
            var (read, cap) = await LoadCapAsync(item.Link, cancellationToken);
            if (!read)
                unread++;
            if (cap is null || cap.ExpiresAtUtc <= now || !Touches(cap, territory, defaultRadiusKm))
                continue;
            alerts.Add(ToAlert(item.Id, cap));
        }

        // Limpa do cache os CAP vencidos.
        foreach (var key in CapCache.Where(kv => kv.Value is null || kv.Value.ExpiresAtUtc < now - TimeSpan.FromDays(1)).Select(kv => kv.Key).ToList())
            CapCache.TryRemove(key, out _);

        if (unread > 0)
            throw new PartialAlertsFetchException(alerts, $"INMET: {unread} notice(s) could not be read.");
        return alerts;
    }

    /// <summary>Um item do RSS: id, link do CAP e o fim do aviso (quando o RSS informa).</summary>
    public sealed record RssItem(string Id, string Link, DateTime? EndsAtUtc);

    /// <summary>O que o Arah usa de um CAP do INMET.</summary>
    public sealed record CapAlert(
        string MsgType,
        string Event,
        string Severity,
        string? Headline,
        string? Description,
        string? Instruction,
        DateTime? OnsetUtc,
        DateTime ExpiresAtUtc,
        IReadOnlyList<IReadOnlyList<AlertPoint>> Polygons);

    /// <summary>Lê o RSS de avisos (separado para teste).</summary>
    public static IReadOnlyList<RssItem> ParseRss(string xml)
    {
        var doc = XDocument.Parse(xml);
        var items = new List<RssItem>();
        foreach (var item in doc.Descendants("item"))
        {
            var link = (item.Element("link")?.Value ?? item.Element("guid")?.Value)?.Trim();
            if (string.IsNullOrWhiteSpace(link))
                continue;
            var id = link.TrimEnd('/').Split('/').Last();
            DateTime? ends = null;
            var match = FimRegex.Match(item.Element("description")?.Value ?? string.Empty);
            if (match.Success && DateTime.TryParse(match.Groups[1].Value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var fim))
                ends = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fim, DateTimeKind.Unspecified), Brasilia);
            items.Add(new RssItem(id, link, ends));
        }

        return items;
    }

    /// <summary>Lê um CAP 1.2 do INMET (separado para teste). Nulo se não for um alerta.</summary>
    public static CapAlert? ParseCap(string xml)
    {
        var doc = XDocument.Parse(xml);
        var alert = doc.Root;
        if (alert is null || alert.Name != Cap + "alert")
            return null;

        var info = alert.Element(Cap + "info");
        if (info is null)
            return null;

        string? Text(XElement parent, string name) => parent.Element(Cap + name)?.Value?.Trim() is { Length: > 0 } v ? v : null;
        DateTime? Time(string name) =>
            Text(info, name) is { } v && DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t.UtcDateTime : null;

        var expires = Time("expires");
        if (expires is null)
            return null;

        var polygons = info.Elements(Cap + "area")
            .SelectMany(area => area.Elements(Cap + "polygon"))
            .Select(p => ParsePolygon(p.Value))
            .Where(p => p.Count >= 3)
            .ToList();

        return new CapAlert(
            Text(alert, "msgType") ?? "Alert",
            Text(info, "event") ?? "Aviso",
            Text(info, "severity") ?? string.Empty,
            Text(info, "headline"),
            Text(info, "description"),
            Text(info, "instruction"),
            Time("onset"),
            expires.Value,
            polygons);
    }

    /// <summary>Cancelamento: vem sem os detalhes do aviso, e é para vir assim.</summary>
    public static bool IsCancellation(string xml) =>
        XDocument.Parse(xml).Root is { } root
        && root.Name == Cap + "alert"
        && string.Equals(root.Element(Cap + "msgType")?.Value.Trim(), "Cancel", StringComparison.OrdinalIgnoreCase);

    /// <summary>"lat,lon lat,lon ..." do CAP.</summary>
    public static IReadOnlyList<AlertPoint> ParsePolygon(string value)
    {
        var points = new List<AlertPoint>();
        foreach (var pair in value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split(',');
            if (parts.Length == 2
                && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
                points.Add(new AlertPoint(lat, lon));
        }

        return points;
    }

    /// <summary>O aviso vale para o território: o centro ou algum ponto do contorno cai na área, ou a área cai no território.</summary>
    public static bool Touches(CapAlert cap, Territory territory, double defaultRadiusKm)
    {
        if (!string.Equals(cap.MsgType, "Alert", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(cap.MsgType, "Update", StringComparison.OrdinalIgnoreCase))
            return false;

        foreach (var polygon in cap.Polygons)
        {
            var asBoundary = polygon.Select(p => new TerritoryBoundaryPoint(p.Latitude, p.Longitude)).ToList();
            if (TerritoryGeometry.IsInsidePolygon(asBoundary, territory.Latitude, territory.Longitude))
                return true;
            if (territory.BoundaryPolygon is { Count: >= 3 } boundary
                && boundary.Any(b => TerritoryGeometry.IsInsidePolygon(asBoundary, b.Latitude, b.Longitude)))
                return true;
            if (polygon.Any(p => TerritoryGeometry.Contains(territory, p.Latitude, p.Longitude, defaultRadiusKm)))
                return true;
        }

        return false;
    }

    private static ExternalAlert ToAlert(string id, CapAlert cap)
    {
        var title = $"Aviso de {cap.Event.ToLowerInvariant()}"
                    + (string.IsNullOrWhiteSpace(cap.Severity) ? string.Empty : $" — {Severity(cap.Severity)}");
        var text = string.Join("\n\n", new[] { cap.Description, cap.Instruction }.Where(t => !string.IsNullOrWhiteSpace(t)));
        if (string.IsNullOrWhiteSpace(text))
            text = cap.Headline ?? title;
        var expiresLocal = TimeZoneInfo.ConvertTimeFromUtc(cap.ExpiresAtUtc, Brasilia);
        text += string.Create(CultureInfo.InvariantCulture, $"\n\nVálido até {expiresLocal:dd/MM} às {expiresLocal:HH:mm}.");
        // O aviso vale para o território inteiro: o pin fica no centro dele.
        return new ExternalAlert($"inmet:{id}", title, text, cap.ExpiresAtUtc, Array.Empty<AlertPoint>(), SeverityCode(cap.Severity));
    }

    /// <summary>Grau do aviso nos nomes do Arah; nulo quando o INMET manda algo desconhecido.</summary>
    public static string? SeverityCode(string severity) => severity.ToLowerInvariant() switch
    {
        "minor" or "moderate" => OfficialAlertSeverity.Watch,
        "severe" => OfficialAlertSeverity.Warning,
        "extreme" => OfficialAlertSeverity.Emergency,
        _ => null
    };

    /// <summary>Grau do aviso em palavras (CAP: Minor, Moderate, Severe, Extreme).</summary>
    private static string Severity(string severity) => severity.ToLowerInvariant() switch
    {
        "minor" or "moderate" => "perigo potencial",
        "severe" => "perigo",
        "extreme" => "grande perigo",
        _ => severity
    };

    private async Task<IReadOnlyList<RssItem>> LoadRssAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (_rss is { } cached && nowUtc - cached.FetchedAtUtc < RssCacheFor)
            return cached.Items;

        using var response = await _httpClient.GetAsync("avisos/rss", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("INMET avisos RSS HTTP {StatusCode}", response.StatusCode);
            throw new HttpRequestException($"INMET RSS returned HTTP {(int)response.StatusCode}.");
        }

        var items = ParseRss(await response.Content.ReadAsStringAsync(cancellationToken));
        _rss = (nowUtc, items);
        return items;
    }

    /// <summary>O CAP do aviso e se deu para lê-lo (nulo e lido = cancelamento, que não vira alerta).</summary>
    private async Task<(bool Read, CapAlert? Cap)> LoadCapAsync(string link, CancellationToken cancellationToken)
    {
        if (CapCache.TryGetValue(link, out var cached))
            return (true, cached);

        try
        {
            using var response = await _httpClient.GetAsync(link, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("INMET CAP HTTP {StatusCode} for {Link}", response.StatusCode, link);
                return (false, null); // tenta de novo na próxima execução
            }

            var xml = await response.Content.ReadAsStringAsync(cancellationToken);
            var cap = ParseCap(xml);
            if (cap is null && !IsCancellation(xml))
            {
                // Sem o trecho com prazo e área não dá para saber se o aviso vale aqui: não conta como conferido.
                _logger.LogWarning("INMET CAP without readable info in {Link}", link);
                return (false, null);
            }

            CapCache[link] = cap;
            return (true, cap);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Conexão caída ou tempo esgotado num aviso não derruba os que já foram lidos.
            _logger.LogWarning(ex, "INMET CAP unreachable: {Link}", link);
            return (false, null);
        }
        catch (System.Xml.XmlException ex)
        {
            _logger.LogWarning(ex, "INMET CAP inválido em {Link}", link);
            return (false, null);
        }
    }

    private static TimeZoneInfo ResolveBrasilia()
    {
        foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasília", "Brasília");
    }
}
