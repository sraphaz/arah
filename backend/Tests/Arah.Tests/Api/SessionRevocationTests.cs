using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Api.Contracts.Auth;
using Arah.Application.Interfaces;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Auditoria 08/12, B3: sair encerra a sessão de verdade. "Sair" invalida o refresh token do aparelho;
/// "sair de todos" (e a troca de senha) invalida também os tokens de acesso já emitidos.
/// </summary>
public sealed class SessionRevocationTests
{
    private static async Task<(string token, string refresh)> SignUp(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("api/v1/auth/signup", new SignUpRequest(email, "Sessão", "senha-forte-1"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (json.GetProperty("token").GetString()!, json.GetProperty("refreshToken").GetString()!);
    }

    private static Task<HttpResponseMessage> Me(HttpClient client, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/auth/email-status");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> Refresh(HttpClient client, string refresh) =>
        client.PostAsJsonAsync("api/v1/auth/refresh", new { refreshToken = refresh });

    [Fact]
    public async Task Logout_EndsThisDevicesRefreshToken()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var (_, refresh) = await SignUp(client, "sair-aparelho@example.com");

        var logout = await client.PostAsJsonAsync("api/v1/auth/logout", new LogoutRequest(refresh));
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(client, refresh)).StatusCode);
    }

    [Fact]
    public async Task LogoutAll_InvalidatesAccessTokensAlreadyIssued_ButNotNewLogins()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var (token, refresh) = await SignUp(client, "sair-todos@example.com");
        Assert.Equal(HttpStatusCode.OK, (await Me(client, token)).StatusCode);

        var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/auth/logout-all");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(request)).StatusCode);

        // O token roubado (ainda dentro da validade) e o refresh deixam de valer na hora.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(client, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(client, refresh)).StatusCode);

        // Entrar de novo funciona normalmente.
        var login = await client.PostAsJsonAsync("api/v1/auth/login", new LoginRequest("sair-todos@example.com", "senha-forte-1"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var fresh = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await Me(client, fresh)).StatusCode);
    }

    [Fact]
    public void Revocation_ComparesTheIssueTime_InMilliseconds()
    {
        var revokedAt = new DateTime(2026, 12, 8, 12, 0, 0, 500, DateTimeKind.Utc);
        var state = new UserSecurityState(null, revokedAt);

        Assert.False(state.AllowsTokenIssuedAt(new DateTimeOffset(revokedAt.AddMilliseconds(-100))));
        Assert.False(state.AllowsTokenIssuedAt(new DateTimeOffset(revokedAt)));
        Assert.False(state.AllowsTokenIssuedAt(null));
        Assert.True(state.AllowsTokenIssuedAt(new DateTimeOffset(revokedAt.AddMilliseconds(1))));
        Assert.True(UserSecurityState.Empty.AllowsTokenIssuedAt(null));
    }
}
