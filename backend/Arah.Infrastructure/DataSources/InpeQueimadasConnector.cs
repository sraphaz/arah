using System.Collections.Concurrent;
using System.Globalization;
using Arah.Application.Interfaces.DataSources;
using Arah.Domain.DataSources;
using Arah.Domain.Territories;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.DataSources;

/// <summary>
/// Focos de calor do Programa Queimadas do INPE (dados abertos): arquivo diário do Brasil
/// (<c>focos_diario_br_AAAAMMDD.csv</c>), de hoje e de ontem em UTC. Entram os focos das últimas 24 h
/// dentro do território ou a até <see cref="BufferKm"/> dele. O arquivo é o mesmo para todos os
/// territórios: fica em memória alguns minutos, para não baixar de novo a cada território.
/// </summary>
public sealed class InpeQueimadasConnector : IAlertsSourceConnector
{
    /// <summary>Foco a até esta distância do território também avisa (o fogo anda).</summary>
    public const double BufferKm = 5;

    /// <summary>Um foco fica no feed por este tempo depois da detecção.</summary>
    public static readonly TimeSpan AlertLifetime = TimeSpan.FromHours(48);

    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(20);
    private static readonly ConcurrentDictionary<string, (DateTime FetchedAtUtc, IReadOnlyList<FireFocus> Focuses)> Cache = new();

    private readonly HttpClient _httpClient;
    private readonly ILogger<InpeQueimadasConnector> _logger;

    public InpeQueimadasConnector(HttpClient httpClient, ILogger<InpeQueimadasConnector> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public string SourceCode => ExternalDataSourceCatalog.InpeQueimadas;

    public bool GroupNewItems => true;

    public async Task<IReadOnlyList<ExternalAlert>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var focuses = new List<FireFocus>();
        foreach (var day in new[] { now.Date, now.Date.AddDays(-1) })
            focuses.AddRange(await LoadDayAsync(day, now, cancellationToken));

        return Select(focuses, territory, defaultRadiusKm, now);
    }

    /// <summary>Focos recentes que tocam o território, como alertas (separado para teste).</summary>
    public static IReadOnlyList<ExternalAlert> Select(IEnumerable<FireFocus> focuses, Territory territory, double defaultRadiusKm, DateTime nowUtc) =>
        focuses
            .Where(f => f.DetectedAtUtc >= nowUtc - TimeSpan.FromHours(24) && f.DetectedAtUtc <= nowUtc + TimeSpan.FromHours(1))
            .Where(f => IsNear(territory, f.Latitude, f.Longitude, defaultRadiusKm))
            .Select(f => new ExternalAlert(
                $"inpe:{f.Id}",
                "Foco de calor detectado perto do território",
                Describe(f),
                f.DetectedAtUtc + AlertLifetime,
                new[] { new AlertPoint(f.Latitude, f.Longitude) }))
            .ToList();

    /// <summary>Dentro do território, ou a até <see cref="BufferKm"/> do contorno (ou do raio).</summary>
    public static bool IsNear(Territory territory, double latitude, double longitude, double defaultRadiusKm)
    {
        if (TerritoryGeometry.Contains(territory, latitude, longitude, defaultRadiusKm))
            return true;

        if (territory.BoundaryPolygon is { Count: >= 3 } polygon)
            return polygon.Any(p => TerritoryGeometry.DistanceKm(latitude, longitude, p.Latitude, p.Longitude) <= BufferKm);

        var radius = territory.RadiusKm ?? defaultRadiusKm;
        return TerritoryGeometry.DistanceKm(latitude, longitude, territory.Latitude, territory.Longitude) <= radius + BufferKm;
    }

    /// <summary>Lê o CSV diário do INPE pelas colunas do cabeçalho (separado para teste).</summary>
    public static IReadOnlyList<FireFocus> ParseCsv(string csv)
    {
        var result = new List<FireFocus>();
        using var reader = new StringReader(csv);
        var header = reader.ReadLine();
        if (header is null)
            return result;

        var columns = header.Split(',').Select(c => c.Trim().Trim('"').ToLowerInvariant()).ToList();
        int Col(string name) => columns.IndexOf(name);
        var iId = Col("id");
        var iLat = Col("lat");
        var iLon = Col("lon");
        var iDate = Col("data_hora_gmt") >= 0 ? Col("data_hora_gmt") : Col("data");
        var iSat = Col("satelite");
        var iCity = Col("municipio");
        var iState = Col("estado");
        if (iLat < 0 || iLon < 0 || iDate < 0)
            return result;

        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            var parts = line.Split(',');
            string? Get(int i) => i >= 0 && i < parts.Length ? parts[i].Trim().Trim('"') : null;

            if (!double.TryParse(Get(iLat), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                || !double.TryParse(Get(iLon), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
                || !DateTime.TryParse(Get(iDate), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var when))
                continue;

            var id = Get(iId);
            if (string.IsNullOrWhiteSpace(id))
                id = string.Create(CultureInfo.InvariantCulture, $"{lat:0.####}_{lon:0.####}_{when:yyyyMMddHHmm}");

            result.Add(new FireFocus(id, lat, lon, DateTime.SpecifyKind(when, DateTimeKind.Utc), Get(iSat), Get(iCity), Get(iState)));
        }

        return result;
    }

    private static string Describe(FireFocus f)
    {
        var local = f.DetectedAtUtc.AddHours(-3); // horário de Brasília
        var where = string.IsNullOrWhiteSpace(f.City)
            ? string.Empty
            : $" em {Title(f.City)}{(string.IsNullOrWhiteSpace(f.State) ? string.Empty : "/" + Title(f.State))}";
        var satellite = string.IsNullOrWhiteSpace(f.Satellite) ? "satélite" : $"satélite {f.Satellite}";
        return string.Create(CultureInfo.InvariantCulture,
            $"Foco de calor{where} detectado por {satellite} em {local:dd/MM} às {local:HH:mm}.");
    }

    private static string Title(string value) =>
        CultureInfo.GetCultureInfo("pt-BR").TextInfo.ToTitleCase(value.Trim().ToLowerInvariant());

    private async Task<IReadOnlyList<FireFocus>> LoadDayAsync(DateTime dayUtc, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var file = $"focos_diario_br_{dayUtc:yyyyMMdd}.csv";
        if (Cache.TryGetValue(file, out var cached) && nowUtc - cached.FetchedAtUtc < CacheFor)
            return cached.Focuses;

        using var response = await _httpClient.GetAsync(file, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // O arquivo do dia ainda não saiu: nenhum foco, sem erro.
            Cache[file] = (nowUtc, Array.Empty<FireFocus>());
            return Array.Empty<FireFocus>();
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("INPE Queimadas HTTP {StatusCode} for {File}", response.StatusCode, file);
            throw new HttpRequestException($"INPE Queimadas returned HTTP {(int)response.StatusCode}.");
        }

        var focuses = ParseCsv(await response.Content.ReadAsStringAsync(cancellationToken));
        Cache[file] = (nowUtc, focuses);
        foreach (var stale in Cache.Keys.Where(k => k != file && Cache.TryGetValue(k, out var v) && nowUtc - v.FetchedAtUtc > TimeSpan.FromDays(2)).ToList())
            Cache.TryRemove(stale, out _);
        return focuses;
    }
}

/// <summary>Um foco de calor detectado por satélite.</summary>
public sealed record FireFocus(
    string Id,
    double Latitude,
    double Longitude,
    DateTime DetectedAtUtc,
    string? Satellite,
    string? City,
    string? State);
