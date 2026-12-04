namespace Arah.Api.Contracts.Governance;

public sealed record CreateVotingRequest(
    string Type,
    string Title,
    string Description,
    IReadOnlyList<string> Options,
    string Visibility,
    DateTime? StartsAtUtc,
    DateTime? EndsAtUtc,
    IReadOnlyList<VotingCandidateRequest>? Candidates = null);

/// <summary>
/// Candidato de uma eleição (tipo <c>Election</c>): o nome na cédula, a pessoa
/// moradora que concorre e a proposta em uma linha (até 140 caracteres).
/// </summary>
public sealed record VotingCandidateRequest(string Name, Guid UserId, string? Pitch);
