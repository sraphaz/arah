using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arah.Api.Contracts.Auth;
using Arah.Infrastructure.Security;
using Arah.Tests.Api;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Login social só aceita identidade conferida no Firebase Authentication: assinatura, projeto,
/// emissor e validade. Antes, bastava saber o identificador de alguém para entrar na conta.
/// </summary>
public sealed class FirebaseIdTokenVerifierTests : IClassFixture<ApiFactory>
{
    private const string Project = "arah-piloto";
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 15, 0, 0, TimeSpan.Zero);
    private static readonly RSA Key = RSA.Create(2048);
    private static readonly IReadOnlyDictionary<string, RSA> Keys = new Dictionary<string, RSA> { ["k1"] = Key };
    private readonly ApiFactory _factory;

    public FirebaseIdTokenVerifierTests(ApiFactory factory) => _factory = factory;

    private static string B64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Token(Action<Dictionary<string, object>>? change = null, string kid = "k1", string alg = "RS256", RSA? signer = null)
    {
        var claims = new Dictionary<string, object>
        {
            ["iss"] = $"https://securetoken.google.com/{Project}",
            ["aud"] = Project,
            ["sub"] = "firebase-uid-1",
            ["iat"] = Now.AddMinutes(-1).ToUnixTimeSeconds(),
            ["auth_time"] = Now.AddMinutes(-1).ToUnixTimeSeconds(),
            ["exp"] = Now.AddMinutes(59).ToUnixTimeSeconds(),
            ["email"] = "pessoa@example.org",
            ["email_verified"] = true
        };
        change?.Invoke(claims);
        var header = B64(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string> { ["alg"] = alg, ["kid"] = kid, ["typ"] = "JWT" }));
        var payload = B64(JsonSerializer.SerializeToUtf8Bytes(claims));
        var signature = (signer ?? Key).SignData(Encoding.ASCII.GetBytes($"{header}.{payload}"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{header}.{payload}.{B64(signature)}";
    }

    [Fact]
    public void ValidToken_ReturnsVerifiedIdentity()
    {
        var identity = FirebaseIdTokenVerifier.Validate(Token(), Keys, Project, Now);

        Assert.NotNull(identity);
        Assert.Equal("firebase-uid-1", identity!.Subject);
        Assert.Equal("pessoa@example.org", identity.Email);
        Assert.True(identity.EmailVerified);
    }

    public static IEnumerable<object[]> InvalidTokens()
    {
        yield return new object[] { "outro projeto", Token(c => c["aud"] = "outro-projeto") };
        yield return new object[] { "emissor errado", Token(c => c["iss"] = "https://accounts.google.com") };
        yield return new object[] { "vencido", Token(c => c["exp"] = Now.AddMinutes(-10).ToUnixTimeSeconds()) };
        yield return new object[] { "emitido no futuro", Token(c => c["iat"] = Now.AddHours(1).ToUnixTimeSeconds()) };
        yield return new object[] { "sem sub", Token(c => c["sub"] = "") };
        yield return new object[] { "chave desconhecida", Token(kid: "k2") };
        yield return new object[] { "algoritmo errado", Token(alg: "HS256") };
        yield return new object[] { "assinado por outra chave", Token(signer: RSA.Create(2048)) };
        yield return new object[] { "lixo", "a.b.c" };
        yield return new object[] { "cabeçalho em lista", $"{B64(Encoding.UTF8.GetBytes("[]"))}.e30.c2ln" };
        yield return new object[] { "kid numérico", $"{B64(Encoding.UTF8.GetBytes("{\"alg\":\"RS256\",\"kid\":123}"))}.e30.c2ln" };
    }

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public void InvalidToken_IsRejected(string reason, string token) =>
        Assert.True(FirebaseIdTokenVerifier.Validate(token, Keys, Project, Now) is null, reason);

    [Fact]
    public void TamperedPayload_IsRejected()
    {
        var parts = Token().Split('.');
        var forged = B64(JsonSerializer.SerializeToUtf8Bytes(new { iss = $"https://securetoken.google.com/{Project}", aud = Project, sub = "vitima", iat = Now.ToUnixTimeSeconds(), auth_time = Now.ToUnixTimeSeconds(), exp = Now.AddHours(1).ToUnixTimeSeconds() }));
        Assert.Null(FirebaseIdTokenVerifier.Validate($"{parts[0]}.{forged}.{parts[2]}", Keys, Project, Now));
    }

    [Fact]
    public async Task SocialLogin_WithProjectConfigured_RejectsRequestWithoutValidToken()
    {
        using var factory = _factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.Configure<FirebaseAuthOptions>(o => o.ProjectId = Project)));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("api/v1/auth/social",
            new SocialLoginRequest("google", "uid-de-outra-pessoa", "Invasor", null, "google", null, null, null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
