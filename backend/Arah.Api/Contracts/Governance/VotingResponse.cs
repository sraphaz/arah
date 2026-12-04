namespace Arah.Api.Contracts.Governance;

public sealed record VotingResponse(
    Guid Id,
    Guid TerritoryId,
    Guid CreatedByUserId,
    string Type,
    string Title,
    string Description,
    IReadOnlyList<string> Options,
    string Visibility,
    string Status,
    DateTime? StartsAtUtc,
    DateTime? EndsAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<VotingCandidateResponse> Candidates);

/// <summary>Candidato de uma eleição: o nome na cédula (a opção de voto), a pessoa e a proposta.</summary>
public sealed record VotingCandidateResponse(string Name, Guid UserId, string? Pitch);
