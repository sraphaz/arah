namespace Arah.Domain.Demands;

/// <summary>O que a pessoa procura: uma coisa ou um serviço.</summary>
public enum DemandKind
{
    Item = 1,
    Service = 2
}

/// <summary>
/// Sentido da publicação: "procuro" (pedido, os vizinhos oferecem), "ofereço" (oferta, os vizinhos
/// dizem que têm interesse) ou "troco" (troca sem dinheiro: diz o que dá e o que quer em troca; os
/// vizinhos propõem). O fluxo é o mesmo: quem publicou escolhe com quem combinar.
/// </summary>
public enum DemandDirection
{
    Need = 1,
    Offer = 2,

    /// <summary>Trocas comunitárias (FASE20): escambo, sem dinheiro.</summary>
    Trade = 3
}

/// <summary>Quem vê o pedido.</summary>
public enum DemandVisibility
{
    /// <summary>Qualquer membro do território (moradores e visitantes).</summary>
    Public = 1,

    /// <summary>Só moradores do território.</summary>
    ResidentsOnly = 2
}

/// <summary>Andamento do pedido.</summary>
public enum DemandStatus
{
    /// <summary>Aberto, recebendo ofertas.</summary>
    Active = 1,

    /// <summary>Quem pediu aceitou uma oferta; falta confirmar que foi atendido.</summary>
    Accepted = 2,

    /// <summary>Atendido.</summary>
    Fulfilled = 3,

    /// <summary>Cancelado por quem pediu.</summary>
    Cancelled = 4
}

/// <summary>Andamento de uma oferta.</summary>
public enum DemandOfferStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
    Withdrawn = 4
}
