using Arah.Api.Contracts.Common;

namespace Arah.Api.Contracts.Users;

public sealed record UserActivityHistoryResponse(
    PagedResponse<UserPostActivityResponse> Posts,
    PagedResponse<UserEventActivityResponse> Events,
    PagedResponse<UserPurchaseActivityResponse> Purchases,
    PagedResponse<UserParticipationActivityResponse> Participations);

public sealed record UserPostActivityResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    string Type,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? EditedAtUtc,
    int EditCount);

public sealed record UserEventActivityResponse(
    Guid Id,
    Guid TerritoryId,
    string Title,
    DateTime StartsAtUtc,
    string Status,
    DateTime CreatedAtUtc);

/// <param name="AwaitingReceipt">A venda ainda espera "recebi o pedido" (ou o fim do prazo de reclamação).</param>
public sealed record UserPurchaseActivityResponse(
    Guid Id,
    Guid TerritoryId,
    decimal TotalAmount,
    string Currency,
    string Status,
    DateTime CreatedAtUtc,
    Guid? StoreId = null,
    string? StoreName = null,
    bool AwaitingReceipt = false);

public sealed record UserSaleActivityResponse(
    Guid Id,
    Guid TerritoryId,
    decimal TotalAmount,
    string Currency,
    string Status,
    DateTime CreatedAtUtc);

public sealed record UserParticipationActivityResponse(
    Guid EventId,
    Guid TerritoryId,
    string EventTitle,
    DateTime StartsAtUtc,
    string Status,
    DateTime CreatedAtUtc);
