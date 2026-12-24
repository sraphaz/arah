using Arah.Domain.Demands;

namespace Arah.Application.Models;

/// <summary>
/// Filtros de busca dos pedidos: categoria, prazo e valor. O que não for informado não filtra;
/// pedido sem prazo (ou sem valor) fica de fora quando esse filtro é usado.
/// </summary>
public sealed record DemandSearch(
    string? Category = null,
    DateTime? NeededFromUtc = null,
    DateTime? NeededUntilUtc = null,
    long? MinBudgetCents = null,
    long? MaxBudgetCents = null)
{
    public const int MaxNeededWithinDays = 365;

    /// <summary>
    /// Monta a busca a partir do que a pessoa informou. Devolve a busca (nula se não há filtro)
    /// ou o motivo de ela ser inválida.
    /// </summary>
    public static (DemandSearch? Search, string? Error) Create(
        string? category, int? neededWithinDays, long? minBudgetCents, long? maxBudgetCents, DateTime nowUtc)
    {
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        if (category is { Length: > Demand.MaxCategoryLength })
            return (null, $"category must have at most {Demand.MaxCategoryLength} characters.");
        if (neededWithinDays is < 1 or > MaxNeededWithinDays)
            return (null, $"neededWithinDays must be between 1 and {MaxNeededWithinDays}.");
        if (minBudgetCents is < 0 || maxBudgetCents is < 0)
            return (null, "Budget cannot be negative.");
        if (minBudgetCents > maxBudgetCents)
            return (null, "minBudgetCents cannot be greater than maxBudgetCents.");
        if (category is null && neededWithinDays is null && minBudgetCents is null && maxBudgetCents is null)
            return (null, null);

        // Só o que ainda não venceu. O app grava o prazo como o fim do dia escolhido, no fuso da pessoa.
        DateTime? from = neededWithinDays is null ? null : nowUtc;
        DateTime? until = neededWithinDays is null ? null : nowUtc.AddDays(neededWithinDays.Value);
        return (new DemandSearch(category, from, until, minBudgetCents, maxBudgetCents), null);
    }

    /// <summary>A mesma regra que o banco aplica, para quem filtra em memória.</summary>
    public bool Matches(Demand demand) =>
        (Category is null || string.Equals(demand.Category, Category, StringComparison.OrdinalIgnoreCase)) &&
        (NeededFromUtc is null || demand.NeededByUtc >= NeededFromUtc) &&
        (NeededUntilUtc is null || demand.NeededByUtc <= NeededUntilUtc) &&
        (MinBudgetCents is null || demand.BudgetCents >= MinBudgetCents) &&
        (MaxBudgetCents is null || demand.BudgetCents <= MaxBudgetCents);
}
