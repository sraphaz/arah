using System.Text.RegularExpressions;

namespace Arah.Bff.Services;

/// <summary>
/// Tira dos logs os valores da consulta: podem dizer onde a pessoa está, quando vai viajar ou o que procura. Ficam os
/// nomes, para diagnóstico, e os valores que só descrevem a página pedida.
/// </summary>
public static partial class LogRedaction
{
    private static readonly HashSet<string> SafeValues = new(StringComparer.OrdinalIgnoreCase) { "territoryId", "pageNumber", "pageSize", "scope" };

    /// <summary>Recebe a consulta ("?a=1&amp;b=2") ou uma URI inteira.</summary>
    public static string Query(string? value) =>
        string.IsNullOrEmpty(value) ? "" : Parameter().Replace(value, m => SafeValues.Contains(m.Groups[2].Value) ? m.Value : $"{m.Groups[1].Value}{m.Groups[2].Value}=***");

    [GeneratedRegex("([?&])([^=&#]*)=([^&#]*)")]
    private static partial Regex Parameter();
}
