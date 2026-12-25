using System.Globalization;
using System.Text;

namespace Arah.Application.Common;

/// <summary>
/// Palavras que caracterizam um texto curto (título de pedido, o que se quer numa troca), para achar o que combina
/// com o quê sem IA: minúsculas, sem acento, no singular e sem palavras de enchimento.
/// </summary>
public static class TitleKeywords
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "para", "com", "sem", "uma", "umas", "uns", "por", "pelo", "pela", "que", "dos", "das", "nos", "nas", "meu", "minha",
        "preciso", "precisa", "procuro", "procura", "quero", "alguem", "alguém", "ofereco", "ofereço", "tenho", "vendo", "faco",
        "faço", "servico", "serviço", "ajuda", "urgente", "favor", "casa", "aqui", "bairro", "demonstracao", "demonstração"
    };

    /// <param name="text">O texto.</param>
    /// <param name="minLength">Letras que uma palavra precisa ter (o padrão deixa de fora "mel" e "ovo").</param>
    public static IReadOnlySet<string> Of(string text, int minLength = 4)
    {
        var normalized = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return builder.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= minLength && !w.All(char.IsDigit))
            .Select(w => Singular(w, minLength))
            // Depois do singular: "bairros" vira "bairro", que é palavra de enchimento.
            .Where(w => !StopWords.Contains(w))
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Plural simples do português ("mudas" e "muda" contam juntos).</summary>
    private static string Singular(string word, int minLength) =>
        word.Length > minLength && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word;
}
