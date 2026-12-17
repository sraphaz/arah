using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// AC-TI-102-4 pela API: rotas da inteligência só para SystemAdmin, <c>off</c> obrigatório, e o
/// desligamento de emergência gravado e auditado nas duas direções.
/// </summary>
public sealed class AdminIntelligenceApiTests
{
    private const string Status = "api/v1/admin/intelligence";
    private const string Emergency = "api/v1/admin/intelligence/emergency-off";

    [Fact]
    public async Task AcTi1024_OnlySystemAdmins_AndTheSwitchIsAuditedBothWays()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Status)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Emergency, new { off = true })).StatusCode);

        var common = await AuthTestHelper.LoginForTokenAsync(client, "google", $"common-{Guid.NewGuid()}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", common);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Status)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Emergency, new { off = true })).StatusCode);

        var admin = await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);

        var before = await client.GetFromJsonAsync<StatusView>(Status);
        Assert.False(before!.Enabled);   // nasce desligada
        Assert.False(before.EmergencyOff);

        // Sem o campo não vira false: 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Emergency, new { })).StatusCode);

        var audit = factory.Services.GetRequiredService<InMemoryDataStore>().AuditEntries;
        var auditBefore = audit.Count;

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Emergency, new { off = true })).StatusCode);
        Assert.True((await client.GetFromJsonAsync<StatusView>(Status))!.EmergencyOff);
        Assert.Contains(audit.Skip(auditBefore), e => e.Action == "intelligence.emergency_off");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Emergency, new { off = false })).StatusCode);
        Assert.False((await client.GetFromJsonAsync<StatusView>(Status))!.EmergencyOff);
        Assert.Contains(audit.Skip(auditBefore), e => e.Action == "intelligence.emergency_on");
    }

    private sealed record StatusView(bool Enabled, bool EmergencyOff);
}
