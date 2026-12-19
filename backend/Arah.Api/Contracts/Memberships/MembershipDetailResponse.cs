namespace Arah.Api.Contracts.Memberships;

public sealed record MembershipDetailResponse(
    Guid Id,
    Guid UserId,
    Guid TerritoryId,
    string Role,
    string ResidencyVerification,
    DateTime? LastGeoVerifiedAtUtc,
    DateTime? LastDocumentVerifiedAtUtc,
    DateTime CreatedAtUtc,
    bool IsCurator = false
);

public sealed record MyMembershipsResponse(
    IReadOnlyList<MembershipDetailResponse> Memberships
);
