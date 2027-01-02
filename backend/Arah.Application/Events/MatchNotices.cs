using Arah.Application.Models;

namespace Arah.Application.Events;

/// <summary>
/// Avisos de que algo no território combina com uma oferta da pessoa. São convites, não respostas: a pessoa os desliga
/// em "Mercado e pedidos", e há um limite para não virarem ruído.
/// </summary>
public static class MatchNotices
{
    /// <summary>Um pedido combina com a oferta (FASE67).</summary>
    public const string Demand = "demand.match";

    /// <summary>Uma necessidade de projeto combina com a oferta (FASE65).</summary>
    public const string Project = "project.match";

    /// <summary>Quantos por pessoa em 24 horas, somando os dois tipos.</summary>
    public const int MaxPerDay = 3;

    public static bool Includes(string? kind) => kind is Demand or Project;

    /// <summary>
    /// Ainda cabe este aviso: a pessoa não chegou ao limite do dia e não tem outro, sem ler, do mesmo projeto. Conferido
    /// na entrega, e não ao criar: vários podem entrar na fila antes de o primeiro ser gravado.
    /// </summary>
    public static bool HasRoomFor(
        string kind, IReadOnlyDictionary<string, string>? data, IReadOnlyCollection<UserNotification> recent, DateTime nowUtc)
    {
        if (recent.Count(n => Includes(n.Kind) && n.CreatedAtUtc > nowUtc.AddDays(-1)) >= MaxPerDay) return false;
        if (kind != Project || data is null || !data.TryGetValue("projectId", out var projectId)) return true;
        return !recent.Any(n => n.Kind == Project && n.ReadAtUtc is null &&
            n.DataJson?.Contains(projectId, StringComparison.OrdinalIgnoreCase) == true);
    }
}
