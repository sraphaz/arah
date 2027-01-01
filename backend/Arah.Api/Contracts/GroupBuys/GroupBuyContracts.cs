using Arah.Api.Contracts.Media;

namespace Arah.Api.Contracts.GroupBuys;

/// <summary>Faixa de preço: a partir de minQuantity unidades, cada unidade sai por priceCents.</summary>
public sealed record GroupBuyTierDto(int MinQuantity, long PriceCents);

/// <summary>
/// Abrir uma compra coletiva (só moradores). Recurrence: None (padrão), Weekly, Biweekly ou EveryFourWeeks. Pickup: onde
/// e quando retirar (opcional, até 160 letras); só quem entrar vê. StoreItemId: um produto à venda do catálogo de
/// produtores do território (opcional).
/// </summary>
public sealed record CreateGroupBuyRequest(
    Guid TerritoryId,
    string Title,
    string? Description,
    string Unit,
    int GoalQuantity,
    IReadOnlyList<GroupBuyTierDto>? Tiers,
    DateTime DeadlineUtc,
    string? Recurrence = null,
    string? Pickup = null,
    Guid? StoreItemId = null);

/// <summary>Mudar a repetição: None (para), Weekly, Biweekly ou EveryFourWeeks.</summary>
public sealed record SetGroupBuyRecurrenceRequest(string? Recurrence);

/// <summary>Onde e quando retirar, até 160 letras; vazio tira.</summary>
public sealed record SetGroupBuyPickupRequest(string? Pickup);

/// <summary>
/// Nomes de itens. Ao listar o que pode vir na próxima rodada: de 2 a 10, até 60 letras cada, ou vazio para tirar a
/// votação. Ao votar: os que a pessoa quer, ou vazio para tirar o voto.
/// </summary>
public sealed record GroupBuyItemsRequest(IReadOnlyList<string?>? Items);

/// <summary>Um item que pode vir na próxima rodada. Votes: quantas pessoas escolheram; Mine: se eu escolhi.</summary>
public sealed record GroupBuyNextItemResponse(string Name, int Votes, bool Mine);

/// <summary>A votação do que vem na próxima rodada, com quantas pessoas já votaram. Quem votou em quê não aparece.</summary>
public sealed record GroupBuyNextItemsResponse(IReadOnlyList<GroupBuyNextItemResponse> Options, int VoterCount);

/// <summary>Entrar ou mudar a quantidade.</summary>
public sealed record JoinGroupBuyRequest(int Quantity);

/// <summary>Quem organizou.</summary>
public sealed record GroupBuyPersonResponse(Guid UserId, string DisplayName);

/// <summary>
/// Uma compra coletiva como a pessoa vê. NextRoundId: a rodada que abriu quando esta fechou, se ela se repete. Items: o
/// que vem nesta rodada, escolhido na anterior. NextItems: a votação da próxima (null se não há). Pickup: onde
/// e quando retirar (null para quem não entrou nem organizou, ou se ainda não foi dito). Product: o produto do
/// catálogo ligado à compra (null se não há ou se ele saiu do catálogo).
/// </summary>
public sealed record GroupBuyResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Description,
    string Unit,
    int GoalQuantity,
    IReadOnlyList<GroupBuyTierDto> Tiers,
    DateTime DeadlineUtc,
    string Status,
    GroupBuyPersonResponse Organizer,
    int TotalQuantity,
    int ParticipantCount,
    GroupBuyTierDto? ReachedTier,
    GroupBuyTierDto? NextTier,
    bool IsOrganizer,
    int? MyQuantity,
    bool IsJoinable,
    IReadOnlyList<string> ParticipantNames,
    DateTime CreatedAtUtc,
    IReadOnlyList<MediaItemResponse>? Media = null,
    string Recurrence = "None",
    Guid? NextRoundId = null,
    IReadOnlyList<string>? Items = null,
    GroupBuyNextItemsResponse? NextItems = null,
    string? Pickup = null,
    GroupBuyProductResponse? Product = null);

/// <summary>O produto do catálogo de produtores e a loja que o vende.</summary>
public sealed record GroupBuyProductResponse(Guid ItemId, string Title, Guid StoreId, string StoreName);

/// <summary>Uma adesão (só quem organizou vê).</summary>
public sealed record GroupBuyParticipantResponse(Guid UserId, string DisplayName, int Quantity, DateTime JoinedAtUtc);

/// <summary>Detalhe: a compra e, para quem organizou, quem entrou.</summary>
public sealed record GroupBuyDetailResponse(GroupBuyResponse GroupBuy, IReadOnlyList<GroupBuyParticipantResponse> Participants);

/// <summary>Uma página de compras coletivas; <c>HasMore</c> diz se há próxima.</summary>
public sealed record ListGroupBuysResponse(IReadOnlyList<GroupBuyResponse> Items, bool HasMore);
