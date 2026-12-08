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
