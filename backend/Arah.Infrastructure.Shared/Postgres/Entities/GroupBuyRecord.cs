using Arah.Domain.GroupBuys;

namespace Arah.Infrastructure.Shared.Postgres.Entities;

/// <summary>Compra coletiva (tabela group_buys, FASE17).</summary>
public sealed class GroupBuyRecord
{
    public Guid Id { get; set; }
    public Guid TerritoryId { get; set; }
    public Guid OrganizerUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int GoalQuantity { get; set; }

    /// <summary>Faixas de preço em JSON ([{minQuantity, priceCents}]).</summary>
    public string TiersJson { get; set; } = "[]";
    public DateTime DeadlineUtc { get; set; }
    public GroupBuyStatus Status { get; set; }
    public GroupBuyRecurrence Recurrence { get; set; }
    public Guid? NextRoundId { get; set; }

    /// <summary>O que vem nesta rodada, em JSON (["..."]).</summary>
    public string ItemsJson { get; set; } = "[]";

    /// <summary>O que pode vir na próxima rodada, em JSON (["..."]).</summary>
    public string NextItemOptionsJson { get; set; } = "[]";

    /// <summary>Onde e quando retirar; null se ainda não foi dito.</summary>
    public string? Pickup { get; set; }

    /// <summary>Produto do catálogo de produtores; sem chave estrangeira, porque o produto pode sair do Mercado.</summary>
    public Guid? StoreItemId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Adesão a uma compra coletiva (tabela group_buy_participants, FASE17).</summary>
public sealed class GroupBuyParticipantRecord
{
    public Guid GroupBuyId { get; set; }
    public Guid UserId { get; set; }
    public int Quantity { get; set; }

    /// <summary>O que a pessoa quer na próxima rodada, em JSON (["..."]); null se não votou.</summary>
    public string? NextItemVotesJson { get; set; }
    public DateTime JoinedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
