namespace Arah.Domain.Intelligence;

/// <summary>Retângulo geográfico (graus WGS84): oeste, sul, leste, norte.</summary>
public sealed record GeoBoundingBox(double West, double South, double East, double North)
{
    public bool IsValid =>
        West is >= -180 and <= 180 && East is >= -180 and <= 180 &&
        South is >= -90 and <= 90 && North is >= -90 and <= 90 &&
        West <= East && South <= North;

    public bool Contains(double latitude, double longitude) =>
        latitude >= South && latitude <= North && longitude >= West && longitude <= East;
}

/// <summary>
/// Sinal externo já normalizado (vindo de um provedor de inteligência, como o World Monitor).
/// Não sabe de provedor além da chave e do texto de atribuição; não é publicação: chegar aqui não
/// mostra nada a ninguém (revisão humana na TI-2, publicação na TI-3).
/// </summary>
public sealed record ExternalSignal(
    Guid Id,
    string ProviderKey,
    string ExternalId,
    string ContentHash,
    string Category,
    string? Hazard,
    string Severity,
    string Title,
    string? Summary,
    string? SourceName,
    string? SourceUrl,
    string Attribution,
    double? Confidence,
    GeoBoundingBox Area,
    string? GeometryJson,
    IReadOnlyList<string> PlaceHints,
    DateTime? PublishedAtUtc,
    DateTime? StartsAtUtc,
    DateTime? ExpiresAtUtc,
    DateTime ReceivedAtUtc);

/// <summary>Estado de saúde de um provedor, como ele mesmo informa (ou como a chamada falhou).</summary>
public enum ProviderHealthStatus
{
    Healthy,
    Degraded,
    Unhealthy,
}

public sealed record ProviderHealth(ProviderHealthStatus Status, string? Detail, DateTime CheckedAtUtc);

/// <summary>
/// Resumo da última busca de um provedor (TI-701). <see cref="ContractDrift"/> liga quando a maior parte
/// do que veio não pôde ser lida: sinal de que o formato da resposta mudou do lado do provedor.
/// </summary>
public sealed record ProviderRun(
    string ProviderKey,
    DateTime RanAtUtc,
    int Fetched,
    int Stored,
    int Duplicates,
    int Rejected,
    bool ContractDrift,
    string? DriftDetail);

public static class ProviderContract
{
    /// <summary>A partir desta fração de itens recusados (com ao menos <see cref="MinItemsForDrift"/> itens), é quebra de contrato.</summary>
    public const double DriftRejectRatio = 0.5;
    public const int MinItemsForDrift = 3;

    public static bool IsDrift(int fetched, int rejected) =>
        fetched >= MinItemsForDrift && rejected >= Math.Ceiling(fetched * DriftRejectRatio);
}
