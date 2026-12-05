namespace Arah.Application.Interfaces;

/// <summary>Identidade conferida junto ao provedor (assinatura, emissor, público e validade).</summary>
public sealed record VerifiedExternalIdentity(string Subject, string? Email, bool EmailVerified);

/// <summary>
/// Confere o token de identidade emitido pelo provedor de login social (Firebase Authentication).
/// Sem isso, qualquer pessoa que soubesse o identificador de outra entraria na conta dela.
/// </summary>
public interface IExternalIdentityVerifier
{
    /// <summary>Há projeto configurado para conferir tokens.</summary>
    bool IsConfigured { get; }

    /// <summary>Identidade conferida, ou <c>null</c> se o token for inválido, vencido ou de outro projeto.</summary>
    Task<VerifiedExternalIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken);
}
