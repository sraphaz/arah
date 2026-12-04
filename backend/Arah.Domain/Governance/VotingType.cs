namespace Arah.Domain.Governance;

/// <summary>
/// Tipos de votações comunitárias.
/// </summary>
public enum VotingType
{
    /// <summary>
    /// Priorização de temas (quais aparecem mais no feed).
    /// </summary>
    ThemePrioritization = 0,

    /// <summary>
    /// Regra de moderação (o que é permitido/não permitido).
    /// </summary>
    ModerationRule = 1,

    /// <summary>
    /// Caracterização do território (tags que descrevem).
    /// </summary>
    TerritoryCharacterization = 2,

    /// <summary>
    /// Feature flag territorial (quais funcionalidades estão ativas).
    /// </summary>
    FeatureFlag = 3,

    /// <summary>
    /// Política comunitária (regras de convivência).
    /// </summary>
    CommunityPolicy = 4,

    /// <summary>
    /// Eleição de representantes: cada opção é um candidato morador.
    /// </summary>
    Election = 5,

    /// <summary>
    /// Eleição de curadoria: cada opção é um candidato morador; ao fechar, os mais votados viram
    /// curadores (e, num território em fundação, confirma ou encerra a curadoria provisória).
    /// </summary>
    CuratorElection = 6
}

public static class VotingTypeExtensions
{
    /// <summary>Votação com candidatos moradores (eleição comum ou de curadoria).</summary>
    public static bool IsElection(this VotingType type) => type is VotingType.Election or VotingType.CuratorElection;
}
