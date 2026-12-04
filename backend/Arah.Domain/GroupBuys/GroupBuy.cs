namespace Arah.Domain.GroupBuys;

/// <summary>Andamento da compra coletiva.</summary>
public enum GroupBuyStatus
{
    /// <summary>Recebendo adesões até o prazo.</summary>
    Open = 1,

    /// <summary>O organizador fechou a compra com o preço da faixa alcançada.</summary>
    Confirmed = 2,

    /// <summary>O organizador desistiu.</summary>
    Cancelled = 3
}

/// <summary>Faixa de preço: a partir de <see cref="MinQuantity"/> unidades, o preço por unidade cai para <see cref="PriceCents"/>.</summary>
public sealed record GroupBuyTier(int MinQuantity, long PriceCents);

/// <summary>
/// Compra coletiva (FASE17): quanto mais gente entra, menor o preço. O organizador
/// define a meta, as faixas de preço e o prazo; os membros do território entram com
/// a quantidade que querem. O pagamento é combinado em reais com o organizador
/// (moeda territorial, quando existir, entra como opção).
/// </summary>
public sealed class GroupBuy
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxUnitLength = 30;
    public const int MaxTiers = 5;

    public GroupBuy(
        Guid id,
        Guid territoryId,
        Guid organizerUserId,
        string title,
        string description,
        string unit,
        int goalQuantity,
        IReadOnlyList<GroupBuyTier> tiers,
        DateTime deadlineUtc,
        GroupBuyStatus status,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (organizerUserId == Guid.Empty) throw new ArgumentException("Organizer is required.", nameof(organizerUserId));

        title = title?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        unit = unit?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > MaxTitleLength)
            throw new ArgumentException($"Title must have 1 to {MaxTitleLength} characters.", nameof(title));
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException($"Description must have at most {MaxDescriptionLength} characters.", nameof(description));
        if (unit.Length == 0 || unit.Length > MaxUnitLength)
            throw new ArgumentException($"Unit must have 1 to {MaxUnitLength} characters.", nameof(unit));
        if (goalQuantity < 1)
            throw new ArgumentException("Goal must be at least 1.", nameof(goalQuantity));
        if (tiers is null || tiers.Count == 0 || tiers.Count > MaxTiers)
            throw new ArgumentException($"Between 1 and {MaxTiers} price tiers are required.", nameof(tiers));

        var ordered = tiers.OrderBy(t => t.MinQuantity).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].MinQuantity < 1 || ordered[i].PriceCents < 0)
                throw new ArgumentException("Tiers need a minimum of at least 1 and a non-negative price.", nameof(tiers));
            if (i > 0 && ordered[i].MinQuantity == ordered[i - 1].MinQuantity)
                throw new ArgumentException("Tiers must have different minimums.", nameof(tiers));
            // Quanto mais gente, menor (ou igual) o preço.
            if (i > 0 && ordered[i].PriceCents > ordered[i - 1].PriceCents)
                throw new ArgumentException("Prices must not go up as the minimum grows.", nameof(tiers));
        }

        Id = id;
        TerritoryId = territoryId;
        OrganizerUserId = organizerUserId;
        Title = title;
        Description = description;
        Unit = unit;
        GoalQuantity = goalQuantity;
        Tiers = ordered;
        DeadlineUtc = deadlineUtc;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; }
    public Guid TerritoryId { get; }
    public Guid OrganizerUserId { get; }
    public string Title { get; }
    public string Description { get; }

    /// <summary>Unidade da meta e das adesões (ex.: "famílias", "kg", "placas").</summary>
    public string Unit { get; }

    /// <summary>Quantidade que fecha a compra (a meta).</summary>
    public int GoalQuantity { get; }

    /// <summary>Faixas de preço por quantidade total, da menor para a maior.</summary>
    public IReadOnlyList<GroupBuyTier> Tiers { get; }

    /// <summary>Até quando dá para entrar.</summary>
    public DateTime DeadlineUtc { get; }

    public GroupBuyStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Aceita adesões: aberta e dentro do prazo.</summary>
    public bool IsJoinable(DateTime nowUtc) => Status == GroupBuyStatus.Open && nowUtc < DeadlineUtc;

    /// <summary>Faixa alcançada com <paramref name="totalQuantity"/> (null se nem a primeira foi alcançada).</summary>
    public GroupBuyTier? ReachedTier(int totalQuantity) => Tiers.LastOrDefault(t => totalQuantity >= t.MinQuantity);

    /// <summary>Próxima faixa a alcançar, se houver.</summary>
    public GroupBuyTier? NextTier(int totalQuantity) => Tiers.FirstOrDefault(t => totalQuantity < t.MinQuantity);

    /// <summary>
    /// Vai para <paramref name="to"/> se o status atual for <paramref name="from"/> (troca atômica
    /// nos repositórios). Devolve se mudou.
    /// </summary>
    public bool TryMove(GroupBuyStatus from, GroupBuyStatus to, DateTime nowUtc)
    {
        if (Status != from)
        {
            return false;
        }

        Status = to;
        UpdatedAtUtc = nowUtc;
        return true;
    }
}

/// <summary>Adesão de uma pessoa à compra coletiva, com a quantidade que ela quer.</summary>
public sealed record GroupBuyParticipant(Guid GroupBuyId, Guid UserId, int Quantity, DateTime JoinedAtUtc, DateTime UpdatedAtUtc)
{
    public const int MaxQuantity = 1000;
}
