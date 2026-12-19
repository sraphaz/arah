namespace Arah.Domain.Connections;

/// <summary>
/// Política de quem pode enviar solicitação de conexão ao usuário.
/// </summary>
public enum ConnectionRequestPolicy
{
    /// <summary>Qualquer pessoa pode me adicionar.</summary>
    Anyone = 0,

    /// <summary>Apenas moradores podem me adicionar.</summary>
    ResidentsOnly = 1,

    /// <summary>Apenas amigos de amigos: quem pede precisa ter ao menos uma conexão aceita em comum comigo.</summary>
    ConnectionsOnly = 2,

    /// <summary>Ninguém pode me adicionar.</summary>
    Disabled = 3
}
