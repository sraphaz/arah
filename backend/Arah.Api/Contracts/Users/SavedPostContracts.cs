namespace Arah.Api.Contracts.Users;

/// <summary>Um post em Salvos.</summary>
public sealed record SavedPostResponse(
    Guid PostId,
    Guid TerritoryId,
    string Title,
    string? AuthorName,
    DateTime SavedAtUtc);

/// <summary>Uma página de Salvos; <c>HasMore</c> é true quando há próxima página.</summary>
public sealed record ListSavedPostsResponse(IReadOnlyList<SavedPostResponse> Items, bool HasMore);
