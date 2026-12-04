namespace Arah.Modules.Moderation.Domain.Moderation;

/// <summary>O que foi denunciado. Gravado como número: novos valores não pedem migração.</summary>
public enum ReportTargetType
{
    Post = 0,
    User = 1,

    /// <summary>Pedido, oferta ("ofereço") ou troca das Demandas.</summary>
    Demand = 2,

    /// <summary>Anúncio de hospedagem.</summary>
    StayListing = 3,

    /// <summary>Rodada de compra coletiva.</summary>
    GroupBuy = 4,

    /// <summary>Pedido de entrega.</summary>
    Delivery = 5
}
