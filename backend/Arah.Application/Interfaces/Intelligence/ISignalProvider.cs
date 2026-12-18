using Arah.Domain.Intelligence;

namespace Arah.Application.Interfaces.Intelligence;

/// <summary>
/// Sinal como o provedor entregou, já em campos comuns mas ainda sem validar (o normalizador confere
/// geometria, tamanhos e gera o hash). Cada adaptador converte o formato do seu fornecedor para isto.
/// </summary>
public sealed record SignalDraft(
    string ExternalId,
    string? Category,
    string? Hazard,
    string? Severity,
    string? Title,
    string? Summary,
    string? SourceName,
    string? SourceUrl,
    double? Confidence,
    double[]? BoundingBox,
    string? GeometryJson,
    IReadOnlyList<string>? PlaceHints,
    DateTimeOffset? PublishedAt,
    DateTimeOffset? StartsAt,
    DateTimeOffset? ExpiresAt,
    string? Attribution = null);

/// <summary>
/// Resposta de uma busca: os rascunhos e o texto de atribuição que o provedor exige (o de cada
/// rascunho, quando houver, vale mais).
/// </summary>
/// <param name="ContractWarning">O adaptador viu a resposta fora do formato combinado (TI-701), ou null.</param>
public sealed record SignalBatch(IReadOnlyList<SignalDraft> Signals, string Attribution, string? ContractWarning = null);

/// <summary>
/// Porta de um provedor de sinais externos (ADR-023). A Application não conhece URL, cabeçalho nem
/// formato de fornecedor: isso vive no adaptador, na Infrastructure.
/// </summary>
public interface ISignalProvider
{
    /// <summary>Chave estável do provedor (ex.: <c>world-monitor</c>), usada na cota e na deduplicação.</summary>
    string Key { get; }

    /// <summary>Quantas chamadas à API uma busca faz (é o que conta na cota).</summary>
    int CallsPerFetch { get; }

    /// <summary>Busca os sinais da área (conta <see cref="CallsPerFetch"/> na cota).</summary>
    Task<SignalBatch> FetchAsync(GeoBoundingBox area, CancellationToken cancellationToken);

    /// <summary>Saúde do provedor (não conta na cota).</summary>
    Task<ProviderHealth> CheckHealthAsync(CancellationToken cancellationToken);
}
