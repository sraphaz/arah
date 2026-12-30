using Arah.Domain.DataSources;
using Arah.Domain.Territories;

namespace Arah.Application.Interfaces.DataSources;

/// <summary>
/// Configuração das fontes de dados por território e o vínculo entre pontos do mapa e a fonte de
/// onde vieram. Grava direto (fora da unidade de trabalho): o registro de uma execução não deve
/// se perder porque outra parte da transação falhou.
/// </summary>
public interface ITerritoryDataSourceStore
{
    Task<IReadOnlyList<TerritoryDataSourceSetting>> ListSettingsAsync(Guid territoryId, CancellationToken cancellationToken);

    Task<TerritoryDataSourceSetting?> GetSettingAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken);

    /// <summary>
    /// Grava a escolha da curadoria (ligada, frequência, próxima execução, quem mudou). Não mexe no
    /// resultado da última execução.
    /// </summary>
    Task UpsertSettingAsync(TerritoryDataSourceSetting setting, CancellationToken cancellationToken);

    /// <summary>
    /// Grava o resultado de uma execução (última e próxima, status, erro, contagem, falhas seguidas).
    /// Não mexe na escolha da curadoria: uma mudança feita enquanto a fonte rodava não se perde.
    /// </summary>
    Task RecordRunAsync(TerritoryDataSourceSetting run, CancellationToken cancellationToken);

    /// <summary>Identificadores externos já vistos (importados ou casados com um ponto existente).</summary>
    Task<IReadOnlySet<string>> ListExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken);

    Task AddLinksAsync(IReadOnlyList<SeededMapEntityLink> links, CancellationToken cancellationToken);

    /// <summary>Marca que a fonte ainda tem esses lugares (para saber o que sumiu dela).</summary>
    Task TouchLinksAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<string> externalIds, DateTime seenAtUtc, CancellationToken cancellationToken);

    /// <summary>Pontos do mapa que vieram destas fontes.</summary>
    Task<IReadOnlySet<Guid>> ListMapEntityIdsAsync(Guid territoryId, IReadOnlyCollection<string> sourceCodes, CancellationToken cancellationToken);

    /// <summary>Identificadores externos de alertas já publicados (para não publicar de novo).</summary>
    Task<IReadOnlySet<string>> ListAlertExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken);

    Task AddAlertsAsync(IReadOnlyList<TerritorySourceAlert> alerts, CancellationToken cancellationToken);

    /// <summary>
    /// Posts de alerta ainda visíveis da fonte: os que venceram até <paramref name="expiredBeforeUtc"/>
    /// (todos os itens do post vencidos: vale o prazo mais longo), ou todos quando nulo.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListVisibleAlertPostIdsAsync(Guid territoryId, string sourceCode, DateTime? expiredBeforeUtc, CancellationToken cancellationToken);

    /// <summary>Alertas da fonte em vigor (não escondidos e com prazo depois de <paramref name="nowUtc"/>), de todas as fontes.</summary>
    Task<IReadOnlyList<TerritorySourceAlert>> ListOpenAlertsAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken);

    Task MarkAlertPostsHiddenAsync(Guid territoryId, IReadOnlyCollection<Guid> postIds, CancellationToken cancellationToken);

    /// <summary>Lugares já ligados à fonte: id externo → entidade do mapa.</summary>
    Task<IReadOnlyDictionary<string, Guid>> ListLinksAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken);

    /// <summary>Grava (ou troca) os detalhes dos lugares; um registro por entidade do mapa.</summary>
    Task UpsertPlaceDetailsAsync(IReadOnlyList<MapPlaceDetails> details, CancellationToken cancellationToken);

    /// <summary>Apaga os detalhes que esta fonte trouxe (a fonte tirou tudo o que dizia do lugar).</summary>
    Task DeletePlaceDetailsAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<Guid> mapEntityIds, CancellationToken cancellationToken);

    /// <summary>Detalhes de um lugar do mapa; nulo quando nenhuma fonte trouxe.</summary>
    Task<MapPlaceDetails?> GetPlaceDetailsAsync(Guid mapEntityId, CancellationToken cancellationToken);
}

/// <summary>
/// Um lugar como a fonte externa o descreve, já na categoria do mapa do Arah e, quando dá, com o tipo
/// específico (cachoeira, comida, hospedagem...) para o ícone e o filtro.
/// </summary>
public sealed record ExternalPlace(
    string ExternalId,
    string Name,
    string Category,
    double Latitude,
    double Longitude,
    string? Kind = null,
    ExternalPlaceDetails? Details = null);

/// <summary>
/// Detalhes públicos do lugar na fonte. <see cref="WikidataId"/> e <see cref="CommonsFile"/> servem para
/// buscar a foto (e o crédito dela) no Wikimedia Commons; o app recebe só a URL pronta e o crédito.
/// </summary>
public sealed record ExternalPlaceDetails(
    string? Description = null,
    string? ImageUrl = null,
    string? ImageCredit = null,
    string? Address = null,
    string? Phone = null,
    string? Website = null,
    string? OpeningHours = null,
    string? WikidataId = null,
    string? CommonsFile = null)
{
    /// <summary>Nada para mostrar além do nome.</summary>
    public bool IsEmpty =>
        Description is null && ImageUrl is null && Address is null && Phone is null &&
        Website is null && OpeningHours is null;
}

/// <summary>Um ponto (latitude, longitude) de um alerta.</summary>
public sealed record AlertPoint(double Latitude, double Longitude);

/// <summary>
/// Um alerta como a fonte oficial o descreve (aviso do INMET, foco de calor do INPE). Sem pontos, o
/// alerta vale para o território inteiro e aparece no centro dele.
/// </summary>
public sealed record ExternalAlert(
    string ExternalId,
    string Title,
    string Description,
    DateTime ExpiresAtUtc,
    IReadOnlyList<AlertPoint> Points,
    string? Severity = null);

/// <summary>
/// A fonte respondeu, mas parte dos avisos não pôde ser lida. Os que vieram são publicados; a execução
/// conta como falha, para tentar de novo logo e para ninguém ler "sem alertas" numa consulta incompleta.
/// </summary>
public sealed class PartialAlertsFetchException : Exception
{
    public PartialAlertsFetchException(IReadOnlyList<ExternalAlert> alerts, string message) : base(message) => Alerts = alerts;

    public IReadOnlyList<ExternalAlert> Alerts { get; }
}

/// <summary>Conector de uma fonte de alertas oficiais (INMET, INPE...).</summary>
public interface IAlertsSourceConnector
{
    /// <summary>Código da fonte no catálogo.</summary>
    string SourceCode { get; }

    /// <summary>
    /// Juntar os itens novos de uma execução num só alerta (ex.: vários focos de calor viram "3 focos
    /// de calor perto do território"), em vez de um post por item.
    /// </summary>
    bool GroupNewItems { get; }

    /// <summary>
    /// Alertas em vigor que tocam o território. Se só parte pôde ser lida, lança
    /// <see cref="PartialAlertsFetchException"/> com os que vieram.
    /// </summary>
    Task<IReadOnlyList<ExternalAlert>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken);
}

/// <summary>Conector de uma fonte de lugares (OpenStreetMap, Overture...).</summary>
public interface IPlacesSourceConnector
{
    /// <summary>Código da fonte no catálogo (<see cref="ExternalDataSourceCatalog"/>).</summary>
    string SourceCode { get; }

    /// <summary>Lugares dentro do território (contorno, ou raio quando não há contorno).</summary>
    Task<IReadOnlyList<ExternalPlace>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken);
}
