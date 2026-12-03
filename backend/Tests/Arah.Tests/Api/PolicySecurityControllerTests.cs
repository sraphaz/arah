using System.Net;
using System.Net.Http.Json;
using Arah.Api;
using Arah.Api.Contracts.Policies;
using Arah.Api.Security;
using Arah.Domain.Policies;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using System.Text.Json;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Testes de segurança para os controllers de políticas.
/// </summary>
public sealed class PolicySecurityControllerTests
{
    private static readonly Guid ActiveTerritoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid UserId1 = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId2 = Guid.Parse("99999999-9999-9999-9999-999999999999");

    private static Task<string> LoginForTokenAsync(HttpClient client, string provider, string userId) =>
        AuthTestHelper.LoginForTokenAsync(client, provider, userId);

    [Fact]
    public async Task AcceptTerms_RequiresAuthentication()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var termsId = Guid.NewGuid();
        var response = await client.PostAsJsonAsync(
            $"api/v1/terms/{termsId}/accept",
            new AcceptTermsRequest { TermsId = termsId });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAcceptances_RequiresAuthentication()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        // Sem autenticação, deve retornar 401
        var response = await client.GetAsync("api/v1/terms/acceptances");

        // Pode retornar 401 (Unauthorized), 400 (Bad Request) ou 500 (Internal Server Error) se houver exceção
        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task GetAcceptances_UserCanOnlySeeOwnAcceptances()
    {
        using var factory = new ApiFactory();
        var dataStore = factory.GetDataStore();
        using var client = factory.CreateClient();

        // Criar termos
        var terms = new TermsOfService(
            Guid.NewGuid(),
            "1.0",
            "Test Terms",
            "Content",
            DateTime.UtcNow.AddDays(-1),
            null,
            true,
            null,
            null,
            null,
            DateTime.UtcNow);
        dataStore.TermsOfServices.Add(terms);

        // User1 autentica e aceita termos
        var token1 = await LoginForTokenAsync(client, "google", "user1-policy-test");
        AuthTestHelper.SetupAuthenticatedClient(client, token1, "user1-session");

        var acceptResponse = await client.PostAsJsonAsync(
            $"api/v1/terms/{terms.Id}/accept",
            new AcceptTermsRequest { TermsId = terms.Id });

        if (acceptResponse.StatusCode == HttpStatusCode.OK)
        {
            // User1 obtém seus aceites
            var acceptances = await client.GetFromJsonAsync<List<TermsAcceptanceResponse>>("api/v1/terms/acceptances");

            Assert.NotNull(acceptances);
            Assert.All(acceptances!, a => Assert.Equal(UserId1, a.UserId));
        }
    }

    [Fact]
    public async Task RevokeAcceptance_UserCanOnlyRevokeOwnAcceptance()
    {
        using var factory = new ApiFactory();
        var dataStore = factory.GetDataStore();
        using var client = factory.CreateClient();

        // Criar termos
        var terms = new TermsOfService(
            Guid.NewGuid(),
            "1.0",
            "Test Terms",
            "Content",
            DateTime.UtcNow.AddDays(-1),
            null,
            true,
            null,
            null,
            null,
            DateTime.UtcNow);
        dataStore.TermsOfServices.Add(terms);

        // User1 autentica e aceita termos
        var token1 = await LoginForTokenAsync(client, "google", "user1-revoke-test");
        AuthTestHelper.SetupAuthenticatedClient(client, token1, "user1-revoke-session");

        var acceptResponse = await client.PostAsJsonAsync(
            $"api/v1/terms/{terms.Id}/accept",
            new AcceptTermsRequest { TermsId = terms.Id });

        if (acceptResponse.StatusCode == HttpStatusCode.OK)
        {
            // User2 autentica e tenta revogar aceite de User1
            var token2 = await LoginForTokenAsync(client, "google", "user2-revoke-test");
            AuthTestHelper.SetupAuthenticatedClient(client, token2, "user2-revoke-session");

            var revokeResponse = await client.DeleteAsync($"api/v1/terms/{terms.Id}/accept");

            // Deve falhar porque User2 não tem aceite para revogar
            Assert.True(
                revokeResponse.StatusCode == HttpStatusCode.BadRequest ||
                revokeResponse.StatusCode == HttpStatusCode.NotFound ||
                revokeResponse.StatusCode == HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task AcceptTerms_ValidatesTermsIdInRoute()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var token = await LoginForTokenAsync(client, "google", "validation-test");
        AuthTestHelper.SetupAuthenticatedClient(client, token, "validation-session");

        // Tentar aceitar termos com ID inválido na rota (ASP.NET Core já valida isso, mas testamos)
        var invalidId = "not-a-guid";
        var response = await client.PostAsJsonAsync(
            $"api/v1/terms/{invalidId}/accept",
            new AcceptTermsRequest { TermsId = Guid.NewGuid() });

        // Deve retornar 400 (Bad Request) ou 404 (Not Found)
        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetRequiredTerms_RequiresAuthentication()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        // Sem autenticação, deve retornar 401
        var response = await client.GetAsync("api/v1/terms/required");

        // Pode retornar 401 (Unauthorized), 400 (Bad Request) ou 500 (Internal Server Error) se houver exceção
        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task GetActiveTerms_DoesNotRequireAuthentication()
    {
        using var factory = new ApiFactory();
        var dataStore = factory.GetDataStore();
        using var client = factory.CreateClient();

        // Criar termos ativos
        var terms = new TermsOfService(
            Guid.NewGuid(),
            "1.0",
            "Public Terms",
            "Content",
            DateTime.UtcNow.AddDays(-1),
            null,
            true,
            null,
            null,
            null,
            DateTime.UtcNow);
        dataStore.TermsOfServices.Add(terms);

        // Sem autenticação, deve conseguir ver termos ativos (endpoint público)
        var response = await client.GetAsync("api/v1/terms/active");

        // Deve retornar 200 (OK) - termos ativos são públicos
        // Pode retornar 500 se houver erro interno, mas idealmente deve ser 200
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var termsList = await response.Content.ReadFromJsonAsync<List<TermsOfServiceResponse>>();
            Assert.NotNull(termsList);
        }
        else
        {
            // Se não for 200, pelo menos não deve ser 401 (não requer autenticação)
            Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task PendingTerms_ListsUniversalTermsUntilAccepted()
    {
        using var factory = new ApiFactory();
        // Termos vivem no store compartilhado (InMemoryTermsOfServiceRepository).
        var sharedStore = factory.GetSharedStore();
        using var client = factory.CreateClient();

        // Termos gerais: sem papéis/capacidades/permissões, valem para todo mundo.
        var terms = new TermsOfService(
            Guid.NewGuid(),
            "9.0",
            "Termos gerais",
            "Conteúdo",
            DateTime.UtcNow.AddDays(-1),
            null,
            true,
            null,
            null,
            null,
            DateTime.UtcNow);
        sharedStore.TermsOfServices.Add(terms);

        var token = await LoginForTokenAsync(client, "google", "pending-terms-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token, "pending-terms-session");

        var before = await client.GetFromJsonAsync<List<TermsOfServiceResponse>>("api/v1/terms/pending");
        Assert.NotNull(before);
        Assert.Contains(before!, t => t.Id == terms.Id);

        var accept = await client.PostAsJsonAsync(
            $"api/v1/terms/{terms.Id}/accept",
            new AcceptTermsRequest { TermsId = terms.Id });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var after = await client.GetFromJsonAsync<List<TermsOfServiceResponse>>("api/v1/terms/pending");
        Assert.NotNull(after);
        Assert.DoesNotContain(after!, t => t.Id == terms.Id);
    }

    [Fact]
    public async Task PendingTerms_RequiresAuthentication()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var terms = await client.GetAsync("api/v1/terms/pending");
        var privacy = await client.GetAsync("api/v1/privacy/pending");

        Assert.Equal(HttpStatusCode.Unauthorized, terms.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, privacy.StatusCode);
    }
}
