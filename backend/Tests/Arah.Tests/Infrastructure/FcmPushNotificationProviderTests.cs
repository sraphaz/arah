using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arah.Infrastructure.Notifications;
using Arah.Infrastructure.Outbox;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Push pelo FCM HTTP v1: conta de serviço lida do deploy, JWT RS256 assinado, token de acesso trocado e
/// guardado, uma mensagem por aparelho e os tokens que o FCM diz não existirem mais.
/// </summary>
public sealed class FcmPushNotificationProviderTests
{
    private sealed class FakeGoogle : HttpMessageHandler
    {
        public int TokenRequests { get; private set; }
        public List<(string Token, string Body)> Sends { get; } = new();
        public Func<string, HttpStatusCode> StatusFor { get; init; } = _ => HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            if (request.RequestUri!.Host == "oauth2.googleapis.com")
            {
                TokenRequests++;
                Assert.Contains("grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer", body);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"ya29.test\",\"expires_in\":3600}") };
            }

            Assert.Equal("https://fcm.googleapis.com/v1/projects/arah-test/messages:send", request.RequestUri.ToString());
            Assert.Equal("Bearer ya29.test", request.Headers.Authorization!.ToString());
            using var doc = JsonDocument.Parse(body);
            var token = doc.RootElement.GetProperty("message").GetProperty("token").GetString()!;
            lock (Sends) Sends.Add((token, body));
            var status = StatusFor(token);
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(status == HttpStatusCode.NotFound
                    ? "{\"error\":{\"status\":\"NOT_FOUND\",\"details\":[{\"errorCode\":\"UNREGISTERED\"}]}}"
                    : "{\"name\":\"projects/arah-test/messages/1\"}")
            };
        }
    }

    private static (FirebasePushOptions Options, RSA Key) Options()
    {
        var key = RSA.Create(2048);
        var json = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["type"] = "service_account",
            ["project_id"] = "arah-test",
            ["client_email"] = $"push-{Guid.NewGuid():N}@arah-test.iam.gserviceaccount.com",
            ["private_key"] = key.ExportPkcs8PrivateKeyPem(),
            ["token_uri"] = "https://oauth2.googleapis.com/token"
        });
        return (new FirebasePushOptions { ServiceAccountJsonBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json)) }, key);
    }

    [Fact]
    public void ServiceAccount_IsReadFromTheDeploy_AndTheAssertionIsSignedWithIt()
    {
        var (options, key) = Options();
        var account = options.ReadServiceAccount();
        Assert.NotNull(account);
        Assert.Equal("arah-test", account!.ProjectId);
        Assert.Null(new FirebasePushOptions { ServiceAccountJson = "{}" }.ReadServiceAccount());
        Assert.Null(new FirebasePushOptions { ServiceAccountJsonBase64 = "não é base64" }.ReadServiceAccount());

        var jwt = FcmPushNotificationProvider.CreateAssertion(account, "https://oauth2.googleapis.com/token", DateTimeOffset.UtcNow);
        var parts = jwt.Split('.');
        Assert.Equal(3, parts.Length);
        static byte[] B64(string s) => Convert.FromBase64String(s.Replace('-', '+').Replace('_', '/').PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        Assert.True(key.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), B64(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        using var claims = JsonDocument.Parse(B64(parts[1]));
        Assert.Equal(account.ClientEmail, claims.RootElement.GetProperty("iss").GetString());
        Assert.Equal("https://www.googleapis.com/auth/firebase.messaging", claims.RootElement.GetProperty("scope").GetString());
    }

    [Fact]
    public async Task Batch_SendsOneMessagePerDevice_ReusesTheAccessToken_AndReportsGoneTokens()
    {
        var (options, _) = Options();
        var google = new FakeGoogle { StatusFor = token => token == "gone" ? HttpStatusCode.NotFound : HttpStatusCode.OK };
        var provider = new FcmPushNotificationProvider(new HttpClient(google), options, NullLogger<FcmPushNotificationProvider>.Instance);

        var result = await provider.SendBatchDetailedAsync(
            new[] { ("alive", "android"), ("gone", "ios"), ("alive", "android") },
            "Você recebeu A̧ 30", "Dona Marta enviou Aratá.",
            new Dictionary<string, string> { ["kind"] = "wallet.received", ["territoryId"] = "t1" });

        Assert.Equal(1, result.Sent);
        Assert.Equal(new[] { "gone" }, result.InvalidTokens);
        Assert.Equal(2, google.Sends.Count); // token repetido vai uma vez só
        Assert.Equal(1, google.TokenRequests); // o token de acesso é reaproveitado
        var sent = google.Sends.First(s => s.Token == "alive").Body;
        Assert.Contains("\"kind\":\"wallet.received\"", sent);
        Assert.Contains("\"priority\":\"HIGH\"", sent);
    }

    [Fact]
    public void GoneTokens_AreRecognized_AndPushDataCarriesKindAndNotification()
    {
        Assert.True(FcmPushNotificationProvider.IsInvalidToken(HttpStatusCode.NotFound, ""));
        Assert.True(FcmPushNotificationProvider.IsInvalidToken(HttpStatusCode.BadRequest,
            "{\"error\":{\"message\":\"The registration token is not a valid FCM registration token\"}}"));
        Assert.False(FcmPushNotificationProvider.IsInvalidToken(HttpStatusCode.InternalServerError, "{}"));
        Assert.False(FcmPushNotificationProvider.IsInvalidToken(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"Invalid JSON payload\"}}"));

        var id = Guid.NewGuid();
        var data = OutboxDispatcherWorker.PushData("stay.accepted", id, new Dictionary<string, string> { ["listingId"] = "l1", ["kind"] = "ignored" });
        Assert.Equal("stay.accepted", data["kind"]);
        Assert.Equal(id.ToString(), data["notificationId"]);
        Assert.Equal("l1", data["listingId"]);
    }
}
