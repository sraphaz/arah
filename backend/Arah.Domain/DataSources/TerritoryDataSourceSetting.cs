namespace Arah.Domain.DataSources;

/// <summary>
/// O que um território mudou em relação ao padrão de uma fonte, e como foi a última atualização.
/// Sem linha guardada, vale o catálogo: fonte ligada e na frequência padrão.
/// </summary>
public sealed record TerritoryDataSourceSetting(
    Guid TerritoryId,
    string SourceCode,
    bool? Enabled,
    int? RefreshMinutes,
    DateTime? LastRunAtUtc,
    DateTime? NextRunAtUtc,
    string? LastStatus,
    string? LastError,
    int LastItemCount,
    int ConsecutiveFailures,
    DateTime UpdatedAtUtc,
    Guid? UpdatedByUserId)
{
    public const string StatusOk = "ok";
    public const string StatusError = "error";

    /// <summary>Linha nova, ainda igual ao padrão do catálogo.</summary>
    public static TerritoryDataSourceSetting Default(Guid territoryId, string sourceCode, DateTime nowUtc) =>
        new(territoryId, sourceCode, null, null, null, null, null, null, 0, 0, nowUtc, null);

    /// <summary>Ligada de fato: a escolha do território ou, sem escolha, o padrão da fonte.</summary>
    public bool IsEnabled(ExternalDataSource source) => Enabled ?? source.DefaultEnabled;

    /// <summary>Frequência de fato, sempre dentro dos limites da fonte.</summary>
    public TimeSpan EffectiveRefresh(ExternalDataSource source) =>
        RefreshMinutes is { } minutes ? Clamp(TimeSpan.FromMinutes(minutes), source) : source.DefaultRefresh;

    public static TimeSpan Clamp(TimeSpan value, ExternalDataSource source) =>
        value < source.MinRefresh ? source.MinRefresh : value > source.MaxRefresh ? source.MaxRefresh : value;
}

/// <summary>
/// Liga um ponto do mapa ao registro da fonte de onde veio. Serve para não importar duas vezes o
/// mesmo lugar (nem o que a curadoria rejeitou) e para esconder as sugestões de uma fonte desligada.
/// </summary>
public sealed record SeededMapEntityLink(
    Guid TerritoryId,
    string SourceCode,
    string ExternalId,
    Guid MapEntityId,
    DateTime CreatedAtUtc,
    DateTime LastSeenAtUtc);

/// <summary>
/// Um alerta oficial publicado no feed do território (post de alerta público), com prazo: vencido,
/// o post sai do feed e do mapa. Vários itens da fonte (focos de calor) podem apontar para o mesmo post.
/// <c>Severity</c>: grau de risco informado pela fonte (ver <see cref="OfficialAlertSeverity"/>), nulo quando ela não diz.
/// </summary>
public sealed record TerritorySourceAlert(
    Guid TerritoryId,
    string SourceCode,
    string ExternalId,
    Guid PostId,
    DateTime ExpiresAtUtc,
    DateTime CreatedAtUtc,
    bool Hidden,
    string? Severity = null);

/// <summary>Graus de risco de um alerta oficial, nos mesmos nomes da inteligência territorial.</summary>
public static class OfficialAlertSeverity
{
    /// <summary>"Perigo potencial" no INMET.</summary>
    public const string Watch = "watch";

    /// <summary>"Perigo" no INMET.</summary>
    public const string Warning = "warning";

    /// <summary>"Grande perigo" no INMET.</summary>
    public const string Emergency = "emergency";

    /// <summary>Risco alto: além de aparecer nas telas, avisa os membros do território.</summary>
    public static bool IsHigh(string? severity) => severity is Warning or Emergency;

    /// <summary>Para escolher o maior grau entre vários itens do mesmo post.</summary>
    public static int Rank(string? severity) => severity switch { Emergency => 3, Warning => 2, Watch => 1, _ => 0 };
}

/// <summary>
/// O que a fonte aberta sabe de um lugar do mapa além do nome: descrição, foto pública com o crédito,
/// endereço, telefone, site e horário. Aparece quando a pessoa toca no pin; campos vazios ficam nulos.
/// </summary>
public sealed record MapPlaceDetails(
    Guid MapEntityId,
    Guid TerritoryId,
    string SourceCode,
    string? Description,
    string? ImageUrl,
    string? ImageCredit,
    string? Address,
    string? Phone,
    string? Website,
    string? OpeningHours,
    DateTime UpdatedAtUtc);
