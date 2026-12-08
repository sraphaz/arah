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
}

/// <summary>Um lugar como a fonte externa o descreve, já na categoria do mapa do Arah.</summary>
public sealed record ExternalPlace(string ExternalId, string Name, string Category, double Latitude, double Longitude);

/// <summary>Conector de uma fonte de lugares (OpenStreetMap, Overture...).</summary>
public interface IPlacesSourceConnector
{
    /// <summary>Código da fonte no catálogo (<see cref="ExternalDataSourceCatalog"/>).</summary>
    string SourceCode { get; }

    /// <summary>Lugares dentro do território (contorno, ou raio quando não há contorno).</summary>
    Task<IReadOnlyList<ExternalPlace>> FetchAsync(Territory territory, double defaultRadiusKm, CancellationToken cancellationToken);
}
