using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Intelligence;
using Arah.Infrastructure.Intelligence;
using Arah.Infrastructure.Intelligence.Providers.WorldMonitor;
using Xunit;

namespace Arah.Tests.Intelligence;

/// <summary>TI-202 (política por território) e TI-701 (contrato do provedor e quebra de formato).</summary>
public sealed class IntelligencePolicyAndContractTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Arah.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Arah.sln não encontrado");
    }

    private static string Contracts => Path.Combine(RepoRoot(), "docs", "contracts", "world-monitor");

    // AC-TI-202-1: território sem política usa o modelo do piloto.
    [Fact]
    public void AcTi2021_Default_FollowsThePilotModel()
    {
        var p = IntelligencePolicyRules.Default(Guid.NewGuid(), autoPublish: new[] { "desastre", "saude", "infraestrutura" });
        Assert.Equal(new[] { "clima", "desastre" }, p.EnabledCategories);
        Assert.Equal(40, p.ReviewThreshold);
        Assert.Equal(60, p.ReviewSlaMinutes);
        Assert.Equal("warning", p.MinNotifySeverity);
        // Só o que está ligado e não é sensível publica sozinho.
        Assert.Equal(new[] { "desastre" }, p.AutoPublishCategories);
        Assert.True(p.IsDefault);
        Assert.True(p.Notifies("emergency"));
        Assert.True(p.Notifies("warning"));
        Assert.False(p.Notifies("watch"));
    }

    // AC-TI-202-2: categoria sensível nunca publica sozinha; limites e categorias conhecidas.
    [Theory]
    [InlineData("saude", "nunca publica")]
    [InlineData("deslocamento", "nunca publica")]
    [InlineData("noticias", "nunca publica")]
    [InlineData("infraestrutura", "precisa estar ligada")]
    public void AcTi2022_AutoPublish_RefusesSensitiveOrDisabledCategories(string category, string reason)
    {
        var enabled = new[] { "clima", "desastre", "saude", "deslocamento", "noticias" };
        var message = IntelligencePolicyRules.Validate(enabled, 40, 60, "warning", new[] { category });
        Assert.NotNull(message);
        Assert.Contains(reason, message);
    }

    [Fact]
    public void AcTi2022_Validate_Limits()
    {
        var ok = new[] { "clima" };
        Assert.Null(IntelligencePolicyRules.Validate(ok, 40, 60, "warning", Array.Empty<string>()));
        Assert.Contains("desconhecida", IntelligencePolicyRules.Validate(new[] { "astrologia" }, 40, 60, "warning", Array.Empty<string>()));
        Assert.Contains("nota", IntelligencePolicyRules.Validate(ok, 101, 60, "warning", Array.Empty<string>()));
        Assert.Contains("prazo", IntelligencePolicyRules.Validate(ok, 40, 5, "warning", Array.Empty<string>()));
        Assert.Contains("prazo", IntelligencePolicyRules.Validate(ok, 40, 2000, "warning", Array.Empty<string>()));
        Assert.Contains("gravidade", IntelligencePolicyRules.Validate(ok, 40, 60, "alta", Array.Empty<string>()));
        Assert.True(IntelligencePolicyRules.NeverAutoPublish("categoria-que-nao-existe"));
    }

    // AC-TI-701-1: as respostas gravadas seguem o contrato que o adaptador lê, e o pin bate com o snapshot.
    [Fact]
    public void AcTi7011_Fixtures_MatchTheContract_AndThePinMatchesTheSnapshot()
    {
        foreach (var file in new[] { "natural-disasters.gdacs-socorro.json", "climate.sample.json" })
        {
            var batch = WorldMonitorMapper.Map(File.ReadAllText(Path.Combine(Contracts, "fixtures", file)));
            Assert.Null(batch.ContractWarning);
            Assert.NotEmpty(batch.Signals);
            foreach (var draft in batch.Signals)
            {
                Assert.False(string.IsNullOrWhiteSpace(draft.ExternalId));
                Assert.NotNull(SignalNormalizer.Normalize(WorldMonitorApi.Key, draft, batch.Attribution, DateTime.UtcNow, out var reason));
                Assert.Null(reason);
            }
        }

        var snapshot = File.ReadAllText(Path.Combine(Contracts, "openapi.snapshot.yaml"));
        Assert.Contains($"version: \"{WorldMonitorApi.ContractVersion}\"", snapshot);
    }

    // AC-TI-701-2: resposta sem as listas combinadas é quebra de contrato, não "nada de novo".
    [Fact]
    public async Task AcTi7012_ChangedResponseShape_IsRecordedAsContractDrift()
    {
        Assert.NotNull(WorldMonitorMapper.Map("""{ "data": { "items": [] } }""").ContractWarning);
        Assert.Null(WorldMonitorMapper.Map("""{ "events": [] }""").ContractWarning);
        Assert.NotNull(WorldMonitorMapper.Map("[]").ContractWarning);
        Assert.NotNull(WorldMonitorMapper.Map("null").ContractWarning);
        Assert.False(ProviderContract.IsDrift(2, 2)); // poucos itens: não conclui nada
        Assert.True(ProviderContract.IsDrift(4, 2));
        Assert.False(ProviderContract.IsDrift(4, 1));

        var dir = Directory.CreateTempSubdirectory("wm-drift-").FullName;
        await File.WriteAllTextAsync(Path.Combine(dir, "natural-disasters.gdacs-socorro.json"), """{ "results": [ { "id": "x" } ] }""");
        var store = new InMemoryIntelligenceStore();
        var options = new IntelligenceOptions
        {
            Enabled = true,
            Providers = new(StringComparer.OrdinalIgnoreCase) { [WorldMonitorApi.Key] = new IntelligenceProviderOptions { Enabled = true } },
        };
        var service = new SignalIngestionService(new ISignalProvider[] { new WorldMonitorFixtureProvider(dir) }, store, options);

        var result = await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None);

        Assert.True(result.ContractDrift);
        var run = await store.GetProviderRunAsync(WorldMonitorApi.Key, CancellationToken.None);
        Assert.NotNull(run);
        Assert.True(run!.ContractDrift);
        Assert.Contains("events", run.DriftDetail);

        // Com as respostas certas, a próxima busca limpa o aviso.
        File.Copy(Path.Combine(Contracts, "fixtures", "natural-disasters.gdacs-socorro.json"), Path.Combine(dir, "natural-disasters.gdacs-socorro.json"), overwrite: true);
        Assert.False((await service.IngestAsync(WorldMonitorApi.Key, CancellationToken.None)).ContractDrift);
        Assert.False((await store.GetProviderRunAsync(WorldMonitorApi.Key, CancellationToken.None))!.ContractDrift);
    }

    // AC-TI-202-3: troca otimista — quem leu uma versão velha não sobrescreve (nem registra o antecessor errado).
    [Fact]
    public async Task AcTi2023_StaleReplacement_IsRefused()
    {
        var store = new InMemoryIntelligenceStore();
        var territory = Guid.NewGuid();
        var user = Guid.NewGuid();
        var t1 = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);
        IntelligencePolicyChange Change(DateTime at) => new(Guid.NewGuid(), territory, user, at, "{}", "{}");
        TerritoryIntelligencePolicy Policy(int threshold, DateTime at) =>
            IntelligencePolicyRules.Default(territory) with { ReviewThreshold = threshold, UpdatedAtUtc = at, UpdatedByUserId = user };

        Assert.True(await store.TryReplacePolicyAsync(Policy(50, t1), Change(t1), null, CancellationToken.None));
        // Os dois leram "sem política": o segundo perde.
        Assert.False(await store.TryReplacePolicyAsync(Policy(60, t1.AddMinutes(1)), Change(t1.AddMinutes(1)), null, CancellationToken.None));
        Assert.True(await store.TryReplacePolicyAsync(Policy(70, t1.AddMinutes(2)), Change(t1.AddMinutes(2)), t1, CancellationToken.None));
        // Leu a versão t1, mas já está em t1+2min.
        Assert.False(await store.TryReplacePolicyAsync(Policy(80, t1.AddMinutes(3)), Change(t1.AddMinutes(3)), t1, CancellationToken.None));

        Assert.Equal(70, (await store.GetPolicyAsync(territory, CancellationToken.None))!.ReviewThreshold);
        Assert.Equal(2, (await store.ListPolicyChangesAsync(territory, 10, CancellationToken.None)).Count);
    }

    // TI-701: uma busca mais antiga (outra instância) não apaga o resumo de uma mais nova.
    [Fact]
    public async Task OlderProviderRun_DoesNotReplaceANewerOne()
    {
        var store = new InMemoryIntelligenceStore();
        var t = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);
        await store.RecordProviderRunAsync(new ProviderRun("world-monitor", t.AddMinutes(5), 4, 0, 0, 4, true, "quebrou"), CancellationToken.None);
        await store.RecordProviderRunAsync(new ProviderRun("world-monitor", t, 4, 4, 0, 0, false, null), CancellationToken.None);
        Assert.True((await store.GetProviderRunAsync("world-monitor", CancellationToken.None))!.ContractDrift);
    }

    // AC-TI-202-4: sinal de demonstração carrega o território no id.
    [Fact]
    public void ScenarioSignals_CarryTheirTerritory()
    {
        var territory = Guid.NewGuid();
        ExternalSignal Make(string provider, string id) => new(Guid.NewGuid(), provider, id, "h", "clima", null, "watch", "t", null, null, null,
            "a", null, new GeoBoundingBox(0, 0, 1, 1), null, Array.Empty<string>(), null, null, null, DateTime.UtcNow);
        Assert.Equal(territory, IntelligenceScenarioService.TargetTerritory(Make(IntelligenceScenarioService.ProviderKey, $"demo-{territory:N}-{Guid.NewGuid():N}-chuva")));
        Assert.Null(IntelligenceScenarioService.TargetTerritory(Make("world-monitor", $"demo-{territory:N}-x")));
        Assert.Null(IntelligenceScenarioService.TargetTerritory(Make(IntelligenceScenarioService.ProviderKey, "demo-nao-e-guid")));
    }
}
