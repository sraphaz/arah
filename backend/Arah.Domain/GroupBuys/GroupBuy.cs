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

/// <summary>De quanto em quanto tempo a compra se repete. O valor é o intervalo em dias, sempre em semanas cheias.</summary>
public enum GroupBuyRecurrence
{
    None = 0,
    Weekly = 7,
    Biweekly = 14,
    EveryFourWeeks = 28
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
    public const int MaxPickupLength = 160;

    /// <summary>Tempo mínimo que a próxima rodada fica aberta quando a anterior é fechada com atraso.</summary>
    public static readonly TimeSpan MinNextRoundWindow = TimeSpan.FromDays(2);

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
        DateTime updatedAtUtc,
        GroupBuyRecurrence recurrence = GroupBuyRecurrence.None,
        Guid? nextRoundId = null,
        IReadOnlyList<string>? items = null,
        IReadOnlyList<string>? nextItemOptions = null,
        string? pickup = null,
        Guid? storeItemId = null)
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
        pickup = NormalizePickup(pickup);
        if (pickup?.Length > MaxPickupLength)
            throw new ArgumentException($"Pickup must have at most {MaxPickupLength} characters.", nameof(pickup));
        if (goalQuantity < 1)
            throw new ArgumentException("Goal must be at least 1.", nameof(goalQuantity));
        if (tiers is null || tiers.Count == 0 || tiers.Count > MaxTiers)
            throw new ArgumentException($"Between 1 and {MaxTiers} price tiers are required.", nameof(tiers));

        if (!Enum.IsDefined(recurrence))
            throw new ArgumentException("Unknown recurrence.", nameof(recurrence));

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
        Recurrence = recurrence;
        NextRoundId = nextRoundId;
        Items = items ?? Array.Empty<string>();
        NextItemOptions = nextItemOptions ?? Array.Empty<string>();
        Pickup = pickup;
        StoreItemId = storeItemId;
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

    /// <summary>Se a compra se repete: ao fechar uma rodada, a próxima abre com as mesmas condições.</summary>
    public GroupBuyRecurrence Recurrence { get; private set; }

    /// <summary>A rodada aberta quando esta foi fechada (null se não abriu nenhuma).</summary>
    public Guid? NextRoundId { get; private set; }

    /// <summary>O que vem nesta rodada, escolhido na votação da anterior (vazia se não houve).</summary>
    public IReadOnlyList<string> Items { get; }

    /// <summary>O que pode vir na próxima rodada, para quem entrou votar (vazia se não há votação).</summary>
    public IReadOnlyList<string> NextItemOptions { get; private set; }

    /// <summary>
    /// Onde e quando retirar o que foi comprado (null se ainda não foi dito). Pode ser a casa de alguém: só quem
    /// organizou e quem entrou veem.
    /// </summary>
    public string? Pickup { get; private set; }

    /// <summary>O produto do catálogo de produtores que esta compra junta gente para comprar (null se não há).</summary>
    public Guid? StoreItemId { get; }

    /// <summary>Quem entrou pode votar: há opções e a compra vai se repetir.</summary>
    public bool HasNextItemsVote => Recurrence != GroupBuyRecurrence.None && NextItemOptions.Count > 0;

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

    /// <summary>Muda ou para a repetição enquanto a rodada está aberta. Devolve se mudou.</summary>
    public bool TrySetRecurrence(GroupBuyRecurrence recurrence, DateTime nowUtc)
    {
        if (Status != GroupBuyStatus.Open)
        {
            return false;
        }

        Recurrence = recurrence;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>
    /// Muda as opções da próxima rodada, ou tira a votação (lista vazia), com a rodada aberta. Só há o que
    /// votar numa compra que se repete. Devolve se mudou.
    /// </summary>
    public bool TrySetNextItemOptions(IReadOnlyList<string> options, DateTime nowUtc)
    {
        if (Status != GroupBuyStatus.Open || (options.Count > 0 && Recurrence == GroupBuyRecurrence.None))
        {
            return false;
        }

        NextItemOptions = options;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>O texto da retirada sem espaços sobrando; null se vier vazio.</summary>
    public static string? NormalizePickup(string? pickup) => string.IsNullOrWhiteSpace(pickup) ? null : pickup.Trim();

    /// <summary>Muda ou tira (null) a retirada, com a compra aberta ou já fechada; a cancelada não tem o que retirar. Devolve se mudou.</summary>
    public bool TrySetPickup(string? pickup, DateTime nowUtc)
    {
        if (Status == GroupBuyStatus.Cancelled)
        {
            return false;
        }

        Pickup = pickup;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    /// <summary>Apaga a retirada em qualquer andamento (exclusão da conta de quem organizou).</summary>
    public void ClearPickup() => Pickup = null;

    /// <summary>
    /// A próxima rodada, com as mesmas condições, sem ninguém dentro e com o prazo no mesmo dia da semana e hora.
    /// Se esta foi fechada com atraso, pula os prazos que deixariam menos de <see cref="MinNextRoundWindow"/>
    /// para entrar. Vem com os itens que <paramref name="participants"/> escolheram; sem votos, com os desta.
    /// Null se a compra não se repete.
    /// </summary>
    public GroupBuy? NextRound(Guid id, DateTime nowUtc, IReadOnlyList<GroupBuyParticipant> participants)
    {
        if (Recurrence == GroupBuyRecurrence.None)
        {
            return null;
        }

        var interval = TimeSpan.FromDays((int)Recurrence);
        var deadline = DeadlineUtc + interval;
        while (deadline < nowUtc + MinNextRoundWindow)
        {
            deadline += interval;
        }

        var chosen = GroupBuyItems.Choose(NextItemOptions, participants);
        return new GroupBuy(id, TerritoryId, OrganizerUserId, Title, Description, Unit, GoalQuantity, Tiers, deadline,
            GroupBuyStatus.Open, nowUtc, nowUtc, Recurrence, items: chosen.Count > 0 ? chosen : Items, nextItemOptions: NextItemOptions, pickup: Pickup,
            storeItemId: StoreItemId);
    }

    /// <summary>Guarda qual rodada abriu depois desta.</summary>
    public void LinkNextRound(Guid nextRoundId) => NextRoundId = nextRoundId;
}

/// <summary>Adesão de uma pessoa à compra coletiva, com a quantidade que ela quer.</summary>
public sealed record GroupBuyParticipant(Guid GroupBuyId, Guid UserId, int Quantity, DateTime JoinedAtUtc, DateTime UpdatedAtUtc)
{
    public const int MaxQuantity = 1000;

    /// <summary>O que a pessoa quer na próxima rodada (vazia se não votou).</summary>
    public IReadOnlyList<string> NextItemVotes { get; init; } = Array.Empty<string>();
}
