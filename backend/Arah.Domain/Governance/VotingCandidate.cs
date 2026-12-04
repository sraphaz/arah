namespace Arah.Domain.Governance;

/// <summary>
/// Candidato numa eleição: a opção de voto (o nome que aparece na cédula) ligada
/// à pessoa que concorre e à proposta dela em uma linha.
/// </summary>
public sealed record VotingCandidate(string Option, Guid UserId, string? Pitch)
{
    /// <summary>Tamanho máximo da proposta.</summary>
    public const int MaxPitchLength = 140;
}
