namespace Arah.Api.Contracts.Users;

/// <summary>Um post em Salvos.</summary>
public sealed record SavedPostResponse(
    Guid PostId,
    Guid TerritoryId,
    string Title,
    string? AuthorName,
    DateTime SavedAtUtc);

public sealed record ListSavedPostsResponse(IReadOnlyList<SavedPostResponse> Items);
