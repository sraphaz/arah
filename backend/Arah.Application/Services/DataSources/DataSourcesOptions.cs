namespace Arah.Application.Services.DataSources;

/// <summary>
/// Semeadura de territórios com dados abertos (seção <c>DataSources</c> da configuração).
/// </summary>
public sealed class DataSourcesOptions
{
    public const string SectionName = "DataSources";

    /// <summary>Desligado, nenhuma fonte roda sozinha (a tela de configurações continua funcionando).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>De quanto em quanto tempo o agendador procura fontes vencidas.</summary>
    public int TickMinutes { get; set; } = 15;

    /// <summary>Quantas execuções (território × fonte) por passada: protege as APIs públicas.</summary>
    public int MaxRunsPerTick { get; set; } = 3;

    /// <summary>Teto de lugares novos por execução (evita encher o mapa de uma vez).</summary>
    public int MaxPlacesPerRun { get; set; } = 1500;

    /// <summary>Raio usado quando o território não tem contorno nem raio próprio.</summary>
    public double DefaultRadiusKm { get; set; } = 3;

    /// <summary>Dois lugares com nome parecido a menos disto viram um só.</summary>
    public double DedupDistanceMeters { get; set; } = 50;

    /// <summary>
    /// Servidores Overpass, na ordem de tentativa (o próximo entra quando um falha ou está ocupado).
    /// Vazio usa <see cref="DefaultOverpassEndpoints"/>. A instância principal (overpass-api.de) pede
    /// que apps não dependam dela: fica por último.
    /// </summary>
    public string[]? OverpassEndpoints { get; set; }

    public static readonly IReadOnlyList<string> DefaultOverpassEndpoints = new[]
    {
        "https://overpass.private.coffee/api/interpreter",
        "https://maps.vk.com/osm/tools/overpass/api/interpreter",
        "https://overpass.kumi.systems/api/interpreter",
        "https://overpass-api.de/api/interpreter"
    };

    public IReadOnlyList<string> EffectiveOverpassEndpoints =>
        OverpassEndpoints is { Length: > 0 } configured ? configured : DefaultOverpassEndpoints;

    /// <summary>Identificação nas consultas (regra de uso das instâncias públicas).</summary>
    /// Wikimedia recusa agente sem contato real (https://w.wiki/4wJS): vai a página do projeto.
    public string UserAgent { get; set; } = "ArahPlatform/1.0 (https://github.com/sraphaz/arah; territory seeding) dotnet-HttpClient";

    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Pasta dos arquivos diários de focos de calor do INPE (Brasil).</summary>
    public string InpeQueimadasBaseUrl { get; set; } = "https://dataserver-coids.inpe.br/queimadas/queimadas/focos/csv/diario/Brasil/";

    /// <summary>API de avisos do INMET (RSS e CAP).</summary>
    public string InmetAvisosBaseUrl { get; set; } = "https://apiprevmet3.inmet.gov.br/";

    /// <summary>Busca foto pública (Wikimedia Commons) e descrição (Wikidata) dos lugares que apontam para elas.</summary>
    public bool EnrichPlaceImages { get; set; } = true;

    /// <summary>API do Wikidata (foto P18 e descrição curta do lugar).</summary>
    public string WikidataApiUrl { get; set; } = "https://www.wikidata.org/w/api.php";

    /// <summary>API do Wikimedia Commons (miniatura da foto, autor e licença para o crédito).</summary>
    public string CommonsApiUrl { get; set; } = "https://commons.wikimedia.org/w/api.php";

    public DataSourcesOptions Validate()
    {
        if (TickMinutes < 1) throw new InvalidOperationException("DataSources:TickMinutes must be >= 1.");
        if (MaxRunsPerTick < 1) throw new InvalidOperationException("DataSources:MaxRunsPerTick must be >= 1.");
        if (MaxPlacesPerRun < 1) throw new InvalidOperationException("DataSources:MaxPlacesPerRun must be >= 1.");
        if (DefaultRadiusKm <= 0) throw new InvalidOperationException("DataSources:DefaultRadiusKm must be > 0.");
        if (DedupDistanceMeters < 0) throw new InvalidOperationException("DataSources:DedupDistanceMeters must be >= 0.");
        return this;
    }
}
