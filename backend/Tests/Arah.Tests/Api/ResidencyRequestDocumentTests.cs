using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// Comprovante do pedido para morar: privado, enviado por visitante, baixado só pela curadoria.
/// </summary>
public sealed class ResidencyRequestDocumentTests
{
    private static readonly Guid PilotTerritoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly byte[] Jpeg =
    {
        0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01,
        0x00, 0x01, 0x00, 0x00, 0xFF, 0xD9,
    };

    private static MultipartFormDataContent JpegForm()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Jpeg);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(file, "file", "conta-de-luz.jpg");
        return content;
    }

    [Fact]
    public async Task Upload_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            $"api/v1/memberships/{PilotTerritoryId}/residency-request/document", JpegForm());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Visitor_Uploads_AndOnlyCurationCanDownload()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var visitorToken = await AuthTestHelper.LoginForTokenAsync(client, "google", "residency-proof-visitor");
        AuthTestHelper.SetupAuthenticatedClient(client, visitorToken);

        var upload = await client.PostAsync(
            $"api/v1/memberships/{PilotTerritoryId}/residency-request/document", JpegForm());
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var body = await upload.Content.ReadFromJsonAsync<JsonElement>();
        var evidenceId = body.GetProperty("evidenceId").GetGuid();
        Assert.NotEqual(Guid.Empty, evidenceId);

        // Quem enviou não baixa pelo endpoint da curadoria (a API recusa com 401/403).
        var asVisitor = await client.GetAsync(
            $"api/v1/territories/{PilotTerritoryId}/evidences/{evidenceId}/download");
        Assert.Contains(asVisitor.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });

        var curatorToken = await AuthTestHelper.LoginForTokenAsync(client, "google", "curator-external");
        AuthTestHelper.SetAuthHeader(client, curatorToken);
        var asCurator = await client.GetAsync(
            $"api/v1/territories/{PilotTerritoryId}/evidences/{evidenceId}/download");
        Assert.Equal(HttpStatusCode.OK, asCurator.StatusCode);
        Assert.Equal(Jpeg, await asCurator.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Upload_WithUnsupportedType_Returns400()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "residency-proof-visitor-2");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(new byte[] { 1, 2, 3 });
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "nota.txt");

        var response = await client.PostAsync(
            $"api/v1/memberships/{PilotTerritoryId}/residency-request/document", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
