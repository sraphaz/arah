using Arah.Api.Contracts.Media;

namespace Arah.Api.Contracts.Demands;

/// <summary>
/// Abrir um pedido. Kind: Item | Service. Visibility: Public | ResidentsOnly. Direction: Need | Offer | Trade (troca: Wants
/// obrigatório, sem valor). Só para oferta (Offer): OfferMode Sell | Share | Lend | Donate | Commons (sem modo = Sell; só
/// Sell tem preço) e Conditions (condições de uso, até 500). Só para oferta de serviço: WeeklySlots (dias e horários, até 14).
/// </summary>
public sealed record CreateDemandRequest(
    Guid TerritoryId,
    string Kind,
    string Title,
    string? Description,
    string? Category,
    long? BudgetCents,
    DateTime? NeededByUtc,
    string? Visibility,
    string? Direction = null,
    string? Wants = null,
    string? OfferMode = null,
    string? Conditions = null,
    IReadOnlyList<WeeklySlotDto>? WeeklySlots = null);

/// <summary>
/// Um horário que se repete toda semana, na hora local do território. Day: Monday a Sunday; From e To: "HH:mm".
/// </summary>
public sealed record WeeklySlotDto(string Day, string From, string To);

/// <summary>Os novos dias e horários da oferta de serviço, no lugar dos anteriores; lista vazia tira todos.</summary>
public sealed record SetWeeklySlotsRequest(IReadOnlyList<WeeklySlotDto>? Slots);

/// <summary>Responder a um pedido. Sem preço = de graça ou a combinar.</summary>
public sealed record CreateDemandOfferRequest(string Message, long? PriceCents, string? Availability);

/// <summary>
/// Contraproposta de quem pediu para uma oferta em aberto: outro valor (só em pedidos), outro "quando" ou os dois.
/// O campo que vier null continua como está na oferta.
/// </summary>
public sealed record CreateCounterProposalRequest(long? PriceCents, string? Availability);

/// <summary>Contraproposta esperando a resposta de quem ofereceu; o Id vai na rota de aceitar ou recusar.</summary>
public sealed record DemandCounterProposalResponse(Guid Id, long? PriceCents, string? Availability);

/// <summary>Quem pediu.</summary>
public sealed record DemandPersonResponse(Guid UserId, string DisplayName);

/// <summary>Um pedido na lista (e no detalhe).</summary>
public sealed record DemandResponse(
    Guid Id,
    Guid TerritoryId,
    string Kind,
    string Title,
    string Description,
    string? Category,
    long? BudgetCents,
    DateTime? NeededByUtc,
    string Visibility,
    string Status,
    Guid? AcceptedOfferId,
    DemandPersonResponse CreatedBy,
    int OpenOfferCount,
    bool IsMine,
    string? MyOfferStatus,
    DateTime CreatedAtUtc,
    string Direction = "Need",
    IReadOnlyList<MediaItemResponse>? Media = null,
    string? Wants = null,
    string? OfferMode = null,
    string? Conditions = null,
    IReadOnlyList<WeeklySlotDto>? WeeklySlots = null);

/// <summary>Uma oferta (só quem pediu e quem ofereceu veem).</summary>
public sealed record DemandOfferResponse(
    Guid Id,
    Guid DemandId,
    DemandPersonResponse OfferedBy,
    string Message,
    long? PriceCents,
    string? Availability,
    string Status,
    bool IsMine,
    DateTime CreatedAtUtc,
    DemandCounterProposalResponse? Counter = null,
    IReadOnlyList<MediaItemResponse>? Media = null);

/// <summary>Detalhe do pedido com as ofertas que a pessoa pode ver.</summary>
public sealed record DemandDetailResponse(DemandResponse Demand, IReadOnlyList<DemandOfferResponse> Offers);

/// <summary>
/// Uma troca que combina com a minha. <c>Fit</c>: Both (serve para os dois lados), GivesWhatIWant (dá o que eu
/// quero) ou WantsWhatIGive (quer o que eu dou).
/// </summary>
public sealed record TradeMatchResponse(DemandResponse Trade, string Fit);

/// <summary>As trocas que combinam, as melhores primeiro.</summary>
public sealed record ListTradeMatchesResponse(IReadOnlyList<TradeMatchResponse> Items);

/// <summary>Uma página de pedidos; <c>HasMore</c> diz se há próxima.</summary>
public sealed record ListDemandsResponse(IReadOnlyList<DemandResponse> Items, bool HasMore);
