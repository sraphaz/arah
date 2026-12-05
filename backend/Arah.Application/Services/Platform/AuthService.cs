using System.Security.Cryptography;
using System.Text;
using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Email;
using Arah.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using OtpNet;
using BCryptNet = BCrypt.Net;

namespace Arah.Application.Services;

public sealed class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IServiceProvider? _serviceProvider;

    // Cache temporário para challenges 2FA (em produção, usar Redis ou similar)
    private static readonly Dictionary<string, (Guid userId, DateTime expiresAt)> _twoFactorChallenges = new();

    public AuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        IUnitOfWork unitOfWork,
        IServiceProvider? serviceProvider = null)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
        _unitOfWork = unitOfWork;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Realiza login/cadastro via provedor de autenticação social.
    /// </summary>
    /// <param name="authProvider">Provedor de autenticação (ex: "google", "apple", "facebook").</param>
    /// <param name="externalId">ID único do usuário no provedor de autenticação.</param>
    /// <param name="displayName">Nome de exibição do usuário.</param>
    /// <param name="email">Endereço de e-mail (opcional).</param>
    /// <param name="cpf">CPF brasileiro (opcional, mutuamente exclusivo com foreignDocument).</param>
    /// <param name="foreignDocument">Documento de identificação estrangeiro (opcional, mutuamente exclusivo com cpf).</param>
    /// <param name="phoneNumber">Número de telefone (opcional).</param>
    /// <param name="address">Endereço físico (opcional).</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado contendo o usuário, access token, refresh token; ou erro se 2FA for necessário.</returns>
    public async Task<Result<(User user, string accessToken, string refreshToken)>> LoginSocialAsync(
        string authProvider,
        string externalId,
        string displayName,
        string? email,
        string? cpf,
        string? foreignDocument,
        string? phoneNumber,
        string? address,
        CancellationToken cancellationToken)
    {
        // O prefixo de conta excluída é reservado: nenhuma identidade de provedor pode usá-lo (senão a conta
        // nasceria "excluída" e todo pedido seria recusado).
        if (externalId.StartsWith(User.DeletedExternalIdPrefix, StringComparison.Ordinal))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid external identity.");
        }

        var existing = await _userRepository.GetByAuthProviderAsync(authProvider, externalId, cancellationToken);
        if (existing is not null)
        {
            // Se 2FA está habilitado, retornar challenge
            if (existing.TwoFactorEnabled)
            {
                var challengeId = Guid.NewGuid().ToString("N");
                _twoFactorChallenges[challengeId] = (existing.Id, DateTime.UtcNow.Add(Constants.Auth.TwoFactorChallengeExpiration));

                // Limpar challenges expirados
                CleanupExpiredChallenges();

                return Result<(User user, string accessToken, string refreshToken)>.Failure($"2FA_REQUIRED:{challengeId}");
            }

            var (issuedRefresh, _) = _refreshTokenStore.Issue(existing.Id);
            return Result<(User user, string accessToken, string refreshToken)>.Success((
                existing,
                _tokenService.IssueToken(existing.Id),
                issuedRefresh));
        }

        var user = new User(
            Guid.NewGuid(),
            displayName,
            email,
            cpf,
            foreignDocument,
            phoneNumber,
            address,
            authProvider,
            externalId,
            DateTime.UtcNow);

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        var (newUserRefresh, _) = _refreshTokenStore.Issue(user.Id);
        var accessToken = _tokenService.IssueToken(user.Id);

        // Enfileirar email de boas-vindas (opcional - não bloqueia o login)
        _ = Task.Run(async () =>
        {
            try
            {
                var emailQueueService = _serviceProvider?.GetService<EmailQueueService>();
                var baseUrl = "https://Arah.com"; // Pode ser configurado via ambiente

                if (emailQueueService != null && !string.IsNullOrWhiteSpace(user.Email))
                {
                    var templateData = new WelcomeEmailTemplateData
                    {
                        UserName = user.DisplayName,
                        BaseUrl = baseUrl,
                        ActivationLink = null // Opcional - pode ser implementado depois
                    };

                    var emailMessage = new EmailMessage
                    {
                        To = user.Email,
                        Subject = "Bem-vindo ao Arah!",
                        Body = string.Empty,
                        TemplateName = "welcome",
                        TemplateData = templateData,
                        IsHtml = true
                    };

                    await emailQueueService.EnqueueEmailAsync(
                        emailMessage,
                        EmailQueuePriority.Normal,
                        null,
                        CancellationToken.None);
                }
            }
            catch
            {
                // Silenciar erros de email - não deve bloquear o login
            }
        }, cancellationToken);

        return Result<(User user, string accessToken, string refreshToken)>.Success((user, accessToken, newUserRefresh));
    }

    /// <summary>
    /// Cadastra usuário com e-mail e senha. Cria conta com authProvider=dev e armazena hash da senha.
    /// </summary>
    public async Task<Result<(User user, string accessToken, string refreshToken)>> SignUpWithPasswordAsync(
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim();
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Email is required.");
        }
        if (string.IsNullOrWhiteSpace(displayName?.Trim()))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Display name is required.");
        }
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Password must be at least 6 characters.");
        }

        var existing = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existing is not null)
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Email already registered.");
        }

        var passwordHash = BCryptNet.BCrypt.HashPassword(password, BCryptNet.BCrypt.GenerateSalt(12));
        var user = new User(
            Guid.NewGuid(),
            displayName.Trim(),
            normalizedEmail,
            null,
            "dev",
            null,
            null,
            "dev",
            normalizedEmail,
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Unverified,
            null,
            null,
            null,
            passwordHash,
            DateTime.UtcNow);

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        var (refreshToken, _) = _refreshTokenStore.Issue(user.Id);
        var accessToken = _tokenService.IssueToken(user.Id);
        return Result<(User user, string accessToken, string refreshToken)>.Success((user, accessToken, refreshToken));
    }

    /// <summary>
    /// Login com e-mail e senha. Verifica hash e emite tokens (ou retorna 2FA_REQUIRED se habilitado).
    /// </summary>
    public async Task<Result<(User user, string accessToken, string refreshToken)>> LoginWithPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(password))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid email or password.");
        }

        var user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid email or password.");
        }

        if (!BCryptNet.BCrypt.Verify(password, user.PasswordHash))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid email or password.");
        }

        if (user.TwoFactorEnabled)
        {
            var challengeId = Guid.NewGuid().ToString("N");
            _twoFactorChallenges[challengeId] = (user.Id, DateTime.UtcNow.Add(Constants.Auth.TwoFactorChallengeExpiration));
            CleanupExpiredChallenges();
            return Result<(User user, string accessToken, string refreshToken)>.Failure($"2FA_REQUIRED:{challengeId}");
        }

        var (issuedRefresh, _) = _refreshTokenStore.Issue(user.Id);
        return Result<(User user, string accessToken, string refreshToken)>.Success((
            user,
            _tokenService.IssueToken(user.Id),
            issuedRefresh));
    }

    /// <summary>
    /// Inicia o setup de 2FA, gerando secret e QR code.
    /// </summary>
    public async Task<Result<TwoFactorSetupResult>> Setup2FAAsync(
        Guid userId,
        string email,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<TwoFactorSetupResult>.Failure("User not found.");
        }

        if (user.TwoFactorEnabled)
        {
            return Result<TwoFactorSetupResult>.Failure("2FA is already enabled.");
        }

        // Gerar secret
        var secretBytes = KeyGeneration.GenerateRandomKey(20);
        var secret = Base32Encoding.ToString(secretBytes);

        // Gerar QR code URI
        var issuer = Constants.Auth.TotpIssuer;
        var accountName = email ?? user.DisplayName;
        var qrCodeUri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountName)}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}";

        return Result<TwoFactorSetupResult>.Success(new TwoFactorSetupResult(secret, qrCodeUri, secret));
    }

    /// <summary>
    /// Confirma e habilita 2FA após validar código TOTP.
    /// </summary>
    public async Task<Result<TwoFactorConfirmResult>> Confirm2FAAsync(
        Guid userId,
        string secret,
        string code,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<TwoFactorConfirmResult>.Failure("User not found.");
        }

        if (user.TwoFactorEnabled)
        {
            return Result<TwoFactorConfirmResult>.Failure("2FA is already enabled.");
        }

        // Validar código TOTP
        var secretBytes = Base32Encoding.ToBytes(secret);
        var totp = new Totp(secretBytes);
        if (!totp.VerifyTotp(code, out _, new VerificationWindow(1, 1)))
        {
            return Result<TwoFactorConfirmResult>.Failure("Invalid TOTP code.");
        }

        // Gerar recovery codes
        var recoveryCodes = GenerateRecoveryCodes(Constants.Auth.RecoveryCodeCount);
        var recoveryCodesHash = HashRecoveryCodes(recoveryCodes);

        // Habilitar 2FA no usuário
        user.EnableTwoFactor(secret, recoveryCodesHash, DateTime.UtcNow);

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<TwoFactorConfirmResult>.Success(new TwoFactorConfirmResult(recoveryCodes));
    }

    /// <summary>
    /// Verifica código 2FA e retorna usuário, access token e refresh token.
    /// </summary>
    public async Task<Result<(User user, string accessToken, string refreshToken)>> Verify2FAAsync(
        string challengeId,
        string code,
        CancellationToken cancellationToken)
    {
        CleanupExpiredChallenges();

        if (!_twoFactorChallenges.TryGetValue(challengeId, out var challenge))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid or expired challenge.");
        }

        if (DateTime.UtcNow > challenge.expiresAt)
        {
            _twoFactorChallenges.Remove(challengeId);
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Challenge expired.");
        }

        var user = await _userRepository.GetByIdAsync(challenge.userId, cancellationToken);
        if (user is null || !user.TwoFactorEnabled || string.IsNullOrEmpty(user.TwoFactorSecret))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("2FA not enabled for user.");
        }

        // Validar código TOTP
        var secretBytes = Base32Encoding.ToBytes(user.TwoFactorSecret);
        var totp = new Totp(secretBytes);
        if (!totp.VerifyTotp(code, out _, new VerificationWindow(1, 1)))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid TOTP code.");
        }

        // Remover challenge usado
        _twoFactorChallenges.Remove(challengeId);

        var (issuedRefresh, _) = _refreshTokenStore.Issue(user.Id);
        return Result<(User user, string accessToken, string refreshToken)>.Success((
            user,
            _tokenService.IssueToken(user.Id),
            issuedRefresh));
    }

    /// <summary>
    /// Usa recovery code para autenticação.
    /// </summary>
    public async Task<Result<(User user, string accessToken, string refreshToken)>> Recover2FAAsync(
        string challengeId,
        string recoveryCode,
        CancellationToken cancellationToken)
    {
        CleanupExpiredChallenges();

        if (!_twoFactorChallenges.TryGetValue(challengeId, out var challenge))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid or expired challenge.");
        }

        if (DateTime.UtcNow > challenge.expiresAt)
        {
            _twoFactorChallenges.Remove(challengeId);
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Challenge expired.");
        }

        var user = await _userRepository.GetByIdAsync(challenge.userId, cancellationToken);
        if (user is null || !user.TwoFactorEnabled || string.IsNullOrEmpty(user.TwoFactorRecoveryCodesHash))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("2FA not enabled for user.");
        }

        // Validar recovery code
        var recoveryCodeHash = HashRecoveryCode(recoveryCode);
        if (!VerifyRecoveryCode(recoveryCodeHash, user.TwoFactorRecoveryCodesHash))
        {
            return Result<(User user, string accessToken, string refreshToken)>.Failure("Invalid recovery code.");
        }

        // Remover challenge usado
        _twoFactorChallenges.Remove(challengeId);

        var (issuedRefresh, _) = _refreshTokenStore.Issue(user.Id);
        return Result<(User user, string accessToken, string refreshToken)>.Success((
            user,
            _tokenService.IssueToken(user.Id),
            issuedRefresh));
    }

    /// <summary>
    /// Desabilita 2FA para o usuário.
    /// </summary>
    public async Task<OperationResult> Disable2FAAsync(
        Guid userId,
        string? passwordOrCode,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return OperationResult.Failure("User not found.");
        }

        if (!user.TwoFactorEnabled)
        {
            return OperationResult.Failure("2FA is not enabled.");
        }

        // Desligar a verificação em duas etapas exige um código do app autenticador ou um código de
        // recuperação: com só o login (ex.: um token vazado) a proteção não pode ser removida.
        if (string.IsNullOrWhiteSpace(passwordOrCode))
        {
            return OperationResult.Failure("A 2FA code or recovery code is required.");
        }

        var validTotp = false;
        if (!string.IsNullOrEmpty(user.TwoFactorSecret))
        {
            var totp = new Totp(Base32Encoding.ToBytes(user.TwoFactorSecret));
            validTotp = totp.VerifyTotp(passwordOrCode.Trim(), out _, new VerificationWindow(1, 1));
        }

        var validRecovery = !validTotp &&
                            !string.IsNullOrEmpty(user.TwoFactorRecoveryCodesHash) &&
                            VerifyRecoveryCode(HashRecoveryCode(passwordOrCode), user.TwoFactorRecoveryCodesHash);
        if (!validTotp && !validRecovery)
        {
            return OperationResult.Failure("Invalid 2FA code or recovery code.");
        }

        user.DisableTwoFactor();

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    private static List<string> GenerateRecoveryCodes(int count)
    {
        var codes = new List<string>();
        for (int i = 0; i < count; i++)
        {
            // Gerar bytes suficientes para garantir 12 caracteres após remover caracteres especiais
            // 9 bytes = 12 caracteres Base64, garantindo pelo menos 12 após limpeza
            var bytes = new byte[Constants.Auth.RecoveryCodeBytes];
            RandomNumberGenerator.Fill(bytes);
            var base64 = Convert.ToBase64String(bytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");

            // Pegar os primeiros 12 caracteres (garantido ter pelo menos 12)
            var code = base64.Length >= Constants.Auth.RecoveryCodeMinLength
                ? base64.Substring(0, Constants.Auth.RecoveryCodeMinLength)
                : base64;
            codes.Add(code);
        }
        return codes;
    }

    private static string HashRecoveryCodes(IReadOnlyList<string> codes)
    {
        // Hash todos os códigos juntos (simplificado - em produção, armazenar individualmente)
        var combined = string.Join("|", codes);
        return HashRecoveryCode(combined);
    }

    private static string HashRecoveryCode(string code)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(code));
        return Convert.ToBase64String(hashBytes);
    }

    private static bool VerifyRecoveryCode(string codeHash, string storedHash)
    {
        // Comparação segura de hashes
        return string.Equals(codeHash, storedHash, StringComparison.Ordinal);
    }

    private static void CleanupExpiredChallenges()
    {
        var now = DateTime.UtcNow;
        var expired = _twoFactorChallenges
            .Where(kvp => now > kvp.Value.expiresAt)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expired)
        {
            _twoFactorChallenges.Remove(key);
        }
    }
}
