using System.Security.Cryptography;
using System.Text;
using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;

namespace Arah.Application.Services.Intelligence;

/// <summary>
/// Converte o rascunho do provedor em <see cref="ExternalSignal"/>: confere geometria e campos
/// obrigatórios, limita tamanhos, padroniza categoria e severidade e calcula um hash de conteúdo
/// estável (o mesmo evento sempre dá o mesmo hash, venha da busca que vier).
/// </summary>
public static class SignalNormalizer
{
    public const int MaxTitle = 200;
    public const int MaxSummary = 1000;
    public const int MaxGeometryJson = 20_000;

    /// <summary>Tamanho da coluna do id externo: maior que isso é recusado (cortar juntaria ids diferentes).</summary>
    public const int MaxExternalId = 200;

    /// <summary>Severidades conhecidas (pt e en) para a escala comum.</summary>
    private static readonly Dictionary<string, string> Severities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["informativo"] = "info", ["info"] = "info", ["green"] = "info", ["verde"] = "info",
        ["atencao"] = "watch", ["atenção"] = "watch", ["watch"] = "watch", ["yellow"] = "watch", ["amarelo"] = "watch", ["orange"] = "watch", ["laranja"] = "watch",
        ["alerta"] = "warning", ["warning"] = "warning", ["red"] = "warning", ["vermelho"] = "warning",
        ["emergencia"] = "emergency", ["emergência"] = "emergency", ["emergency"] = "emergency", ["extreme"] = "emergency",
    };

    /// <summary>Normaliza; devolve null (com o motivo) quando o sinal não pode ser usado.</summary>
    public static ExternalSignal? Normalize(
        string providerKey, SignalDraft draft, string attribution, DateTime receivedAtUtc, out string? rejectedBecause)
    {
        rejectedBecause = null;
        var externalId = draft.ExternalId?.Trim();
        if (string.IsNullOrEmpty(externalId)) { rejectedBecause = "sem id externo"; return null; }
        if (externalId.Length > MaxExternalId) { rejectedBecause = "id externo longo demais"; return null; }

        var title = Clip(draft.Title, MaxTitle);
        if (title is null) { rejectedBecause = "sem título"; return null; }

        if (draft.BoundingBox is not { Length: 4 } b) { rejectedBecause = "sem área"; return null; }
        var area = new GeoBoundingBox(b[0], b[1], b[2], b[3]);
        if (!area.IsValid) { rejectedBecause = "área inválida"; return null; }

        var geometry = draft.GeometryJson?.Trim();
        if (geometry is { Length: > MaxGeometryJson }) geometry = null; // fica só a área

        var starts = draft.StartsAt?.UtcDateTime;
        var expires = draft.ExpiresAt?.UtcDateTime;
        if (starts is not null && expires is not null && expires < starts) { rejectedBecause = "termina antes de começar"; return null; }

        var category = (Clip(draft.Category, 40) ?? "outros").ToLowerInvariant();
        var hazard = Clip(draft.Hazard, 40)?.ToLowerInvariant();
        var severity = draft.Severity is { } s && Severities.TryGetValue(s.Trim(), out var mapped) ? mapped : "info";
        var confidence = draft.Confidence is { } c && !double.IsNaN(c) ? Math.Clamp(c, 0, 1) : (double?)null;
        var hints = (draft.PlaceHints ?? Array.Empty<string>())
            .Select(h => Clip(h, 80)).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToList();

        return new ExternalSignal(
            Guid.NewGuid(),
            providerKey,
            externalId,
            ContentHash(providerKey, externalId, category, hazard, title, starts, area),
            category,
            hazard,
            severity,
            title,
            Clip(draft.Summary, MaxSummary),
            Clip(draft.SourceName, 120),
            Clip(draft.SourceUrl, 500),
            Clip(draft.Attribution, 300) ?? Clip(attribution, 300) ?? providerKey,
            confidence,
            area,
            geometry,
            hints,
            draft.PublishedAt?.UtcDateTime,
            starts,
            expires,
            receivedAtUtc);
    }

    /// <summary>
    /// Hash do conteúdo que identifica o evento (não da busca): provedor, id, categoria, perigo, título,
    /// início e área arredondada. Cada campo vai com o tamanho na frente, para um separador dentro de um
    /// valor não juntar dois eventos diferentes; números em cultura invariante.
    /// </summary>
    public static string ContentHash(
        string providerKey, string externalId, string category, string? hazard, string title, DateTime? startsAtUtc, GeoBoundingBox area)
    {
        static string N(double v) => Math.Round(v, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        var fields = new[]
        {
            providerKey.ToLowerInvariant(), externalId, category, hazard ?? "", title.ToLowerInvariant(),
            startsAtUtc?.ToString("yyyy-MM-ddTHH:mmZ", System.Globalization.CultureInfo.InvariantCulture) ?? "",
            N(area.West), N(area.South), N(area.East), N(area.North),
        };
        var canonical = new StringBuilder();
        foreach (var f in fields)
            canonical.Append(f.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(':').Append(f).Append(';');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString()))).ToLowerInvariant();
    }

    private static string? Clip(string? value, int max)
    {
        var v = value?.Trim();
        if (string.IsNullOrEmpty(v)) return null;
        return v.Length <= max ? v : v[..max];
    }
}
