namespace Arah.Domain.DataSources;

/// <summary>O que uma fonte externa traz para o território.</summary>
public enum DataSourceKind
{
    /// <summary>Lugares (cachoeiras, comércios, praças) que entram no mapa como sugestão.</summary>
    Places = 1,

    /// <summary>Dados oficiais de referência (escolas, unidades de conservação, cadastros).</summary>
    Reference = 2,

    /// <summary>Alertas com prazo (queimadas, avisos de tempo, defesa civil).</summary>
    Alerts = 3,

    /// <summary>Conteúdo sobre o lugar (espécies, história, fotos).</summary>
    Knowledge = 4
}

/// <summary>
/// Uma fonte de dados abertos que pode semear o território. O catálogo é fixo no código; cada
/// território só guarda o que mudou em relação ao padrão (<see cref="TerritoryDataSourceSetting"/>).
/// </summary>
/// <param name="Code">Código estável (vai para o banco e para a API).</param>
/// <param name="Name">Nome mostrado na tela de configurações.</param>
/// <param name="Description">O que a fonte traz, em uma frase.</param>
/// <param name="Kind">Tipo de dado.</param>
/// <param name="License">Licença dos dados.</param>
/// <param name="Attribution">Crédito que o app mostra.</param>
/// <param name="Url">Página da fonte.</param>
/// <param name="DefaultRefresh">Frequência padrão de atualização.</param>
/// <param name="MinRefresh">Menor intervalo permitido (protege os limites das fontes gratuitas).</param>
/// <param name="MaxRefresh">Maior intervalo permitido.</param>
/// <param name="DefaultEnabled">Ligada por padrão em todo território.</param>
/// <param name="Available">Já tem conector; as demais aparecem como "em breve".</param>
/// <param name="AdminOnlyToggle">Só a administração da plataforma liga ou desliga (alertas oficiais de risco).</param>
public sealed record ExternalDataSource(
    string Code,
    string Name,
    string Description,
    DataSourceKind Kind,
    string License,
    string Attribution,
    string Url,
    TimeSpan DefaultRefresh,
    TimeSpan MinRefresh,
    TimeSpan MaxRefresh,
    bool DefaultEnabled,
    bool Available,
    bool AdminOnlyToggle);

/// <summary>Catálogo das fontes de dados abertos (estudo "Território que já nasce com mapa").</summary>
public static class ExternalDataSourceCatalog
{
    public const string OpenStreetMap = "osm";
    public const string Overture = "overture";
    public const string Foursquare = "foursquare";
    public const string IbgeCnefe = "ibge-cnefe";
    public const string IcmbioCnuc = "icmbio-cnuc";
    public const string Cadastur = "cadastur";
    public const string ReceitaCnpj = "receita-cnpj";
    public const string Gbif = "gbif";
    public const string Wikidata = "wikidata";
    public const string InpeQueimadas = "inpe-queimadas";
    public const string InmetAvisos = "inmet-avisos";
    public const string DefesaCivil = "defesa-civil";
    public const string MapBiomasAlerta = "mapbiomas-alerta";
    public const string OpenMeteo = "open-meteo";

    private static TimeSpan Minutes(int value) => TimeSpan.FromMinutes(value);
    private static TimeSpan Hours(int value) => TimeSpan.FromHours(value);
    private static TimeSpan Days(int value) => TimeSpan.FromDays(value);

    /// <summary>Todas as fontes, na ordem da tela: alertas, lugares, referência, conhecimento.</summary>
    public static readonly IReadOnlyList<ExternalDataSource> All = new[]
    {
        new ExternalDataSource(InmetAvisos, "INMET — avisos meteorológicos",
            "Avisos de chuva forte, vento e onda de calor que cobrem o território.",
            DataSourceKind.Alerts, "Dado público", "Fonte: INMET", "https://alertas2.inmet.gov.br",
            Hours(1), Minutes(15), Hours(6), true, false, true),
        new ExternalDataSource(InpeQueimadas, "INPE — focos de queimada",
            "Focos de calor detectados por satélite dentro ou perto do território.",
            DataSourceKind.Alerts, "Dado público", "Fonte: INPE, Programa Queimadas", "https://terrabrasilis.dpi.inpe.br/queimadas/portal/",
            Hours(1), Minutes(30), Hours(12), true, false, false),
        new ExternalDataSource(DefesaCivil, "Defesa Civil — alertas públicos",
            "Alertas de desastre emitidos pela Defesa Civil para a região.",
            DataSourceKind.Alerts, "Dado público", "Fonte: Defesa Civil", "https://www.gov.br/mdr/pt-br/assuntos/protecao-e-defesa-civil",
            Hours(1), Minutes(15), Hours(6), true, false, true),
        new ExternalDataSource(OpenMeteo, "Open-Meteo — previsão do tempo",
            "Previsão do tempo para os próximos dias.",
            DataSourceKind.Alerts, "CC BY 4.0 (gratuito só para uso não comercial)", "Dados do tempo: Open-Meteo.com", "https://open-meteo.com",
            Hours(3), Hours(1), Hours(24), true, false, false),
        new ExternalDataSource(OpenStreetMap, "OpenStreetMap",
            "Cachoeiras, trilhas, mirantes, praias, comércios, pousadas e serviços já mapeados.",
            DataSourceKind.Places, "ODbL", "© OpenStreetMap contributors", "https://www.openstreetmap.org/copyright",
            Days(7), Days(1), Days(90), true, true, false),
        new ExternalDataSource(Overture, "Overture Maps — lugares",
            "Comércios e serviços com nível de confiança, para completar o OpenStreetMap.",
            DataSourceKind.Places, "CDLA Permissive 2.0 / Apache 2.0", "Overture Maps Foundation", "https://docs.overturemaps.org/guides/places",
            Days(30), Days(30), Days(180), true, false, false),
        new ExternalDataSource(Foursquare, "Foursquare Open Source Places",
            "Comércios com data de fechamento, para checagem cruzada.",
            DataSourceKind.Places, "Apache 2.0", "Foursquare Open Source Places", "https://docs.foursquare.com/data-products/docs/fsq-places-open-source",
            Days(90), Days(30), Days(365), true, false, false),
        new ExternalDataSource(Cadastur, "Cadastur — prestadores de turismo",
            "Pousadas, guias e agências com cadastro regular no Ministério do Turismo.",
            DataSourceKind.Places, "Dado público", "Fonte: Ministério do Turismo (Cadastur)", "https://cadastur.turismo.gov.br",
            Days(30), Days(7), Days(180), true, false, false),
        new ExternalDataSource(IbgeCnefe, "IBGE — CNEFE 2022",
            "Escolas, unidades de saúde e templos com a coordenada do censo (sem domicílios).",
            DataSourceKind.Reference, "Dado público", "Fonte: IBGE, Censo 2022", "https://www.ibge.gov.br",
            Days(365), Days(30), Days(730), true, false, false),
        new ExternalDataSource(IcmbioCnuc, "ICMBio/MMA — unidades de conservação",
            "Parques, APAs e RPPNs que tocam o território.",
            DataSourceKind.Reference, "Dado público", "Fonte: MMA, CNUC", "https://dados.mma.gov.br",
            Days(180), Days(30), Days(365), true, false, false),
        new ExternalDataSource(ReceitaCnpj, "Receita Federal — CNPJ",
            "Negócios formais do território, para o dono reivindicar (sem sócios, sem MEI em casa).",
            DataSourceKind.Reference, "Dado público", "Fonte: Receita Federal", "https://dados.gov.br",
            Days(30), Days(30), Days(180), true, false, false),
        new ExternalDataSource(MapBiomasAlerta, "MapBiomas Alerta — desmatamento",
            "Perda de vegetação nativa validada por imagem de satélite.",
            DataSourceKind.Reference, "Gratuito (conta para a API)", "Fonte: MapBiomas Alerta", "https://alerta.mapbiomas.org",
            Days(30), Days(7), Days(90), true, false, false),
        new ExternalDataSource(Gbif, "GBIF / iNaturalist — biodiversidade",
            "Espécies registradas no território (\"quem vive aqui\").",
            DataSourceKind.Knowledge, "Por registro (CC0, CC BY, CC BY-NC)", "Fonte: GBIF.org", "https://www.gbif.org",
            Days(30), Days(7), Days(180), true, false, false),
        new ExternalDataSource(Wikidata, "Wikidata / Wikipedia",
            "História, descrição e fotos livres de lugares do território.",
            DataSourceKind.Knowledge, "CC0 / CC BY-SA", "Fonte: Wikidata e Wikipedia", "https://www.wikidata.org",
            Days(30), Days(7), Days(180), true, false, false),
    };

    private static readonly Dictionary<string, ExternalDataSource> ByCode =
        All.ToDictionary(source => source.Code, StringComparer.OrdinalIgnoreCase);

    public static ExternalDataSource? Find(string? code) =>
        code is not null && ByCode.TryGetValue(code.Trim(), out var source) ? source : null;
}
