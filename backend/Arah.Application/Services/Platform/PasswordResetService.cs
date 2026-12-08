using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Arah.Application.Common;
using Arah.Application.Configuration;
using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Microsoft.Extensions.Options;
using BCryptNet = BCrypt.Net;

namespace Arah.Application.Services;

/// <summary>
/// Recuperação de senha sem guardar nada: o link carrega a conta, a validade e uma assinatura (HMAC) que inclui
/// a senha atual. Trocada a senha, o link deixa de valer (uso único) e funciona em qualquer instância da API.
/// Só contas com senha recebem link (quem entra com Google recupera o acesso pelo Google).
/// </summary>
public sealed class PasswordResetService
{
    public const string InvalidOrExpired = "Invalid or expired link.";

    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRefreshTokenStore? _refreshTokens;
    private readonly PasswordResetOptions _options;
    private readonly Func<DateTime> _clock;
    private readonly IResourceLock _locks;
    private readonly IUserSecurityStateStore? _sessions;

    public PasswordResetService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IOptions<PasswordResetOptions> options,
        IRefreshTokenStore? refreshTokens = null,
        Func<DateTime>? clock = null,
        IResourceLock? locks = null,
        IUserSecurityStateStore? sessions = null)
    {
        _sessions = sessions;
        _locks = locks ?? NoResourceLock.Instance;
        _users = users;
        _unitOfWork = unitOfWork;
        _refreshTokens = refreshTokens;
        _options = options.Value;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public int TokenTtlMinutes => _options.TokenTtlMinutes;

    public string? ResetUrlBase => _options.ResetUrlBase;

    /// <summary>Gera o link para a conta do e-mail, ou nada se não há conta com senha (a resposta a quem pediu é a mesma).</summary>
    public async Task<(User User, string Token)?> IssueAsync(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var user = await _users.GetByEmailAsync(email.Trim(), cancellationToken);
        if (user is null || user.IsDeleted || string.IsNullOrWhiteSpace(user.Email) || string.IsNullOrEmpty(user.PasswordHash))
        {
            return null;
        }

        var expires = new DateTimeOffset(_clock()).AddMinutes(_options.TokenTtlMinutes).ToUnixTimeSeconds();
        var body = $"{user.Id:N}.{expires.ToString(CultureInfo.InvariantCulture)}";
        return (user, $"{body}.{Sign(body, user)}");
    }

    /// <summary>Troca a senha com o link recebido. Qualquer problema no link dá a mesma resposta.</summary>
    public async Task<OperationResult> ResetAsync(string email, string token, string newPassword, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < _options.MinPasswordLength)
        {
            return OperationResult.Failure($"Password must be at least {_options.MinPasswordLength} characters.");
        }

        var parts = (token ?? string.Empty).Trim().Split('.');
        if (parts.Length != 3
            || !Guid.TryParseExact(parts[0], "N", out var userId)
            || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)
            || DateTimeOffset.FromUnixTimeSeconds(Math.Min(expires, 253402300799)).UtcDateTime <= _clock())
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        // Uma troca por pessoa de cada vez, lida dentro da trava: dois envios do mesmo link não trocam duas vezes
        // (o segundo vê a senha já trocada e a assinatura deixa de bater).
        await using var held = await _locks.AcquireAsync(new[] { ResourceLockKeys.PasswordReset(userId) }, cancellationToken);
        var user = string.IsNullOrWhiteSpace(email) ? null : await _users.GetByEmailAsync(email.Trim(), cancellationToken);
        if (user is null || user.Id != userId || user.IsDeleted || string.IsNullOrEmpty(user.PasswordHash))
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        var expected = Encoding.ASCII.GetBytes(Sign($"{parts[0]}.{parts[1]}", user));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(parts[2])))
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        user.SetPasswordHash(BCryptNet.BCrypt.HashPassword(newPassword, BCryptNet.BCrypt.GenerateSalt(12)));
        await _users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        // Sessões abertas (talvez de quem descobriu a senha antiga) não renovam mais.
        _refreshTokens?.RevokeAll(user.Id);
        // E os tokens de acesso emitidos antes da troca também deixam de valer.
        if (_sessions is not null) await _sessions.RevokeSessionsAsync(user.Id, DateTime.UtcNow, cancellationToken);
        // Quem recebeu o link no e-mail e trocou a senha provou ter o e-mail.
        if (_sessions is not null) await _sessions.MarkEmailConfirmedAsync(user.Id, _clock(), cancellationToken);
        return OperationResult.Success();
    }

    private string Sign(string body, User user)
    {
        var key = _options.SigningKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("Auth:PasswordReset:SigningKey (or Jwt:SigningKey) must be configured.");
        }

        // A senha atual entra na assinatura: o link vale uma vez só.
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes($"{body}.{user.PasswordHash}"));
        return Convert.ToBase64String(mac).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
