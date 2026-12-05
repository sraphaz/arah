namespace Arah.Domain.Membership;

/// <summary>
/// Tipos de capacidades operacionais que podem ser atribuídas a um Membership.
/// Capacidades são territoriais e empilháveis.
/// </summary>
public enum MembershipCapabilityType
{
    /// <summary>
    /// Capacidade de curadoria - pode validar entidades e conteúdo do território.
    /// </summary>
    Curator = 1,

    /// <summary>
    /// Capacidade de moderação - pode moderar conteúdo e reports do território.
    /// </summary>
    Moderator = 2,

    /// <summary>
    /// Gestão financeira do território - vê saldo, receitas, despesas e repasses do território e ajusta a
    /// configuração de repasses. Nomeada pela curadoria; precisa ser moradora.
    /// </summary>
    FinancialManager = 3
}
