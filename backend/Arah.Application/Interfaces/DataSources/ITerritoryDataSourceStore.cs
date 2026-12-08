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

    Task MarkAlertPostsHiddenAsync(Guid territoryId, IReadOnlyCollection<Guid> postIds, CancellationToken cancellationToken);
}

/// <summary>
/// Um lugar como a fonte externa o descreve, já na categoria do mapa do Arah e, quando dá, com o tipo
/// específico (cachoeira, comida, hospedagem...) para o ícone e o filtro.
/// </summary>
public sealed record ExternalPlace(string ExternalId, string Name, string Category, double Latitude, double Longitude, string? Kind = null);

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
    IReadOnlyList<AlertPoint> Points);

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

    /// <summary>Alertas em vigor que tocam o território.</summary>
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
