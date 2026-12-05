using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Notifications;

/// <summary>
/// Configuração do push pelo Firebase Cloud Messaging (API HTTP v1), seção "Firebase". A conta de
/// serviço é segredo: vai só como variável de ambiente do deploy (nunca no repositório).
/// </summary>
public sealed class FirebasePushOptions
{
    public const string SectionName = "Firebase";

    /// <summary>Id do projeto (se vazio, usa o <c>project_id</c> da conta de serviço).</summary>
    public string? ProjectId { get; set; }

    /// <summary>JSON da conta de serviço do Firebase (o arquivo baixado no console).</summary>
    public string? ServiceAccountJson { get; set; }

    /// <summary>O mesmo JSON em base64 (mais fácil de pôr numa variável de ambiente).</summary>
    public string? ServiceAccountJsonBase64 { get; set; }

    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>Quantos envios simultâneos por lote.</summary>
    public int MaxParallelSends { get; set; } = 8;

    /// <summary>A conta de serviço lida (null se não configurada ou inválida).</summary>
    public FirebaseServiceAccount? ReadServiceAccount()
    {
        var json = ServiceAccountJson;
        if (string.IsNullOrWhiteSpace(json) && !string.IsNullOrWhiteSpace(ServiceAccountJsonBase64))
        {
            try
            {
                json = Encoding.UTF8.GetString(Convert.FromBase64String(ServiceAccountJsonBase64.Trim()));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var account = JsonSerializer.Deserialize<FirebaseServiceAccount>(json);
            return account is { ClientEmail.Length: > 0, PrivateKey.Length: > 0 } ? account : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Campos usados da conta de serviço do Google.</summary>
public sealed class FirebaseServiceAccount
{
    [JsonPropertyName("project_id")] public string? ProjectId { get; set; }
    [JsonPropertyName("client_email")] public string ClientEmail { get; set; } = string.Empty;
    [JsonPropertyName("private_key")] public string PrivateKey { get; set; } = string.Empty;
    [JsonPropertyName("token_uri")] public string? TokenUri { get; set; }
}

/// <summary>
/// Push pelo FCM HTTP v1: assina um JWT (RS256) com a conta de serviço, troca por um token de acesso
/// (guardado até perto de expirar) e envia uma mensagem por aparelho. Token que o FCM diz não existir
/// mais (404 UNREGISTERED, ou 400 de token inválido) volta em <see cref="PushBatchResult.InvalidTokens"/>.
/// </summary>
public sealed class FcmPushNotificationProvider : IPushNotificationProvider
{
    private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";
    private const string DefaultTokenUri = "https://oauth2.googleapis.com/token";

    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static (string Token, DateTimeOffset ExpiresAt, string Account)? _cachedToken;

    private readonly HttpClient _http;
    private readonly FirebasePushOptions _options;
    private readonly FirebaseServiceAccount _account;
    private readonly string _projectId;
    private readonly ILogger<FcmPushNotificationProvider> _logger;

    public FcmPushNotificationProvider(HttpClient http, FirebasePushOptions options, ILogger<FcmPushNotificationProvider> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;
        _account = options.ReadServiceAccount()
            ?? throw new InvalidOperationException("Firebase service account is not configured.");
        _projectId = !string.IsNullOrWhiteSpace(options.ProjectId) ? options.ProjectId.Trim() : _account.ProjectId
            ?? throw new InvalidOperationException("Firebase project id is not configured.");
    }

    public async Task<bool> SendAsync(
        string deviceToken,
        string platform,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default) =>
        await SendOneAsync(deviceToken, title, body, data, cancellationToken) == SendOutcome.Sent;

    public async Task<int> SendBatchAsync(
        IReadOnlyCollection<(string DeviceToken, string Platform)> devices,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default) =>
        (await SendBatchDetailedAsync(devices, title, body, data, cancellationToken)).Sent;

    public async Task<PushBatchResult> SendBatchDetailedAsync(
        IReadOnlyCollection<(string DeviceToken, string Platform)> devices,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        var tokens = devices.Select(d => d.DeviceToken).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct().ToList();
        if (tokens.Count == 0) return PushBatchResult.None;

        var sent = 0;
        var invalid = new List<string>();
        using var gate = new SemaphoreSlim(Math.Max(1, _options.MaxParallelSends));
        var tasks = tokens.Select(async token =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                var outcome = await SendOneAsync(token, title, body, data, cancellationToken);
                lock (invalid)
                {
                    if (outcome == SendOutcome.Sent) sent++;
                    else if (outcome == SendOutcome.InvalidToken) invalid.Add(token);
                }
            }
            finally
            {
                gate.Release();
            }
        });
        await Task.WhenAll(tasks);
        return new PushBatchResult(sent, invalid);
    }

    private enum SendOutcome { Sent, InvalidToken, Failed }

    private async Task<SendOutcome> SendOneAsync(
        string token, string title, string body, IReadOnlyDictionary<string, string>? data, CancellationToken ct)
    {
        try
        {
            var accessToken = await GetAccessTokenAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send")
            {
                Content = JsonContent.Create(BuildMessage(token, title, body, data))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await _http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return SendOutcome.Sent;

            var error = await response.Content.ReadAsStringAsync(ct);
            if (IsInvalidToken(response.StatusCode, error)) return SendOutcome.InvalidToken;
            // Token de acesso recusado (revogado antes da hora): o próximo envio pede outro.
            if (response.StatusCode == HttpStatusCode.Unauthorized) _cachedToken = null;
            _logger.LogWarning("FCM send failed with {Status}: {Error}", (int)response.StatusCode, Truncate(error));
            return SendOutcome.Failed;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CryptographicException)
        {
            _logger.LogWarning(ex, "FCM send failed");
            return SendOutcome.Failed;
        }
    }

    /// <summary>A mensagem do FCM: notificação visível, dados para o app abrir o assunto, prioridade alta.</summary>
    public static object BuildMessage(string token, string title, string body, IReadOnlyDictionary<string, string>? data) => new
    {
        message = new
        {
            token,
            notification = new { title, body },
            data = data?.Where(kv => kv.Value is not null).ToDictionary(kv => kv.Key, kv => kv.Value) ?? new Dictionary<string, string>(),
            android = new { priority = "HIGH" },
            apns = new { payload = new { aps = new { sound = "default" } } }
        }
    };

    /// <summary>Token que não existe mais: 404 UNREGISTERED, ou 400 apontando o token como inválido.</summary>
    public static bool IsInvalidToken(HttpStatusCode status, string errorBody) =>
        status == HttpStatusCode.NotFound
        || errorBody.Contains("UNREGISTERED", StringComparison.Ordinal)
        || (status == HttpStatusCode.BadRequest && errorBody.Contains("registration token", StringComparison.OrdinalIgnoreCase));

    private async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var cached = _cachedToken;
        if (cached is { } c && c.Account == _account.ClientEmail && c.ExpiresAt > now.AddMinutes(5)) return c.Token;

        await TokenLock.WaitAsync(ct);
        try
        {
            cached = _cachedToken;
            if (cached is { } again && again.Account == _account.ClientEmail && again.ExpiresAt > now.AddMinutes(5))
                return again.Token;

            var tokenUri = string.IsNullOrWhiteSpace(_account.TokenUri) ? DefaultTokenUri : _account.TokenUri!;
            var assertion = CreateAssertion(_account, tokenUri, now);
            using var response = await _http.PostAsync(tokenUri, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion
            }), ct);
            var json = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Google token exchange failed ({(int)response.StatusCode}): {Truncate(json)}");
            using var doc = JsonDocument.Parse(json);
            var token = doc.RootElement.GetProperty("access_token").GetString()
                ?? throw new HttpRequestException("Google token exchange returned no access token.");
            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 3600;
            _cachedToken = (token, now.AddSeconds(expiresIn), _account.ClientEmail);
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    /// <summary>JWT RS256 da conta de serviço pedindo o escopo do FCM (válido por 1 hora).</summary>
    public static string CreateAssertion(FirebaseServiceAccount account, string audience, DateTimeOffset now)
    {
        var header = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", typ = "JWT" }));
        var claims = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new
        {
            iss = account.ClientEmail,
            scope = Scope,
            aud = audience,
            iat = now.ToUnixTimeSeconds(),
            exp = now.AddHours(1).ToUnixTimeSeconds()
        }));
        var unsigned = $"{header}.{claims}";
        using var rsa = RSA.Create();
        rsa.ImportFromPem(account.PrivateKey.Replace("\\n", "\n"));
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64Url(signature)}";
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Truncate(string text) => text.Length > 300 ? text[..300] : text;
}
