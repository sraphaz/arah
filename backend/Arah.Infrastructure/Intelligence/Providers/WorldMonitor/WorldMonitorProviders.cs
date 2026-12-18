using System.Globalization;
using System.Net.Http.Headers;
using Arah.Application.Interfaces.Intelligence;
using Arah.Domain.Intelligence;

namespace Arah.Infrastructure.Intelligence.Providers.WorldMonitor;

/// <summary>Chave e caminhos do World Monitor (contrato fixado em <c>docs/contracts/world-monitor</c>).</summary>
public static class WorldMonitorApi
{
    public const string Key = "world-monitor";
    public const string AuthHeader = "X-WorldMonitor-Key";
    public const string HealthPath = "api/health?compact=1";

    /// <summary>
    /// Versão do contrato que o adaptador lê (TI-701). Igual à <c>info.version</c> de
    /// docs/contracts/world-monitor/openapi.snapshot.yaml; o teste de contrato confere as duas.
    /// </summary>
    public const string ContractVersion = "0.0.0-ti0-stub";

    /// <summary>Endpoints da ingestão do MVP (REST).</summary>
    public static readonly string[] SignalPaths =
    {
        "api/natural-disasters/v1/get-natural-disasters",
        "api/climate/v1/get-climate-data",
    };

    public static string WithArea(string path, GeoBoundingBox area) =>
        string.Create(CultureInfo.InvariantCulture, $"{path}?bbox={area.West},{area.South},{area.East},{area.North}");
}

/// <summary>
/// World Monitor lido das respostas gravadas (fixtures). É o modo padrão: nenhuma chamada de rede,
/// útil no CI e para demonstrar o fluxo antes do contrato com o fornecedor.
/// </summary>
public sealed class WorldMonitorFixtureProvider : ISignalProvider
{
    private readonly string _directory;

    public WorldMonitorFixtureProvider(string directory) => _directory = directory;

    public string Key => WorldMonitorApi.Key;

    public int CallsPerFetch => 1;

    public async Task<SignalBatch> FetchAsync(GeoBoundingBox area, CancellationToken cancellationToken)
    {
        var drafts = new List<SignalDraft>();
        var attributions = new List<string>();
        var warnings = new List<string>();
        foreach (var file in new[] { "natural-disasters.gdacs-socorro.json", "climate.sample.json" })
        {
            var path = Path.Combine(_directory, file);
            if (!File.Exists(path)) continue;
            var batch = WorldMonitorMapper.Map(await File.ReadAllTextAsync(path, cancellationToken));
            drafts.AddRange(batch.Signals.Where(d => Overlaps(d, area)));
            attributions.Add(batch.Attribution);
            if (batch.ContractWarning is { } w) warnings.Add($"{file}: {w}");
        }

        return new SignalBatch(drafts, attributions.FirstOrDefault() ?? WorldMonitorMapper.AttributionPrefix,
            warnings.Count == 0 ? null : string.Join("; ", warnings));
    }

    public async Task<ProviderHealth> CheckHealthAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_directory, "health.json");
        return File.Exists(path)
            ? WorldMonitorMapper.MapHealth(await File.ReadAllTextAsync(path, cancellationToken), DateTime.UtcNow)
            : new ProviderHealth(ProviderHealthStatus.Unhealthy, $"fixtures não encontradas em {_directory}", DateTime.UtcNow);
    }

    /// <summary>
    /// Deixa de fora só o que tem área válida e fora da área buscada. Sem área ou com área inválida o
    /// rascunho segue, para a ingestão contar como rejeitado.
    /// </summary>
    internal static bool Overlaps(SignalDraft d, GeoBoundingBox area)
    {
        if (d.BoundingBox is not { Length: 4 } b) return true;
        var box = new GeoBoundingBox(b[0], b[1], b[2], b[3]);
        if (!box.IsValid) return true;
        return box.West <= area.East && box.East >= area.West && box.South <= area.North && box.North >= area.South;
    }
}

/// <summary>
/// World Monitor pela API REST (cabeçalho <c>X-WorldMonitor-Key</c>). Só é registrado com
/// <c>Mode=rest</c>, <c>BaseUrl</c> e <c>ApiKey</c> configurados; o CI nunca o usa.
/// </summary>
public sealed class WorldMonitorRestProvider : ISignalProvider
{
    private readonly HttpClient _http;

    public WorldMonitorRestProvider(HttpClient http) => _http = http;

    public string Key => WorldMonitorApi.Key;

    public int CallsPerFetch => WorldMonitorApi.SignalPaths.Length;

    public static void Configure(HttpClient client, string baseUrl, string apiKey)
    {
        client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
        client.DefaultRequestHeaders.Add(WorldMonitorApi.AuthHeader, apiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.Timeout = TimeSpan.FromSeconds(20);
    }

    public async Task<SignalBatch> FetchAsync(GeoBoundingBox area, CancellationToken cancellationToken)
    {
        var drafts = new List<SignalDraft>();
        var attributions = new List<string>();
        var warnings = new List<string>();
        foreach (var path in WorldMonitorApi.SignalPaths)
        {
            using var response = await _http.GetAsync(WorldMonitorApi.WithArea(path, area), cancellationToken);
            response.EnsureSuccessStatusCode();
            var batch = WorldMonitorMapper.Map(await response.Content.ReadAsStringAsync(cancellationToken));
            drafts.AddRange(batch.Signals.Where(d => WorldMonitorFixtureProvider.Overlaps(d, area)));
            attributions.Add(batch.Attribution);
            if (batch.ContractWarning is { } w) warnings.Add($"{path}: {w}");
        }

        return new SignalBatch(drafts, attributions.FirstOrDefault() ?? WorldMonitorMapper.AttributionPrefix,
            warnings.Count == 0 ? null : string.Join("; ", warnings));
    }

    public async Task<ProviderHealth> CheckHealthAsync(CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(WorldMonitorApi.HealthPath, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return new ProviderHealth(ProviderHealthStatus.Unhealthy, $"HTTP {(int)response.StatusCode}", DateTime.UtcNow);
        return WorldMonitorMapper.MapHealth(await response.Content.ReadAsStringAsync(cancellationToken), DateTime.UtcNow);
    }
}
