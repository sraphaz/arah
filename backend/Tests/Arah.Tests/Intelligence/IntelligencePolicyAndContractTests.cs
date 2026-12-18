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
}
