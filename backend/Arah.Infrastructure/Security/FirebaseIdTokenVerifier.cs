using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arah.Infrastructure.Security;

/// <summary>Configuração <c>Auth:Firebase</c>.</summary>
public sealed class FirebaseAuthOptions
{
    public const string SectionName = "Auth:Firebase";

    /// <summary>ID do projeto Firebase cujo Authentication emite os tokens aceitos.</summary>
    public string? ProjectId { get; set; }

    /// <summary>Endereço dos certificados públicos do Firebase Authentication.</summary>
    public string CertificatesUrl { get; set; } =
        "https://www.googleapis.com/robot/v1/metadata/x509/securetoken@system.gserviceaccount.com";
}

/// <summary>
/// Confere o ID token do Firebase Authentication (RS256) como a documentação do Firebase pede:
/// algoritmo, chave pública vigente (kid), assinatura, <c>aud</c> = projeto, <c>iss</c> =
/// securetoken.google.com/projeto, <c>exp</c>, <c>iat</c>, <c>auth_time</c> e <c>sub</c>.
/// Só usa a biblioteca padrão do .NET.
/// </summary>
public sealed class FirebaseIdTokenVerifier : IExternalIdentityVerifier
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(2);
    private readonly HttpClient _http;
    private readonly FirebaseAuthOptions _options;
    private readonly ILogger<FirebaseIdTokenVerifier> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private IReadOnlyDictionary<string, RSA> _keys = new Dictionary<string, RSA>();
    private DateTimeOffset _keysExpireAt = DateTimeOffset.MinValue;
    private DateTimeOffset _nextRefreshAllowed = DateTimeOffset.MinValue;

    public FirebaseIdTokenVerifier(HttpClient http, IOptions<FirebaseAuthOptions> options, ILogger<FirebaseIdTokenVerifier> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ProjectId);

    public async Task<VerifiedExternalIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        var kid = ReadKeyId(idToken);
        if (kid is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        if (now >= _keysExpireAt || !_keys.ContainsKey(kid))
        {
            await RefreshKeysAsync(now, cancellationToken);
        }

        return Validate(idToken, _keys, _options.ProjectId!.Trim(), now);
    }

    /// <summary>Validação pura (sem rede), usada também nos testes.</summary>
    public static VerifiedExternalIdentity? Validate(string token, IReadOnlyDictionary<string, RSA> keys, string projectId, DateTimeOffset now)
    {
        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            using var header = JsonDocument.Parse(Base64UrlDecode(parts[0]));
            var root = header.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                GetString(root, "alg") != "RS256" ||
                GetString(root, "kid") is not { } kid || !keys.TryGetValue(kid, out var rsa))
            {
                return null;
            }

            var signedBytes = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
            if (!rsa.VerifyData(signedBytes, Base64UrlDecode(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            {
                return null;
            }

            using var payload = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var claims = payload.RootElement;
            if (claims.ValueKind != JsonValueKind.Object ||
                GetString(claims, "aud") != projectId ||
                GetString(claims, "iss") != $"https://securetoken.google.com/{projectId}")
            {
                return null;
            }

            var exp = GetTime(claims, "exp");
            var iat = GetTime(claims, "iat");
            var authTime = GetTime(claims, "auth_time");
            if (exp is null || iat is null || authTime is null ||
                exp.Value <= now - ClockSkew || iat.Value > now + ClockSkew || authTime.Value > now + ClockSkew)
            {
                return null;
            }

            var subject = GetString(claims, "sub");
            if (string.IsNullOrEmpty(subject) || subject.Length > 128)
            {
                return null;
            }

            var emailVerified = claims.TryGetProperty("email_verified", out var ev) && ev.ValueKind == JsonValueKind.True;
            return new VerifiedExternalIdentity(subject, GetString(claims, "email"), emailVerified);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or CryptographicException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private async Task RefreshKeysAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // No máximo uma busca por minuto, tenha ela dado certo ou não: nem um kid desconhecido nem o
        // endpoint do Google fora do ar podem gerar uma busca (e uma espera) por requisição.
        if (now < _nextRefreshAllowed)
        {
            return;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (now < _nextRefreshAllowed)
            {
                return;
            }

            _nextRefreshAllowed = now + TimeSpan.FromSeconds(60);
            using var response = await _http.GetAsync(_options.CertificatesUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            var pems = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>(cancellationToken: cancellationToken)
                ?? new Dictionary<string, string>();
            var keys = new Dictionary<string, RSA>(StringComparer.Ordinal);
            foreach (var (kid, pem) in pems)
            {
                using var certificate = X509Certificate2.CreateFromPem(pem);
                var rsa = certificate.GetRSAPublicKey();
                if (rsa is not null)
                {
                    keys[kid] = rsa;
                }
            }

            _keys = keys;
            var maxAge = response.Headers.CacheControl?.MaxAge ?? TimeSpan.FromHours(1);
            _keysExpireAt = now + maxAge;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or CryptographicException)
        {
            _logger.LogWarning(ex, "Could not refresh Firebase public keys");
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static string? ReadKeyId(string token)
    {
        var dot = token.IndexOf('.');
        if (dot <= 0)
        {
            return null;
        }

        try
        {
            using var header = JsonDocument.Parse(Base64UrlDecode(token[..dot]));
            return header.RootElement.ValueKind == JsonValueKind.Object ? GetString(header.RootElement, "kid") : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement claims, string name) =>
        claims.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static DateTimeOffset? GetTime(JsonElement claims, string name) =>
        claims.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        s = (s.Length % 4) switch { 2 => s + "==", 3 => s + "=", 0 => s, _ => throw new FormatException("Invalid base64url.") };
        return Convert.FromBase64String(s);
    }
}
