using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Arah.Application.Common;
using Arah.Application.Configuration;
using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Microsoft.Extensions.Options;

namespace Arah.Application.Services;

/// <summary>Exigência de e-mail confirmado (Auth:EmailConfirmation).</summary>
public sealed class EmailConfirmationOptions
{
    public const string SectionName = "Auth:EmailConfirmation";

    /// <summary>Conta com senha precisa confirmar o e-mail antes de publicar, vender ou pedir residência.</summary>
    public bool Required { get; set; } = true;

    /// <summary>Validade do link de confirmação.</summary>
    public int TokenTtlHours { get; set; } = 72;
}

/// <summary>
/// Confirmação do e-mail de quem se cadastra com e-mail e senha. O link é assinado (HMAC com a mesma chave
/// da recuperação de senha, com outro propósito) e carrega a conta, o e-mail e a validade: nada é guardado
/// até a confirmação. Quem entra com Google já tem o e-mail conferido pelo provedor e não precisa confirmar.
/// </summary>
public sealed class EmailConfirmationService
{
    public const string InvalidOrExpired = "Invalid or expired link.";

    /// <summary>Código de erro que o app reconhece para pedir a confirmação.</summary>
    public const string NotConfirmedCode = "email_not_confirmed";

    private readonly IUserRepository _users;
    private readonly IUserSecurityStateStore _states;
    private readonly PasswordResetOptions _keys;
    private readonly EmailConfirmationOptions _options;
    private readonly Func<DateTime> _clock;

    public EmailConfirmationService(
        IUserRepository users,
        IUserSecurityStateStore states,
        IOptions<PasswordResetOptions> keys,
        EmailConfirmationOptions? options = null,
        Func<DateTime>? clock = null)
    {
        _users = users;
        _states = states;
        _keys = keys.Value;
        _options = options ?? new EmailConfirmationOptions();
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public int TokenTtlHours => _options.TokenTtlHours;

    /// <summary>A conta pode publicar, vender e pedir residência (e-mail confirmado ou sem senha).</summary>
    public async Task<bool> IsAllowedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!_options.Required) return true;
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash)) return true;
        return (await _states.GetAsync(userId, cancellationToken)).EmailConfirmedAtUtc is not null;
    }

    public async Task<bool> IsConfirmedAsync(Guid userId, CancellationToken cancellationToken) =>
        (await _states.GetAsync(userId, cancellationToken)).EmailConfirmedAtUtc is not null;

    /// <summary>Link para a conta, ou nada quando não há o que confirmar (sem e-mail ou sem senha).</summary>
    public string? IssueToken(User user)
    {
        if (user.IsDeleted || string.IsNullOrWhiteSpace(user.Email) || string.IsNullOrEmpty(user.PasswordHash)) return null;
        var expires = new DateTimeOffset(_clock()).AddHours(Math.Max(1, _options.TokenTtlHours)).ToUnixTimeSeconds();
        var body = $"{user.Id:N}.{expires.ToString(CultureInfo.InvariantCulture)}";
        return $"{body}.{Sign(body, user)}";
    }

    /// <summary>Confirma com o link recebido. Qualquer problema no link dá a mesma resposta.</summary>
    public async Task<OperationResult> ConfirmAsync(string token, CancellationToken cancellationToken)
    {
        var parts = (token ?? string.Empty).Trim().Split('.');
        if (parts.Length != 3
            || !Guid.TryParseExact(parts[0], "N", out var userId)
            || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)
            || DateTimeOffset.FromUnixTimeSeconds(Math.Min(expires, 253402300799)).UtcDateTime <= _clock())
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null || user.IsDeleted || string.IsNullOrWhiteSpace(user.Email))
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        var expected = Encoding.ASCII.GetBytes(Sign($"{parts[0]}.{parts[1]}", user));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(parts[2])))
        {
            return OperationResult.Failure(InvalidOrExpired);
        }

        await _states.MarkEmailConfirmedAsync(user.Id, _clock(), cancellationToken);
        return OperationResult.Success();
    }

    private string Sign(string body, User user)
    {
        var key = _keys.SigningKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("Auth:PasswordReset:SigningKey (or Jwt:SigningKey) must be configured.");
        }

        // O e-mail entra na assinatura: o link confirma aquele endereço, não outro trocado depois.
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes($"email-confirm.{body}.{user.Email!.Trim().ToLowerInvariant()}"));
        return Convert.ToBase64String(mac).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
