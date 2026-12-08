using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Api.Contracts.Auth;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Auditoria 08/12, M6: quem se cadastra com e-mail e senha confirma o e-mail (link assinado) antes de publicar,
/// vender, pedir residência ou fundar; antes disso a API responde 403 com <c>code = email_not_confirmed</c>.
/// </summary>
public sealed class EmailConfirmationTests
{
    private static WebApplicationFactory<Program> Factory(ApiFactory baseFactory) =>
        baseFactory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:EmailConfirmation:Required"] = "true" })));

    private static async Task<(HttpClient client, Guid userId)> SignUp(WebApplicationFactory<Program> factory, string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("api/v1/auth/signup", new SignUpRequest(email, "Pessoa Nova", "senha-forte-1"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());
        return (client, json.GetProperty("user").GetProperty("id").GetGuid());
    }

    private static async Task<string> LinkFor(WebApplicationFactory<Program> factory, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<IUserRepository>().GetByIdAsync(userId, CancellationToken.None);
        return scope.ServiceProvider.GetRequiredService<EmailConfirmationService>().IssueToken(user!)!;
    }

    private static Task<HttpResponseMessage> Found(HttpClient client) =>
        client.PostAsJsonAsync($"api/v1/territories/{Guid.NewGuid()}/founding", new { latitude = -20.27, longitude = -40.29 });

    [Fact]
    public async Task UnconfirmedPasswordAccount_CannotFound_UntilItConfirmsTheEmail()
    {
        using var baseFactory = new ApiFactory();
        using var factory = Factory(baseFactory);
        var (client, userId) = await SignUp(factory, "confirma-email@example.com");

        var status = await client.GetFromJsonAsync<JsonElement>("api/v1/auth/email-status");
        Assert.False(status.GetProperty("confirmed").GetBoolean());
        Assert.True(status.GetProperty("mustConfirm").GetBoolean());

        var blocked = await Found(client);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Contains(EmailConfirmationService.NotConfirmedCode, await blocked.Content.ReadAsStringAsync());

        var confirm = await client.PostAsJsonAsync("api/v1/auth/confirm-email", new ConfirmEmailRequest(await LinkFor(factory, userId)));
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        status = await client.GetFromJsonAsync<JsonElement>("api/v1/auth/email-status");
        Assert.True(status.GetProperty("confirmed").GetBoolean());
        Assert.False(status.GetProperty("mustConfirm").GetBoolean());

        // Confirmado: a ação segue (o território de teste não existe, mas já não é o e-mail que barra).
        var after = await Found(client);
        Assert.DoesNotContain(EmailConfirmationService.NotConfirmedCode, await after.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task TamperedOrForeignLink_IsRejected()
    {
        using var baseFactory = new ApiFactory();
        using var factory = Factory(baseFactory);
        var (client, userId) = await SignUp(factory, "link-alterado@example.com");
        var (_, otherId) = await SignUp(factory, "outra-pessoa@example.com");

        var token = await LinkFor(factory, userId);
        var tampered = token[..^2] + (token.EndsWith("AA", StringComparison.Ordinal) ? "BB" : "AA");
        var bad = await client.PostAsJsonAsync("api/v1/auth/confirm-email", new ConfirmEmailRequest(tampered));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        // A assinatura do link de outra pessoa não serve para esta conta.
        var other = await LinkFor(factory, otherId);
        var swapped = $"{userId:N}.{other.Split('.')[1]}.{other.Split('.')[2]}";
        var wrongAccount = await client.PostAsJsonAsync("api/v1/auth/confirm-email", new ConfirmEmailRequest(swapped));
        Assert.Equal(HttpStatusCode.BadRequest, wrongAccount.StatusCode);

        var status = await client.GetFromJsonAsync<JsonElement>("api/v1/auth/email-status");
        Assert.False(status.GetProperty("confirmed").GetBoolean());
    }

    [Fact]
    public async Task ResendAndStatus_NeedLogin()
    {
        using var baseFactory = new ApiFactory();
        using var factory = Factory(baseFactory);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("api/v1/auth/email-status")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("api/v1/auth/confirm-email/resend", null)).StatusCode);

        var (client, _) = await SignUp(factory, "reenvio@example.com");
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsync("api/v1/auth/confirm-email/resend", null)).StatusCode);
    }
}
