using System.Globalization;
using System.Text.Json;
using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;

namespace Arah.Infrastructure.Intelligence.Providers.WorldMonitor;

/// <summary>
/// Converte as respostas do World Monitor (formato dos contratos em <c>docs/contracts/world-monitor</c>)
/// em rascunhos comuns. Aceita a lista de <c>events</c> (desastres) e de <c>observations</c> (clima);
/// geometria Polygon usa o <c>bbox</c> (ou o calcula), Point vira uma área de um ponto.
/// </summary>
public static class WorldMonitorMapper
{
    public const string AttributionPrefix = "dados via World Monitor";

    public static SignalBatch Map(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var drafts = new List<SignalDraft>();
        var sources = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        // Raiz que não é objeto ([] ou null): fora do formato combinado.
        if (root.ValueKind != JsonValueKind.Object)
            return new SignalBatch(Array.Empty<SignalDraft>(), AttributionPrefix, "a resposta não é um objeto JSON (o formato pode ter mudado)");

        var rootAttribution = Str(root, "attributionText");
        var anyList = false;
        foreach (var listName in new[] { "events", "observations" })
        {
            if (!root.TryGetProperty(listName, out var list) || list.ValueKind != JsonValueKind.Array) continue;
            anyList = true;
            foreach (var item in list.EnumerateArray())
            {
                // Item malformado não derruba o lote: vira um rascunho sem id, que a ingestão conta como rejeitado.
                var draft = (item.ValueKind == JsonValueKind.Object ? TryMapItem(item) : null) ?? Malformed;
                // Atribuição da própria fonte do item; a da resposta só quando o item não diz a fonte.
                draft = draft with
                {
                    Attribution = draft.SourceName is { } src
                        ? $"{AttributionPrefix} · fonte: {src}"
                        : rootAttribution ?? AttributionPrefix,
                };
                drafts.Add(draft);
                if (!string.IsNullOrWhiteSpace(draft.SourceName)) sources.Add(draft.SourceName!);
            }
        }

        // Texto canônico (attribution.md): "dados via World Monitor · fonte: {SourceName}".
        var attribution = sources.Count > 0
            ? $"{AttributionPrefix} · fonte: {string.Join(", ", sources)}"
            : rootAttribution ?? AttributionPrefix;
        // Sem nenhuma das listas combinadas, a resposta mudou de formato: avisa em vez de parecer "nada novo".
        var warning = anyList ? null : "resposta sem a lista 'events' nem 'observations' (o formato pode ter mudado)";
        return new SignalBatch(drafts, attribution, warning);
    }

    public static ProviderHealth MapHealth(string json, DateTime nowUtc)
    {
        using var doc = JsonDocument.Parse(json);
        var status = (Str(doc.RootElement, "status") ?? "").ToUpperInvariant();
        var mapped = status switch
        {
            "HEALTHY" => ProviderHealthStatus.Healthy,
            "WARNING" or "DEGRADED" => ProviderHealthStatus.Degraded,
            _ => ProviderHealthStatus.Unhealthy,
        };
        return new ProviderHealth(mapped, status.Length == 0 ? "sem status" : status, nowUtc);
    }

    /// <summary>Rascunho de um item que não pôde ser lido (o normalizador recusa por falta de id).</summary>
    private static readonly SignalDraft Malformed =
        new(string.Empty, null, null, null, null, null, null, null, null, null, null, null, null, null, null);

    private static SignalDraft? TryMapItem(JsonElement item)
    {
        try
        {
            return MapItem(item);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static SignalDraft MapItem(JsonElement item)
    {
        // Sem id o rascunho segue (vazio) para ser contado como rejeitado na ingestão.
        var id = Str(item, "externalId") ?? string.Empty;

        double[]? bbox = null;
        string? geometryJson = null;
        if (item.TryGetProperty("geometry", out var geometry) && geometry.ValueKind == JsonValueKind.Object)
        {
            geometryJson = geometry.GetRawText();
            bbox = BoundingBox(geometry);
        }

        double? confidence = null;
        if (item.TryGetProperty("confidence", out var conf))
        {
            if (conf.ValueKind == JsonValueKind.Number) confidence = conf.GetDouble();
            else if (conf.ValueKind == JsonValueKind.Object && conf.TryGetProperty("score", out var score) && score.ValueKind == JsonValueKind.Number)
                confidence = score.GetDouble();
        }

        var hints = item.TryGetProperty("placeHints", out var ph) && ph.ValueKind == JsonValueKind.Array
            ? ph.EnumerateArray().Where(h => h.ValueKind == JsonValueKind.String).Select(h => h.GetString()!).ToList()
            : null;

        string? url = null;
        if (item.TryGetProperty("urls", out var urls) && urls.ValueKind == JsonValueKind.Object)
            url = Str(urls, "source");

        return new SignalDraft(
            id,
            Str(item, "category"),
            Str(item, "hazard"),
            Str(item, "severity"),
            Str(item, "title"),
            Str(item, "summary"),
            Str(item, "sourceName"),
            url,
            confidence,
            bbox,
            geometryJson,
            hints,
            Date(item, "publishedAt"),
            Date(item, "startsAt"),
            Date(item, "expiresAt"));
    }

    /// <summary>bbox informado, ou o mínimo que cobre as coordenadas (Point vira um ponto).</summary>
    private static double[]? BoundingBox(JsonElement geometry)
    {
        if (geometry.TryGetProperty("bbox", out var bbox) && bbox.ValueKind == JsonValueKind.Array && bbox.GetArrayLength() == 4)
            return bbox.EnumerateArray().All(v => v.ValueKind == JsonValueKind.Number)
                ? bbox.EnumerateArray().Select(v => v.GetDouble()).ToArray()
                : null; // bbox com valor que não é número: sem área (o normalizador recusa)

        if (!geometry.TryGetProperty("coordinates", out var coords)) return null;
        double w = double.MaxValue, s = double.MaxValue, e = double.MinValue, n = double.MinValue;
        var any = false;
        void Walk(JsonElement el)
        {
            if (el.ValueKind != JsonValueKind.Array) return;
            if (el.GetArrayLength() >= 2 && el[0].ValueKind == JsonValueKind.Number && el[1].ValueKind == JsonValueKind.Number)
            {
                var lon = el[0].GetDouble(); var lat = el[1].GetDouble();
                w = Math.Min(w, lon); e = Math.Max(e, lon); s = Math.Min(s, lat); n = Math.Max(n, lat);
                any = true;
                return;
            }
            foreach (var child in el.EnumerateArray()) Walk(child);
        }
        Walk(coords);
        return any ? new[] { w, s, e, n } : null;
    }

    private static string? Str(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()
            : null;

    private static DateTimeOffset? Date(JsonElement el, string name) =>
        Str(el, name) is { } s && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
            ? d
            : null;
}
