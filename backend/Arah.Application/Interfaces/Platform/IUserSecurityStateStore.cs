namespace Arah.Application.Interfaces;

/// <summary>
/// Estado de segurança da conta guardado fora do cadastro: e-mail confirmado e o momento a partir do qual
/// tokens de acesso emitidos antes deixam de valer (trocar a senha, sair de todos os aparelhos, excluir).
/// </summary>
public interface IUserSecurityStateStore
{
    Task<UserSecurityState> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task MarkEmailConfirmedAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);

    /// <summary>Tokens de acesso emitidos antes de <paramref name="atUtc"/> deixam de valer.</summary>
    Task RevokeSessionsAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);
}

public sealed record UserSecurityState(DateTime? EmailConfirmedAtUtc, DateTime? SessionsRevokedAtUtc)
{
    public static readonly UserSecurityState Empty = new(null, null);

    /// <summary>Token emitido em <paramref name="issuedAtUtc"/> ainda vale: só os emitidos depois da revogação (em milissegundos).</summary>
    public bool AllowsTokenIssuedAt(DateTimeOffset? issuedAtUtc) =>
        SessionsRevokedAtUtc is not { } revoked ||
        (issuedAtUtc is { } issued && issued.ToUnixTimeMilliseconds() > new DateTimeOffset(DateTime.SpecifyKind(revoked, DateTimeKind.Utc)).ToUnixTimeMilliseconds());
}
