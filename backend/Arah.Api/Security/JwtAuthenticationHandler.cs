using Arah.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;

namespace Arah.Api.Security;

/// <summary>
/// Valida o Bearer JWT (user ou system/client_credentials) e define HttpContext.User.
/// Permite que [Authorize] e políticas (ex.: SystemAdmin) funcionem no pipeline.
/// </summary>
public sealed class JwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private const string BearerPrefix = "Bearer ";
    private readonly ITokenService _tokenService;

    public JwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ITokenService tokenService)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var result = Authenticate(out var token);
        if (!result.Succeeded || token is null)
        {
            return result;
        }

        // Sessões encerradas (troca de senha, sair de todos os aparelhos): token emitido antes não vale.
        var subject = result.Principal?.FindFirst("sub")?.Value;
        var states = Context.RequestServices.GetService<IUserSecurityStateStore>();
        if (states is not null && Guid.TryParse(subject, out var userId))
        {
            var state = await states.GetAsync(userId, Context.RequestAborted);
            if (!state.AllowsTokenIssuedAt(_tokenService.GetIssuedAt(token)))
            {
                return AuthenticateResult.Fail("Session ended.");
            }
        }

        return result;
    }

    private AuthenticateResult Authenticate(out string? token)
    {
        token = null;
        if (!Request.Headers.TryGetValue(ApiHeaders.Authorization, out var authorization) ||
            string.IsNullOrWhiteSpace(authorization))
        {
            return AuthenticateResult.NoResult();
        }

        var authValue = authorization.ToString();
        if (!authValue.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        token = authValue[BearerPrefix.Length..].Trim();
        var principal = _tokenService.GetPrincipal(token);
        if (principal is null)
        {
            return AuthenticateResult.Fail("Invalid or expired token.");
        }

        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties? properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}
