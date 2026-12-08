using System.Net;
using System.Net.Http.Headers;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Rotas internas de administração: sem login 401, conta comum 403.</summary>
public sealed class AdminEndpointsAccessTests
{
    [Theory]
    [InlineData("GET", "api/v1/admin/cache-metrics")]
    [InlineData("POST", "api/v1/admin/cache-metrics/reset")]
    [InlineData("GET", "api/v1/admin/media-storage-config/active")]
    public async Task CacheMetricsController_AndStorageConfig_AreForSystemAdminsOnly(string method, string path)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var anonymous = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", $"common-{Guid.NewGuid()}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var common = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.Equal(HttpStatusCode.Forbidden, common.StatusCode);
    }
}
