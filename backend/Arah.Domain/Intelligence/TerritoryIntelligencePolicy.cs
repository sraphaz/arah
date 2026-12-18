namespace Arah.Domain.Intelligence;

/// <summary>Categoria de sinal conhecida pela política, com o padrão do modelo TI-0.</summary>
/// <param name="Key">Chave normalizada (a que o normalizador grava no sinal).</param>
/// <param name="OnByDefault">Ligada no território que ainda não ajustou a política (MVP: clima e desastre).</param>
/// <param name="NeverAutoPublish">Nunca publica sem revisão humana, mesmo se pedirem (deslocamento, saúde, notícias).</param>
public sealed record IntelligenceCategory(string Key, bool OnByDefault, bool NeverAutoPublish);

/// <summary>
/// Política de inteligência do território (modelo em docs/backlog-api/TI0-POLITICA-PUBLICACAO-MODELO.md):
/// quais categorias entram, a nota mínima para ir à fila, o prazo da curadoria, a gravidade mínima para
/// avisar as pessoas e as categorias que publicam sem revisão. Não mexe na entidade Territory.
/// </summary>
public sealed record TerritoryIntelligencePolicy(
    Guid TerritoryId,
    IReadOnlyList<string> EnabledCategories,
    int ReviewThreshold,
    int ReviewSlaMinutes,
    string MinNotifySeverity,
    IReadOnlyList<string> AutoPublishCategories,
    DateTime? UpdatedAtUtc = null,
    Guid? UpdatedByUserId = null)
{
    /// <summary>Política ainda não gravada (usa o modelo).</summary>
    public bool IsDefault => UpdatedAtUtc is null;

    public bool IsCategoryEnabled(string category) =>
        EnabledCategories.Contains(category, StringComparer.OrdinalIgnoreCase);

    public bool AutoPublishes(string category) =>
        IsCategoryEnabled(category)
        && AutoPublishCategories.Contains(category, StringComparer.OrdinalIgnoreCase)
        && !IntelligencePolicyRules.NeverAutoPublish(category);

    /// <summary>Avisa as pessoas (notificação) a partir desta gravidade; abaixo, só feed e mapa.</summary>
    public bool Notifies(string severity) =>
        IntelligencePolicyRules.SeverityRank(severity) >= IntelligencePolicyRules.SeverityRank(MinNotifySeverity);
}

/// <summary>Mudança da política, só acrescentada (quem, quando, o antes e o depois em JSON).</summary>
public sealed record IntelligencePolicyChange(Guid Id, Guid TerritoryId, Guid ChangedByUserId, DateTime ChangedAtUtc, string BeforeJson, string AfterJson);

public static class IntelligencePolicyRules
{
    /// <summary>Categorias conhecidas, na ordem em que aparecem na tela.</summary>
    public static readonly IReadOnlyList<IntelligenceCategory> Catalog = new[]
    {
        new IntelligenceCategory("clima", OnByDefault: true, NeverAutoPublish: false),
        new IntelligenceCategory("desastre", OnByDefault: true, NeverAutoPublish: false),
        new IntelligenceCategory("infraestrutura", OnByDefault: false, NeverAutoPublish: false),
        new IntelligenceCategory("deslocamento", OnByDefault: false, NeverAutoPublish: true),
        new IntelligenceCategory("saude", OnByDefault: false, NeverAutoPublish: true),
        new IntelligenceCategory("noticias", OnByDefault: false, NeverAutoPublish: true),
        new IntelligenceCategory("outros", OnByDefault: false, NeverAutoPublish: true),
    };

    public static readonly IReadOnlyList<string> Severities = new[] { "info", "watch", "warning", "emergency" };

    public const int MinSlaMinutes = 15;
    public const int MaxSlaMinutes = 24 * 60;

    public static int SeverityRank(string? severity) =>
        severity?.ToLowerInvariant() switch { "emergency" => 3, "warning" => 2, "watch" => 1, _ => 0 };

    /// <summary>Categorias sensíveis nunca publicam sozinhas; desconhecidas também não.</summary>
    public static bool NeverAutoPublish(string category) =>
        Catalog.FirstOrDefault(c => string.Equals(c.Key, category, StringComparison.OrdinalIgnoreCase)) is not { NeverAutoPublish: false };

    /// <summary>O modelo do piloto: clima e desastre ligados, nota 40, prazo de 60 min, avisa a partir de "alerta", sem autopublicação.</summary>
    public static TerritoryIntelligencePolicy Default(Guid territoryId, int reviewThreshold = 40, int reviewSlaMinutes = 60, IEnumerable<string>? autoPublish = null)
    {
        var enabled = Catalog.Where(c => c.OnByDefault).Select(c => c.Key).ToList();
        var auto = (autoPublish ?? Array.Empty<string>())
            .Select(c => c.ToLowerInvariant())
            .Where(c => enabled.Contains(c) && !NeverAutoPublish(c))
            .Distinct().ToList();
        return new TerritoryIntelligencePolicy(territoryId, enabled, Math.Clamp(reviewThreshold, 0, 100),
            Math.Clamp(reviewSlaMinutes, MinSlaMinutes, MaxSlaMinutes), "warning", auto);
    }

    /// <summary>Confere uma política pedida; devolve o motivo da recusa ou null.</summary>
    public static string? Validate(IReadOnlyCollection<string> enabledCategories, int reviewThreshold, int reviewSlaMinutes,
        string minNotifySeverity, IReadOnlyCollection<string> autoPublishCategories)
    {
        foreach (var c in enabledCategories.Concat(autoPublishCategories))
            if (!Catalog.Any(k => string.Equals(k.Key, c, StringComparison.OrdinalIgnoreCase)))
                return $"categoria desconhecida: {c}";
        if (reviewThreshold is < 0 or > 100) return "nota mínima fora de 0 a 100";
        if (reviewSlaMinutes is < MinSlaMinutes or > MaxSlaMinutes) return $"prazo da curadoria fora de {MinSlaMinutes} a {MaxSlaMinutes} minutos";
        if (!Severities.Contains(minNotifySeverity?.ToLowerInvariant())) return "gravidade mínima inválida";
        foreach (var c in autoPublishCategories)
        {
            if (NeverAutoPublish(c)) return $"a categoria {c} nunca publica sem revisão humana";
            if (!enabledCategories.Contains(c, StringComparer.OrdinalIgnoreCase)) return $"a categoria {c} precisa estar ligada para publicar sozinha";
        }

        return null;
    }
}
