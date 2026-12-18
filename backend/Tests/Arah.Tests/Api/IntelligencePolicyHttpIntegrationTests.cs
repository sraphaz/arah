using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// TI-202 pela API: a política do território (leitura por todos, mudança pela curadoria, histórico),
/// o efeito dela na fila (categoria, nota mínima, publicação automática, gravidade para avisar) e o
/// cenário de demonstração.
/// </summary>
public sealed class IntelligencePolicyHttpIntegrationTests
{
    private sealed record CategoryView(string Key, bool OnByDefault, bool NeverAutoPublish);

    private sealed record ChangeView(DateTime ChangedAtUtc, JsonElement Before, JsonElement After);

    private sealed record PolicyView(
        List<string> EnabledCategories, int ReviewThreshold, int ReviewSlaMinutes, string MinNotifySeverity,
        List<string> AutoPublishCategories, bool IsDefault, List<CategoryView> Categories,
        bool ViewerCanEdit, bool ViewerCanRunScenario, List<ChangeView> Changes);

    private sealed record ScenarioView(int SignalsCreated, int ReviewsOpened, int AutoPublished);

    private static async Task<(ApiFactory Factory, HttpClient Client, Territory Territory, string Admin)> SetupAsync()
    {
        var factory = new ApiFactory();
        var client = factory.CreateClient();
        var territory = new Territory(Guid.NewGuid(), null, "Socorro", "Município", TerritoryStatus.Active, "Socorro", "SP",
            -22.59, -46.53, DateTime.UtcNow, null, new[]
            {
                new TerritoryBoundaryPoint(-22.50, -46.65),
                new TerritoryBoundaryPoint(-22.50, -46.40),
                new TerritoryBoundaryPoint(-22.70, -46.40),
                new TerritoryBoundaryPoint(-22.70, -46.65),
            });
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ITerritoryRepository>().AddAsync(territory, CancellationToken.None);
            scope.ServiceProvider.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(territory.Id, new[] { FeatureFlag.IntelligenceEnabled });
        }

        var admin = await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        return (factory, client, territory, admin);
    }

    private static ExternalSignal Signal(string id, string category, string severity, double confidence = 0.8) =>
        new(Guid.NewGuid(), "world-monitor", id, Guid.NewGuid().ToString("N"), category, "x", severity,
            $"Sinal {id}", "resumo", "GDACS", null, "dados via World Monitor · fonte: GDACS", confidence,
            new GeoBoundingBox(-46.60, -22.65, -46.48, -22.54), null, new[] { "Socorro" },
            DateTime.UtcNow.AddMinutes(-30), DateTime.UtcNow.AddMinutes(-30), DateTime.UtcNow.AddHours(8), DateTime.UtcNow);

    private static async Task<SignalMatchStatus?> AssessAsync(ApiFactory factory, Territory territory, ExternalSignal signal)
    {
        using var scope = factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IIntelligenceStore>();
        await store.TryAddSignalAsync(signal, CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<SignalAssessmentService>().AssessAsync(new[] { signal }, CancellationToken.None);
        return (await store.GetMatchByPairAsync(signal.Id, territory.Id, CancellationToken.None))?.Status;
    }

    private static object Policy(string[] enabled, int threshold = 40, int sla = 60, string severity = "warning", string[]? auto = null) => new
    {
        enabledCategories = enabled,
        reviewThreshold = threshold,
        reviewSlaMinutes = sla,
        minNotifySeverity = severity,
        autoPublishCategories = auto ?? Array.Empty<string>(),
    };

    // AC-TI-202-1, AC-TI-202-3: leitura por todos, mudança só pela curadoria, histórico com antes e depois.
    [Fact]
    public async Task Policy_ReadByAll_ChangedByCuration_WithHistory()
    {
        var (factory, client, territory, admin) = await SetupAsync();
        using var _ = factory;
        using var __ = client;
        var url = $"api/v1/territories/{territory.Id}/intelligence/policy";

        var initial = (await client.GetFromJsonAsync<PolicyView>(url))!;
        Assert.True(initial.IsDefault);
        Assert.Equal(new[] { "clima", "desastre" }, initial.EnabledCategories);
        Assert.Equal(7, initial.Categories.Count);
        Assert.True(initial.Categories.Single(c => c.Key == "saude").NeverAutoPublish);
        Assert.True(initial.ViewerCanEdit);
        Assert.True(initial.ViewerCanRunScenario);
        Assert.Empty(initial.Changes);

        // Pedido incompleto e categoria sensível na publicação automática: 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(url, new { reviewThreshold = 50 })).StatusCode);
        var sensitive = await client.PutAsJsonAsync(url, Policy(new[] { "clima", "saude" }, auto: new[] { "saude" }));
        Assert.Equal(HttpStatusCode.BadRequest, sensitive.StatusCode);
        Assert.Contains("nunca publica", await sensitive.Content.ReadAsStringAsync());

        var updated = await client.PutAsJsonAsync(url, Policy(new[] { "clima", "desastre", "infraestrutura" }, threshold: 70, sla: 30, severity: "emergency"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var view = (await updated.Content.ReadFromJsonAsync<PolicyView>())!;
        Assert.False(view.IsDefault);
        Assert.Equal(70, view.ReviewThreshold);
        Assert.Equal(30, view.ReviewSlaMinutes);
        var change = Assert.Single(view.Changes);
        Assert.Equal(40, change.Before.GetProperty("reviewThreshold").GetInt32());
        Assert.Equal(70, change.After.GetProperty("reviewThreshold").GetInt32());

        // Quem não é da curadoria lê (transparência), mas não muda.
        var common = await AuthTestHelper.LoginForTokenAsync(client, "google", $"common-{Guid.NewGuid()}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", common);
        var asCommon = (await client.GetFromJsonAsync<PolicyView>(url))!;
        Assert.False(asCommon.ViewerCanEdit);
        Assert.False(asCommon.ViewerCanRunScenario);
        Assert.Equal(70, asCommon.ReviewThreshold);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(url, Policy(new[] { "clima" }))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"api/v1/territories/{territory.Id}/intelligence/scenario", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetRequiredService<InMemoryDataStore>().AuditEntries, e => e.Action == "intelligence.policy.updated");
    }

    // AC-TI-202-2: a política decide o que entra na fila, o que publica sozinho e quem é avisado.
    [Fact]
    public async Task Policy_DrivesTheQueue_AutoPublish_AndNotifications()
    {
        var (factory, client, territory, _) = await SetupAsync();
        using var __f = factory;
        using var __c = client;
        var url = $"api/v1/territories/{territory.Id}/intelligence/policy";

        // Modelo: infraestrutura desligada não entra; "atenção" (watch) com boa nota entra.
        Assert.Null(await AssessAsync(factory, territory, Signal("INF-1", "infraestrutura", "warning")));
        Assert.Equal(SignalMatchStatus.InReview, await AssessAsync(factory, territory, Signal("WATCH-1", "clima", "watch")));

        // Nota mínima 70: o mesmo tipo de sinal fica abaixo do corte.
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(url, Policy(new[] { "clima", "desastre" }, threshold: 70))).StatusCode);
        Assert.Equal(SignalMatchStatus.BelowThreshold, await AssessAsync(factory, territory, Signal("WATCH-2", "clima", "watch")));

        // Desastre publica sozinho (com selo); clima continua indo para a fila.
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(url, Policy(new[] { "clima", "desastre" }, auto: new[] { "desastre" }))).StatusCode);
        Assert.Equal(SignalMatchStatus.Published, await AssessAsync(factory, territory, Signal("AUTO-1", "desastre", "warning")));
        Assert.Equal(SignalMatchStatus.InReview, await AssessAsync(factory, territory, Signal("CLIMA-1", "clima", "warning")));

        // Avisar só emergência: o alerta "alerta" (warning) publica sem notificação; emergência notifica.
        using (var members = factory.Services.CreateScope())
            await members.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
                new TerritoryMembership(Guid.NewGuid(), Guid.NewGuid(), territory.Id, MembershipRole.Resident, ResidencyVerification.GeoVerified, DateTime.UtcNow, null, DateTime.UtcNow),
                CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(url, Policy(new[] { "clima", "desastre" }, severity: "emergency", auto: new[] { "desastre" }))).StatusCode);
        using var scope = factory.Services.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<InMemoryDataStore>().OutboxMessages;
        int Alerts() => outbox.Count(m => m.Type == "notification.dispatch" && m.PayloadJson.Contains("\"intelligence.alert\""));
        var before = Alerts();
        Assert.Equal(SignalMatchStatus.Published, await AssessAsync(factory, territory, Signal("AUTO-2", "desastre", "warning")));
        Assert.Equal(before, Alerts());
        Assert.Equal(SignalMatchStatus.Published, await AssessAsync(factory, territory, Signal("AUTO-3", "desastre", "emergency")));
        Assert.Equal(before + 1, Alerts());
    }

    // AC-TI-202-4: o cenário de demonstração passa sinais fictícios pela fila do território.
    [Fact]
    public async Task Scenario_CreatesFictitiousSignals_ThroughTheSameQueue()
    {
        var (factory, client, territory, _) = await SetupAsync();
        using var __f = factory;
        using var __c = client;
        var url = $"api/v1/territories/{territory.Id}/intelligence/scenario";

        var response = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<ScenarioView>())!;
        Assert.Equal(3, result.SignalsCreated);
        Assert.Equal(3, result.ReviewsOpened);
        Assert.Equal(0, result.AutoPublished);

        var items = await client.GetFromJsonAsync<List<JsonElement>>($"api/v1/territories/{territory.Id}/work-items?type=SIGNALREVIEW");
        Assert.Equal(3, items!.Count);
        Assert.All(items, i =>
        {
            using var payload = JsonDocument.Parse(i.GetProperty("payloadJson").GetString()!);
            Assert.Equal(IntelligenceScenarioService.Attribution, payload.RootElement.GetProperty("attribution").GetString());
        });

        using (var scope = factory.Services.CreateScope())
            scope.ServiceProvider.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(territory.Id, Array.Empty<FeatureFlag>());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"api/v1/territories/{Guid.NewGuid()}/intelligence/scenario", null)).StatusCode);
    }
}
