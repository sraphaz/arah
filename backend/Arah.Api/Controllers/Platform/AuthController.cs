using Arah.Api.Configuration;
using Arah.Api.Contracts.Auth;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Email;
using Arah.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
[Tags("Auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IUserRepository _userRepository;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly ClientCredentialsOptions _clientCredentialsOptions;
    private readonly IExternalIdentityVerifier _identityVerifier;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        AuthService authService,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        IUserRepository userRepository,
        CurrentUserAccessor currentUserAccessor,
        IOptions<ClientCredentialsOptions> clientCredentialsOptions,
        IExternalIdentityVerifier identityVerifier,
        IWebHostEnvironment environment)
    {
        _identityVerifier = identityVerifier;
        _environment = environment;
        _authService = authService;
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
        _userRepository = userRepository;
        _currentUserAccessor = currentUserAccessor;
        _clientCredentialsOptions = clientCredentialsOptions.Value;
    }

    /// <summary>
    /// Autentica o usuário via login social (MVP).
    /// </summary>
    /// <remarks>
    /// Este endpoint retorna um token simples para o MVP.
    /// </remarks>
    [HttpPost("social")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SocialLoginResponse>> SocialLogin(
        [FromBody] SocialLoginRequest request,
        CancellationToken cancellationToken)
    {
        var hasCpf = !string.IsNullOrWhiteSpace(request.Cpf);
        var hasForeignDocument = !string.IsNullOrWhiteSpace(request.ForeignDocument);

        if (string.IsNullOrWhiteSpace(request.AuthProvider) ||
            string.IsNullOrWhiteSpace(request.ExternalId) ||
            string.IsNullOrWhiteSpace(request.DisplayName) ||
            (!hasCpf && !hasForeignDocument))
        {
            return BadRequest(new { error = "AuthProvider, ExternalId, DisplayName, and CPF or foreign document are required." });
        }

        if (hasCpf && hasForeignDocument)
        {
            return BadRequest(new { error = "Provide either CPF or foreign document, not both." });
        }

        // A identidade precisa ser conferida no provedor: sem isso, quem soubesse o ExternalId de outra
        // pessoa entraria na conta dela. Em produção, sem projeto configurado, o login social fica desligado.
        var externalId = request.ExternalId;
        var email = request.Email;
        if (_identityVerifier.IsConfigured)
        {
            var identity = string.IsNullOrWhiteSpace(request.IdToken)
                ? null
                : await _identityVerifier.VerifyAsync(request.IdToken, cancellationToken);
            if (identity is null || !string.Equals(identity.Subject, request.ExternalId, StringComparison.Ordinal))
            {
                return Unauthorized(new { error = "Invalid identity token." });
            }

            externalId = identity.Subject;
            email = identity.EmailVerified ? identity.Email : null;
        }
        else if (_environment.IsProduction())
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Social login is not configured." });
        }

        var result = await _authService.LoginSocialAsync(
            request.AuthProvider,
            externalId,
            request.DisplayName,
            email,
            request.Cpf,
            request.ForeignDocument,
            request.PhoneNumber,
            request.Address,
            cancellationToken);

        if (result.IsFailure)
        {
            // Verificar se é 2FA_REQUIRED
            if (result.Error?.StartsWith("2FA_REQUIRED:") == true)
            {
                var challengeId = result.Error.Substring("2FA_REQUIRED:".Length);
                return BadRequest(new { error = "2FA_REQUIRED", challengeId });
            }

            return BadRequest(new { error = result.Error });
        }

        var (user, accessToken, refreshToken) = result.Value!;
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;
        var response = new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            refreshToken,
            expiresInSeconds);

        return Ok(response);
    }

    /// <summary>
    /// Verifica se um e-mail já está cadastrado. Usado no fluxo de login/criar conta (app).
    /// </summary>
    [HttpPost("check-email")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(CheckEmailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<CheckEmailResponse>> CheckEmail(
        [FromBody] CheckEmailRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { error = "Email is required." });
        }

        var email = request.Email.Trim();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        return Ok(new CheckEmailResponse(Exists: user is not null));
    }

    /// <summary>
    /// Cadastro com e-mail e senha. A senha é armazenada em hash (BCrypt).
    /// </summary>
    [HttpPost("signup")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SocialLoginResponse>> SignUp(
        [FromBody] SignUpRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { error = "Email is required." });
        }
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return BadRequest(new { error = "Display name is required." });
        }
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            return BadRequest(new { error = "Password must be at least 6 characters." });
        }

        var result = await _authService.SignUpWithPasswordAsync(
            request.Email,
            request.DisplayName,
            request.Password,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var (user, accessToken, refreshToken) = result.Value!;
        // Link de confirmação do e-mail: sem ele a conta não publica, não vende nem pede residência.
        await SendEmailConfirmationAsync(user, cancellationToken);
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;
        return Ok(new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            refreshToken,
            expiresInSeconds));
    }

    /// <summary>
    /// Login com e-mail e senha.
    /// </summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SocialLoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Email and password are required." });
        }

        // Limite por conta, além do limite por IP: senha errada várias vezes trava aquele e-mail por um tempo,
        // de qualquer IP (tentativa distribuída de adivinhar a senha).
        var attempts = HttpContext.RequestServices.GetService<IDistributedCacheService>();
        var attemptsKey = LoginFailuresKey(request.Email);
        if (attempts is not null &&
            await attempts.GetAsync<int?>(attemptsKey, cancellationToken) is { } failures &&
            failures >= MaxLoginFailures)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { error = "Too many failed attempts for this account. Try again later or reset your password." });
        }

        var result = await _authService.LoginWithPasswordAsync(
            request.Email,
            request.Password,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error?.StartsWith("2FA_REQUIRED:") == true)
            {
                var challengeId = result.Error.Substring("2FA_REQUIRED:".Length);
                return BadRequest(new { error = "2FA_REQUIRED", challengeId });
            }

            if (attempts is not null)
            {
                var current = await attempts.GetAsync<int?>(attemptsKey, cancellationToken) ?? 0;
                await attempts.SetAsync<int?>(attemptsKey, current + 1, LoginFailuresWindow, cancellationToken);
            }

            return BadRequest(new { error = result.Error });
        }

        if (attempts is not null)
        {
            await attempts.RemoveAsync(attemptsKey, cancellationToken);
        }

        var (user, accessToken, refreshToken) = result.Value!;
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;
        return Ok(new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            refreshToken,
            expiresInSeconds));
    }

    /// <summary>Confirma o e-mail com o link recebido (cadastro com e-mail e senha).</summary>
    [HttpPost("confirm-email")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var confirmation = HttpContext.RequestServices.GetRequiredService<EmailConfirmationService>();
        var result = await confirmation.ConfirmAsync(request.Token ?? string.Empty, cancellationToken);
        return result.IsSuccess ? Ok(new { confirmed = true }) : BadRequest(new { error = result.Error });
    }

    /// <summary>Se o e-mail da conta logada já foi confirmado (e se a conta precisa confirmar).</summary>
    [HttpGet("email-status")]
    [ProducesResponseType(typeof(EmailStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<EmailStatusResponse>> EmailStatus(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        var confirmation = HttpContext.RequestServices.GetRequiredService<EmailConfirmationService>();
        return Ok(new EmailStatusResponse(
            userContext.User.Email,
            await confirmation.IsConfirmedAsync(userContext.User.Id, cancellationToken),
            !await confirmation.IsAllowedAsync(userContext.User.Id, cancellationToken)));
    }

    /// <summary>Reenvia o link de confirmação para o e-mail da conta logada.</summary>
    [HttpPost("confirm-email/resend")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ResendEmailConfirmation(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        await SendEmailConfirmationAsync(userContext.User, cancellationToken);
        return Accepted();
    }

    /// <summary>Sai deste aparelho: o refresh token enviado deixa de valer.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            await _refreshTokenStore.ConsumeAsync(request.RefreshToken, cancellationToken);
        }

        return NoContent();
    }

    /// <summary>Sai de todos os aparelhos: renovações e tokens de acesso emitidos até agora deixam de valer.</summary>
    [HttpPost("logout-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null) return Unauthorized();
        _refreshTokenStore.RevokeAll(userContext.User.Id);
        var states = HttpContext.RequestServices.GetService<IUserSecurityStateStore>();
        if (states is not null) await states.RevokeSessionsAsync(userContext.User.Id, DateTime.UtcNow, cancellationToken);
        return NoContent();
    }

    private async Task SendEmailConfirmationAsync(User user, CancellationToken cancellationToken)
    {
        try
        {
            var confirmation = HttpContext.RequestServices.GetRequiredService<EmailConfirmationService>();
            if (confirmation.IssueToken(user) is not { } token) return;
            var links = HttpContext.RequestServices.GetRequiredService<Arah.Application.Common.PublicLinks>();
            var emailQueue = HttpContext.RequestServices.GetRequiredService<EmailQueueService>();
            var link = links.For($"/confirm-email?token={Uri.EscapeDataString(token)}");
            await emailQueue.EnqueueEmailAsync(
                new EmailMessage
                {
                    To = user.Email!,
                    Subject = "Confirme seu e-mail - Arah",
                    IsHtml = false,
                    Body = $"Olá, {user.DisplayName}!\n\nPara publicar, vender e pedir residência no Arah, confirme seu e-mail abrindo este link:\n{link}\n\nO link vale por {confirmation.TokenTtlHours} horas. Se você não criou uma conta no Arah, ignore este e-mail."
                },
                EmailQueuePriority.High,
                cancellationToken: cancellationToken);
        }
        catch (Exception)
        {
            // Falha no envio não impede o cadastro; a pessoa pode pedir o reenvio.
        }
    }

    /// <summary>Senhas erradas seguidas que travam o login daquele e-mail por <see cref="LoginFailuresWindow"/>.</summary>
    public const int MaxLoginFailures = 5;

    public static readonly TimeSpan LoginFailuresWindow = TimeSpan.FromMinutes(15);

    private static string LoginFailuresKey(string email) =>
        "auth:login-failures:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())));

    /// <summary>
    /// Inicia o setup de 2FA, gerando secret e QR code.
    /// </summary>
    [HttpPost("2fa/setup")]
    [ProducesResponseType(typeof(TwoFactorSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TwoFactorSetupResponse>> Setup2FA(
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _authService.Setup2FAAsync(
            userContext.User.Id,
            userContext.User.Email ?? userContext.User.DisplayName,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var setup = result.Value!;
        var response = new TwoFactorSetupResponse(
            setup.Secret,
            setup.QrCodeUri,
            setup.ManualEntryKey);

        return Ok(response);
    }

    /// <summary>
    /// Confirma e habilita 2FA após validar código TOTP.
    /// </summary>
    [HttpPost("2fa/confirm")]
    [ProducesResponseType(typeof(TwoFactorConfirmResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TwoFactorConfirmResponse>> Confirm2FA(
        [FromBody] TwoFactorConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _authService.Confirm2FAAsync(
            userContext.User.Id,
            request.Secret,
            request.Code,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var confirm = result.Value!;
        var response = new TwoFactorConfirmResponse(confirm.RecoveryCodes);

        return Ok(response);
    }

    /// <summary>
    /// Verifica código 2FA e retorna JWT.
    /// </summary>
    [HttpPost("2fa/verify")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SocialLoginResponse>> Verify2FA(
        [FromBody] TwoFactorVerifyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.Verify2FAAsync(
            request.ChallengeId,
            request.Code,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var (user, accessToken, refreshToken) = result.Value!;
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;
        var response = new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            refreshToken,
            expiresInSeconds);

        return Ok(response);
    }

    /// <summary>
    /// Usa recovery code para autenticação.
    /// </summary>
    [HttpPost("2fa/recover")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SocialLoginResponse>> Recover2FA(
        [FromBody] TwoFactorRecoverRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.Recover2FAAsync(
            request.ChallengeId,
            request.RecoveryCode,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        var (user, accessToken, refreshToken) = result.Value!;
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;
        var response = new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            refreshToken,
            expiresInSeconds);

        return Ok(response);
    }

    /// <summary>
    /// Solicita recuperação de senha via email.
    /// </summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { error = "Email is required." });
        }

        // A resposta é sempre a mesma (não revela se o e-mail existe). O e-mail vai para a fila dentro da
        // própria requisição, com os serviços dela (nada roda solto depois que a resposta sai).
        try
        {
            var passwordReset = HttpContext.RequestServices.GetRequiredService<PasswordResetService>();
            var emailQueueService = HttpContext.RequestServices.GetRequiredService<EmailQueueService>();
            var links = HttpContext.RequestServices.GetRequiredService<Arah.Application.Common.PublicLinks>();

            // Só contas com senha recebem o link (o link é assinado e vale uma vez, até expirar).
            var issued = await passwordReset.IssueAsync(request.Email, cancellationToken);
            if (issued is { } reset)
            {
                var user = reset.User;
                var query = $"token={Uri.EscapeDataString(reset.Token)}&email={Uri.EscapeDataString(user.Email!)}";
                var resetLink = string.IsNullOrWhiteSpace(passwordReset.ResetUrlBase)
                    ? links.For($"/reset-password?{query}")
                    : $"{passwordReset.ResetUrlBase}{(passwordReset.ResetUrlBase!.Contains('?') ? "&" : "?")}{query}";
                var expirationMinutes = passwordReset.TokenTtlMinutes;

                await emailQueueService.EnqueueEmailAsync(
                    new EmailMessage
                    {
                        To = user.Email!,
                        Subject = "Recuperação de Senha - Arah",
                        TemplateName = "password-reset",
                        TemplateData = new PasswordResetEmailTemplateData
                        {
                            UserName = user.DisplayName,
                            BaseUrl = links.BaseUrl,
                            ResetLink = resetLink,
                            ExpirationMinutes = expirationMinutes
                        },
                        Body = string.Empty
                    },
                    EmailQueuePriority.High,
                    cancellationToken: cancellationToken);
            }
        }
        catch (Exception)
        {
            // Falha no envio não muda a resposta (não revelar nada a quem pediu).
        }

        return Ok(new { message = "If the email exists, a password reset link has been sent." });
    }

    /// <summary>
    /// Troca a senha com o link recebido por e-mail (uso único). Link inválido, vencido ou já usado: 400.
    /// </summary>
    [HttpPost("reset-password")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var passwordReset = HttpContext.RequestServices.GetRequiredService<PasswordResetService>();
        var result = await passwordReset.ResetAsync(request.Email ?? string.Empty, request.Token ?? string.Empty,
            request.NewPassword ?? string.Empty, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { message = "Password changed." });
    }

    /// <summary>
    /// Emite token para workers/sistemas (client credentials). O BFF não usa; workers que precisam chamar a API usam client_id + client_secret configurados.
    /// </summary>
    [HttpPost("token")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ClientCredentialsTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public ActionResult<ClientCredentialsTokenResponse> ClientCredentialsToken(
        [FromBody] ClientCredentialsTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.GrantType) ||
            !string.Equals(request.GrantType, "client_credentials", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "grant_type must be client_credentials." });
        }
        if (string.IsNullOrWhiteSpace(request.ClientId) || string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            return BadRequest(new { error = "client_id and client_secret are required." });
        }
        if (string.IsNullOrWhiteSpace(_clientCredentialsOptions.ClientId) ||
            string.IsNullOrWhiteSpace(_clientCredentialsOptions.ClientSecret))
        {
            return Unauthorized();
        }
        if (!string.Equals(request.ClientId, _clientCredentialsOptions.ClientId, StringComparison.Ordinal) ||
            !string.Equals(request.ClientSecret, _clientCredentialsOptions.ClientSecret, StringComparison.Ordinal))
        {
            return Unauthorized();
        }

        var accessToken = _tokenService.IssueSystemToken(request.ClientId);
        return Ok(new ClientCredentialsTokenResponse(accessToken, "Bearer", 15 * 60)); // 15 min
    }

    /// <summary>
    /// Renova o access token usando o refresh token (padrão OAuth: expiração + rotação).
    /// O BFF/frontend chama este endpoint quando o access token expira; o refresh token é consumido uma vez e novos tokens são retornados.
    /// </summary>
    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SocialLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SocialLoginResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { error = "RefreshToken is required." });
        }

        var userId = await _refreshTokenStore.ConsumeAsync(request.RefreshToken, cancellationToken);
        if (userId is null)
        {
            // Token vencido, já usado ou encerrado (troca de senha, exclusão da conta): a sessão acabou.
            return Unauthorized(new { error = "Invalid or expired refresh token." });
        }

        var user = await _userRepository.GetByIdAsync(userId.Value, cancellationToken);
        if (user is null)
        {
            return BadRequest(new { error = "User not found." });
        }

        if (user.IsDeleted)
        {
            // Conta excluída: a renovação emitida antes da exclusão não vale mais.
            return Unauthorized();
        }

        var (newRefreshToken, _) = _refreshTokenStore.Issue(user.Id);
        var accessToken = _tokenService.IssueToken(user.Id);
        var expiresInSeconds = (int)TimeSpan.FromMinutes(_tokenService.GetAccessTokenExpirationMinutes()).TotalSeconds;

        var response = new SocialLoginResponse(
            new UserResponse(user.Id, user.DisplayName, user.Email),
            accessToken,
            newRefreshToken,
            expiresInSeconds);

        return Ok(response);
    }

    /// <summary>
    /// Desabilita 2FA para o usuário.
    /// </summary>
    [HttpPost("2fa/disable")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Disable2FA(
        [FromBody] TwoFactorDisableRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        // O código (TOTP ou de recuperação) é obrigatório e conferido no serviço.
        var result = await _authService.Disable2FAAsync(
            userContext.User.Id,
            request.Password ?? request.Code,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new { message = "2FA disabled successfully." });
    }
}
