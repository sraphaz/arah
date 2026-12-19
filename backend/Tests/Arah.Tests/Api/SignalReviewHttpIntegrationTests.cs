using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Feed;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Infrastructure.InMemory;
using Arah.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// TI-2 e TI-3 pela API: sinal relevante abre item na fila da curadoria; decisão com justificativa,
/// 409 na segunda; aprovar publica alerta com fonte (feed, mapa, notificação), linha do tempo só de
/// acréscimos e encerramento.
/// </summary>
public sealed class SignalReviewHttpIntegrationTests
{
    private sealed record WorkItemView(Guid Id, string Type, string Status, string? PayloadJson);

    private sealed record DecideView(string Status, Guid? PublishedPostId);

    private sealed record TimelineView(string Kind, string Text);

    private sealed record AreaView(double West, double South, double East, double North, double CenterLatitude, double CenterLongitude);

    private sealed record AlertView(Guid Id, Guid? PostId, string Title, string Status, string SourceBlock, bool AutoPublished, List<TimelineView> Timeline, bool ViewerCanUpdate, AreaView? Area);

    private static async Task<(ApiFactory Factory, HttpClient Client, Territory Territory)> SetupAsync()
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
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ITerritoryRepository>().AddAsync(territory, CancellationToken.None);
        scope.ServiceProvider.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(territory.Id, new[] { FeatureFlag.IntelligenceEnabled });
        return (factory, client, territory);
    }

    private static ExternalSignal Signal(string externalId, DateTime? expires, string severity = "warning") =>
        new(Guid.NewGuid(), "world-monitor", externalId, Guid.NewGuid().ToString("N"), "desastre", "flood", severity,
            $"Enchente no Rio do Peixe ({externalId})", "Nível do rio subindo.", "GDACS", "https://gdacs.example/x",
            "dados via World Monitor · fonte: GDACS", 0.8, new GeoBoundingBox(-46.60, -22.65, -46.48, -22.54), null,
            new[] { "Socorro" }, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(-1), expires, DateTime.UtcNow);

    private static async Task<WorkItemView> OpenReviewAsync(ApiFactory factory, HttpClient client, Territory territory, ExternalSignal signal)
    {
        using (var scope = factory.Services.CreateScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IIntelligenceStore>();
            Assert.True(await store.TryAddSignalAsync(signal, CancellationToken.None));
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<SignalAssessmentService>().AssessAsync(new[] { signal }, CancellationToken.None));
        }

        var items = await client.GetFromJsonAsync<List<WorkItemView>>($"api/v1/territories/{territory.Id}/work-items?type=SIGNALREVIEW");
        return Assert.Single(items!, i => i.PayloadJson!.Contains(signal.ExternalId));
    }

    private static string Decide(Territory t, Guid workItemId) => $"api/v1/territories/{t.Id}/intelligence/reviews/{workItemId}/decide";

    // AC-TI-201-1, AC-TI-201-2, AC-TI-201-4, AC-TI-301-1, AC-TI-301-2, AC-TI-301-4
    [Fact]
    public async Task ReviewThenPublish_EndToEnd()
    {
        var (factory, client, territory) = await SetupAsync();
        using var _ = factory;
        using var __ = client;

        // Uma pessoa do território, para conferir a notificação.
        var member = await AuthTestHelper.LoginAndGetResponseAsync(client, "google", $"resident-{Guid.NewGuid()}");
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<ITerritoryMembershipRepository>().AddAsync(
                new TerritoryMembership(Guid.NewGuid(), member.User.Id, territory.Id, MembershipRole.Resident, ResidencyVerification.GeoVerified, DateTime.UtcNow, null, DateTime.UtcNow),
                CancellationToken.None);

        var admin = await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);

        var signal = Signal("FL-1", DateTime.UtcNow.AddHours(12));
        var item = await OpenReviewAsync(factory, client, territory, signal);
        Assert.Equal("SIGNALREVIEW", item.Type);
        using (var payload = JsonDocument.Parse(item.PayloadJson!))
        {
            Assert.Equal("dados via World Monitor · fonte: GDACS", payload.RootElement.GetProperty("attribution").GetString());
            Assert.Equal(3, payload.RootElement.GetProperty("scoreParts").GetArrayLength()); // nota em parcelas
            Assert.True(payload.RootElement.GetProperty("score").GetInt32() >= 40);
        }

        // O "concluir" genérico da fila não serve para sinal (fecharia sem decisão nem publicação).
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"api/v1/territories/{territory.Id}/work-items/{item.Id}/complete", new { outcome = "APPROVED" })).StatusCode);

        // Recusar e ajustar sem justificativa: 400. Quem não é da curadoria: 403.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Decide(territory, item.Id), new { outcome = "REJECT" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Decide(territory, item.Id), new { outcome = "ADJUST", title = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Decide(territory, item.Id), new { outcome = "MAYBE" })).StatusCode);
        var common = await AuthTestHelper.LoginForTokenAsync(client, "google", $"common-{Guid.NewGuid()}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", common);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Decide(territory, item.Id), new { outcome = "APPROVE" })).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);

        // Ajustar com justificativa publica (a aprovação é a decisão humana de publicar).
        var decided = await client.PostAsJsonAsync(Decide(territory, item.Id),
            new { outcome = "ADJUST", notes = "Título mais claro", title = "Rio do Peixe pode transbordar", severity = "emergency" });
        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        var view = await decided.Content.ReadFromJsonAsync<DecideView>();
        Assert.Equal("Published", view!.Status);
        Assert.NotNull(view.PublishedPostId);

        // Segunda decisão: 409 already_reviewed; a primeira fica.
        var again = await client.PostAsJsonAsync(Decide(territory, item.Id), new { outcome = "REJECT", notes = "mudei de ideia" });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("already_reviewed", await again.Content.ReadAsStringAsync());

        using (var scope = factory.Services.CreateScope())
        {
            var post = await scope.ServiceProvider.GetRequiredService<IFeedRepository>().GetPostAsync(view.PublishedPostId!.Value, CancellationToken.None);
            Assert.NotNull(post);
            Assert.Equal(PostType.Alert, post!.Type);
            Assert.Equal(PostStatus.Published, post.Status);
            Assert.Equal("Rio do Peixe pode transbordar", post.Title);
            Assert.Contains("Fonte: dados via World Monitor · fonte: GDACS — https://gdacs.example/x", post.Content); // bloco de fonte
            Assert.Contains("inteligencia", post.Tags);
            var anchors = await scope.ServiceProvider.GetRequiredService<IPostGeoAnchorRepository>().ListByPostIdsAsync(new[] { post.Id }, CancellationToken.None);
            Assert.Single(anchors); // aparece no mapa

            var data = scope.ServiceProvider.GetRequiredService<InMemoryDataStore>();
            var dispatch = data.OutboxMessages.Where(m => m.Type == "notification.dispatch")
                .Select(m => JsonSerializer.Deserialize<NotificationDispatchPayload>(m.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
                .Single(p => p.Kind == "intelligence.alert");
            Assert.Contains(member.User.Id, dispatch.Recipients);
            Assert.Contains(data.AuditEntries, e => e.Action == "intelligence.review.adjust");
            Assert.Contains(data.AuditEntries, e => e.Action == "intelligence.alert.published");
        }

        // Alerta pela jornada: lista, detalhe com a linha do tempo, atualização (só curadoria) e encerramento.
        var alerts = await client.GetFromJsonAsync<List<AlertView>>($"api/v1/territories/{territory.Id}/intelligence/alerts");
        var alert = Assert.Single(alerts!);
        Assert.Equal("active", alert.Status);
        Assert.StartsWith("Fonte: ", alert.SourceBlock);
        Assert.False(alert.AutoPublished);
        var detailUrl = $"api/v1/territories/{territory.Id}/intelligence/alerts/{alert.Id}";
        var detail = (await client.GetFromJsonAsync<AlertView>(detailUrl))!;
        Assert.Equal("Published", Assert.Single(detail.Timeline).Kind);
        Assert.True(detail.ViewerCanUpdate); // a curadoria vê o botão de atualizar
        Assert.NotNull(detail.Area); // onde o alerta vale, para o mapa
        Assert.Equal(-22.595, detail.Area!.CenterLatitude, 3);
        Assert.Equal(-46.54, detail.Area.CenterLongitude, 3);
        // Do post do feed para o alerta, direto (o post tem o mesmo id do alerta).
        Assert.Equal(alert.Id, (await client.GetFromJsonAsync<AlertView>($"api/v1/territories/{territory.Id}/intelligence/alerts/by-post/{view.PublishedPostId}"))!.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"api/v1/territories/{territory.Id}/intelligence/alerts/by-post/{Guid.NewGuid()}")).StatusCode);

        // O post do alerta não se edita nem se apaga pelo feed: muda só pela linha do tempo.
        using (var scope = factory.Services.CreateScope())
        {
            var edits = scope.ServiceProvider.GetRequiredService<Arah.Application.Services.PostEditService>();
            var edit = await edits.EditPostAsync(view.PublishedPostId!.Value, (await scope.ServiceProvider.GetRequiredService<IFeedRepository>().GetPostAsync(view.PublishedPostId.Value, CancellationToken.None))!.AuthorUserId,
                "outro", "sem fonte", null, null, CancellationToken.None);
            Assert.False(edit.IsSuccess);
        }

        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"api/v1/feed/{view.PublishedPostId}?territoryId={territory.Id}")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", common);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"{detailUrl}/updates", new { text = "oi" })).StatusCode);
        Assert.False((await client.GetFromJsonAsync<AlertView>(detailUrl))!.ViewerCanUpdate);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{detailUrl}/updates", new { text = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"{detailUrl}/updates", new { text = "Defesa Civil interditou a ponte." })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"{detailUrl}/updates", new { text = "Rio baixou.", resolved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"{detailUrl}/updates", new { text = "de novo" })).StatusCode);

        var ended = await client.GetFromJsonAsync<AlertView>(detailUrl);
        Assert.Equal("ended", ended!.Status);
        Assert.Equal(new[] { "Published", "Update", "Resolved" }, ended.Timeline.Select(t => t.Kind)); // só acréscimos, em ordem
        using (var scope = factory.Services.CreateScope())
        {
            var post = await scope.ServiceProvider.GetRequiredService<IFeedRepository>().GetPostAsync(view.PublishedPostId!.Value, CancellationToken.None);
            Assert.Equal(PostStatus.Hidden, post!.Status); // saiu do feed e do mapa
        }
    }

    // AC-TI-201-3, AC-TI-301-3: sem validade não publica (pede validade no ajuste); vencido sai da fila.
    [Fact]
    public async Task NoValidity_NeedsAdjustWithValidity_AndExpiredLeavesTheQueue()
    {
        var (factory, client, territory) = await SetupAsync();
        using var _ = factory;
        using var __ = client;
        var admin = await AuthTestHelper.LoginForTokenAsync(client, "google", "admin-external");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin);

        var noValidity = await OpenReviewAsync(factory, client, territory, Signal("NV-1", expires: null));
        var approve = await client.PostAsJsonAsync(Decide(territory, noValidity.Id), new { outcome = "APPROVE" });
        Assert.Equal(HttpStatusCode.BadRequest, approve.StatusCode);
        Assert.Contains("validade", await approve.Content.ReadAsStringAsync());
        var adjusted = await client.PostAsJsonAsync(Decide(territory, noValidity.Id),
            new { outcome = "ADJUST", notes = "Vale até amanhã cedo", validUntilUtc = DateTime.UtcNow.AddHours(6) });
        Assert.Equal(HttpStatusCode.OK, adjusted.StatusCode);
        Assert.Equal("Published", (await adjusted.Content.ReadFromJsonAsync<DecideView>())!.Status);

        // Sinal que vence enquanto espera: a varredura tira da fila e não deixa aprovar.
        var soon = Signal("EX-1", DateTime.UtcNow.AddSeconds(2));
        var expiring = await OpenReviewAsync(factory, client, territory, soon);
        await Task.Delay(TimeSpan.FromSeconds(3));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Decide(territory, expiring.Id), new { outcome = "APPROVE" })).StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(1, (await scope.ServiceProvider.GetRequiredService<SignalReviewSweepService>().SweepAsync(CancellationToken.None)).Expired);
        var items = await client.GetFromJsonAsync<List<WorkItemView>>($"api/v1/territories/{territory.Id}/work-items?type=SIGNALREVIEW");
        Assert.Equal("Cancelled", items!.Single(i => i.Id == expiring.Id).Status, ignoreCase: true);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Decide(territory, expiring.Id), new { outcome = "REJECT", notes = "x" })).StatusCode);
    }

    // AC-TI-201-1: território sem a inteligência ligada não recebe nada.
    [Fact]
    public async Task TerritoryWithoutTheFlag_GetsNoReview()
    {
        var (factory, client, territory) = await SetupAsync();
        using var _ = factory;
        using var __ = client;
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IFeatureFlagService>().SetEnabledFlags(territory.Id, Array.Empty<FeatureFlag>());
        var signal = Signal("OFF-1", DateTime.UtcNow.AddHours(5));
        await scope.ServiceProvider.GetRequiredService<IIntelligenceStore>().TryAddSignalAsync(signal, CancellationToken.None);
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<SignalAssessmentService>().AssessAsync(new[] { signal }, CancellationToken.None));
    }

    // AC-TI-301-1: publicação que parou no meio (decisão gravada, post não) é retomada pela varredura, sem duplicar.
    [Fact]
    public async Task StrandedPublication_IsResumedOnce_WithoutDuplicates()
    {
        var (factory, client, territory) = await SetupAsync();
        using var _ = factory;
        using var __ = client;
        using var scope = factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IIntelligenceStore>();
        var signal = Signal("ST-1", DateTime.UtcNow.AddHours(4));
        await store.TryAddSignalAsync(signal, CancellationToken.None);
        var decidedAt = DateTime.UtcNow.AddMinutes(-10);
        var match = new SignalTerritoryMatch(Guid.NewGuid(), signal.Id, territory.Id, 80, Array.Empty<ScorePart>(), SignalMatchStatus.Approved,
            null, decidedAt, Guid.NewGuid(), decidedAt, null, null, null, null, null, null, null, signal.ExpiresAtUtc);
        Assert.True(await store.TryAddMatchAsync(match, CancellationToken.None));

        var sweep = scope.ServiceProvider.GetRequiredService<SignalReviewSweepService>();
        Assert.Equal(1, (await sweep.SweepAsync(CancellationToken.None)).PublicationsResumed);
        Assert.Equal(0, (await sweep.SweepAsync(CancellationToken.None)).PublicationsResumed);

        var stored = await store.GetMatchAsync(match.Id, CancellationToken.None);
        Assert.Equal(SignalMatchStatus.Published, stored!.Status);
        Assert.Equal(match.Id, stored.PublishedPostId);
        Assert.NotNull(await scope.ServiceProvider.GetRequiredService<IFeedRepository>().GetPostAsync(match.Id, CancellationToken.None));
    }
}
