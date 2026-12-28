using Arah.Api.Contracts.Media;

namespace Arah.Api.Contracts.GroupBuys;

/// <summary>Faixa de preço: a partir de minQuantity unidades, cada unidade sai por priceCents.</summary>
public sealed record GroupBuyTierDto(int MinQuantity, long PriceCents);

/// <summary>Abrir uma compra coletiva (só moradores). Recurrence: None (padrão), Weekly, Biweekly ou EveryFourWeeks.</summary>
public sealed record CreateGroupBuyRequest(
    Guid TerritoryId,
    string Title,
    string? Description,
    string Unit,
    int GoalQuantity,
    IReadOnlyList<GroupBuyTierDto>? Tiers,
    DateTime DeadlineUtc,
    string? Recurrence = null);

/// <summary>Mudar a repetição: None (para), Weekly, Biweekly ou EveryFourWeeks.</summary>
public sealed record SetGroupBuyRecurrenceRequest(string? Recurrence);

/// <summary>Entrar ou mudar a quantidade.</summary>
public sealed record JoinGroupBuyRequest(int Quantity);

/// <summary>Quem organizou.</summary>
public sealed record GroupBuyPersonResponse(Guid UserId, string DisplayName);

/// <summary>Uma compra coletiva como a pessoa vê. NextRoundId: a rodada que abriu quando esta fechou, se ela se repete.</summary>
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
    Guid? NextRoundId = null);

/// <summary>Uma adesão (só quem organizou vê).</summary>
public sealed record GroupBuyParticipantResponse(Guid UserId, string DisplayName, int Quantity, DateTime JoinedAtUtc);

/// <summary>Detalhe: a compra e, para quem organizou, quem entrou.</summary>
public sealed record GroupBuyDetailResponse(GroupBuyResponse GroupBuy, IReadOnlyList<GroupBuyParticipantResponse> Participants);

/// <summary>Uma página de compras coletivas; <c>HasMore</c> diz se há próxima.</summary>
public sealed record ListGroupBuysResponse(IReadOnlyList<GroupBuyResponse> Items, bool HasMore);
