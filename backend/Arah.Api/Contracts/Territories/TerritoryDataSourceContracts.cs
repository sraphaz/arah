namespace Arah.Api.Contracts.Territories;

/// <summary>
/// Uma fonte de dados abertos do território. <c>kind</c>: Places, Reference, Alerts ou Knowledge.
/// <c>available</c> falso = ainda sem conector ("em breve"): a escolha fica guardada e vale quando chegar.
/// Frequências em minutos. <c>lastStatus</c>: ok ou error.
/// </summary>
public sealed record TerritoryDataSourceResponse(
    string Code,
    string Name,
    string Description,
    string Kind,
    string License,
    string Attribution,
    string Url,
    bool Available,
    bool Enabled,
    bool EnabledIsDefault,
    bool CanToggle,
    int RefreshMinutes,
    bool RefreshIsDefault,
    int DefaultRefreshMinutes,
    int MinRefreshMinutes,
    int MaxRefreshMinutes,
    DateTime? LastRunAtUtc,
    DateTime? NextRunAtUtc,
    string? LastStatus,
    string? LastError,
    int LastItemCount);

public sealed record TerritoryDataSourcesResponse(Guid TerritoryId, IReadOnlyList<TerritoryDataSourceResponse> Sources);

/// <summary>
/// Muda uma fonte: <c>enabled</c> liga/desliga; <c>refreshMinutes</c> ajusta a frequência
/// (0 volta ao padrão). Campo ausente não muda.
/// </summary>
public sealed record UpdateTerritoryDataSourceRequest(bool? Enabled, int? RefreshMinutes);

/// <summary>
/// Um alerta oficial em vigor. <c>severity</c>: watch (perigo potencial), warning (perigo), emergency
/// (grande perigo) ou nulo quando a fonte não informa. <c>postId</c>: o post do mesmo alerta no feed.
/// </summary>
public sealed record OfficialAlertResponse(
    Guid PostId,
    string Title,
    string Description,
    string? Severity,
    string SourceCode,
    string Attribution,
    string SourceUrl,
    DateTime PublishedAtUtc,
    DateTime ExpiresAtUtc);

/// <summary>
/// Alertas oficiais em vigor. <c>uncheckedSources</c>: fontes ligadas que não deu para conferir agora;
/// com alguma nesta lista, "sem alertas" não quer dizer "sem perigo".
/// </summary>
public sealed record OfficialAlertsResponse(IReadOnlyList<OfficialAlertResponse> Alerts, IReadOnlyList<string> UncheckedSources);
