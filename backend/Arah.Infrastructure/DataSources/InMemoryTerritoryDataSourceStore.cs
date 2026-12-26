using System.Collections.Concurrent;
using Arah.Application.Interfaces.DataSources;
using Arah.Domain.DataSources;

namespace Arah.Infrastructure.DataSources;

/// <summary>Fontes de dados por território em memória (desenvolvimento e testes).</summary>
public sealed class InMemoryTerritoryDataSourceStore : ITerritoryDataSourceStore
{
    private readonly ConcurrentDictionary<(Guid TerritoryId, string Code), TerritoryDataSourceSetting> _settings = new();
    private readonly ConcurrentDictionary<(Guid TerritoryId, string Code, string ExternalId), SeededMapEntityLink> _links = new();
    private readonly ConcurrentDictionary<(Guid TerritoryId, string Code, string ExternalId), TerritorySourceAlert> _alerts = new();
    private readonly ConcurrentDictionary<Guid, MapPlaceDetails> _details = new();

    private static string Key(string code) => code.Trim().ToLowerInvariant();

    public Task<IReadOnlyList<TerritoryDataSourceSetting>> ListSettingsAsync(Guid territoryId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TerritoryDataSourceSetting>>(
            _settings.Where(kv => kv.Key.TerritoryId == territoryId).Select(kv => kv.Value).ToList());

    public Task<TerritoryDataSourceSetting?> GetSettingAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken) =>
        Task.FromResult(_settings.TryGetValue((territoryId, Key(sourceCode)), out var setting) ? setting : null);

    public Task UpsertSettingAsync(TerritoryDataSourceSetting setting, CancellationToken cancellationToken)
    {
        _settings.AddOrUpdate(
            (setting.TerritoryId, Key(setting.SourceCode)),
            setting,
            (_, current) => current with
            {
                Enabled = setting.Enabled,
                RefreshMinutes = setting.RefreshMinutes,
                NextRunAtUtc = setting.NextRunAtUtc,
                UpdatedAtUtc = setting.UpdatedAtUtc,
                UpdatedByUserId = setting.UpdatedByUserId
            });
        return Task.CompletedTask;
    }

    public Task RecordRunAsync(TerritoryDataSourceSetting run, CancellationToken cancellationToken)
    {
        _settings.AddOrUpdate(
            (run.TerritoryId, Key(run.SourceCode)),
            run,
            (_, current) => current with
            {
                LastRunAtUtc = run.LastRunAtUtc,
                NextRunAtUtc = run.NextRunAtUtc,
                LastStatus = run.LastStatus,
                LastError = run.LastError,
                LastItemCount = run.LastItemCount,
                ConsecutiveFailures = run.ConsecutiveFailures,
                UpdatedAtUtc = run.UpdatedAtUtc
            });
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> ListExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        IReadOnlySet<string> ids = _links.Keys
            .Where(k => k.TerritoryId == territoryId && k.Code == code)
            .Select(k => k.ExternalId)
            .ToHashSet(StringComparer.Ordinal);
        return Task.FromResult(ids);
    }

    public Task AddLinksAsync(IReadOnlyList<SeededMapEntityLink> links, CancellationToken cancellationToken)
    {
        foreach (var link in links)
            _links.TryAdd((link.TerritoryId, Key(link.SourceCode), link.ExternalId), link);
        return Task.CompletedTask;
    }

    public Task TouchLinksAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<string> externalIds, DateTime seenAtUtc, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        foreach (var id in externalIds)
        {
            var key = (territoryId, code, id);
            if (_links.TryGetValue(key, out var link))
                _links[key] = link with { LastSeenAtUtc = seenAtUtc };
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<Guid>> ListMapEntityIdsAsync(Guid territoryId, IReadOnlyCollection<string> sourceCodes, CancellationToken cancellationToken)
    {
        var codes = sourceCodes.Select(Key).ToHashSet();
        IReadOnlySet<Guid> ids = _links
            .Where(kv => kv.Key.TerritoryId == territoryId && codes.Contains(kv.Key.Code))
            .Select(kv => kv.Value.MapEntityId)
            .ToHashSet();
        return Task.FromResult(ids);
    }

    public Task<IReadOnlySet<string>> ListAlertExternalIdsAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        IReadOnlySet<string> ids = _alerts.Keys
            .Where(k => k.TerritoryId == territoryId && k.Code == code)
            .Select(k => k.ExternalId)
            .ToHashSet(StringComparer.Ordinal);
        return Task.FromResult(ids);
    }

    public Task AddAlertsAsync(IReadOnlyList<TerritorySourceAlert> alerts, CancellationToken cancellationToken)
    {
        foreach (var alert in alerts)
            _alerts.TryAdd((alert.TerritoryId, Key(alert.SourceCode), alert.ExternalId), alert);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> ListVisibleAlertPostIdsAsync(Guid territoryId, string sourceCode, DateTime? expiredBeforeUtc, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        IReadOnlyList<Guid> ids = _alerts
            .Where(kv => kv.Key.TerritoryId == territoryId && kv.Key.Code == code && !kv.Value.Hidden)
            .GroupBy(kv => kv.Value.PostId)
            .Where(g => expiredBeforeUtc is null || g.Max(kv => kv.Value.ExpiresAtUtc) <= expiredBeforeUtc)
            .Select(g => g.Key)
            .ToList();
        return Task.FromResult(ids);
    }

    public Task<IReadOnlyList<TerritorySourceAlert>> ListOpenAlertsAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        IReadOnlyList<TerritorySourceAlert> open = _alerts
            .Where(kv => kv.Key.TerritoryId == territoryId && !kv.Value.Hidden && kv.Value.ExpiresAtUtc > nowUtc)
            .Select(kv => kv.Value)
            .ToList();
        return Task.FromResult(open);
    }

    public Task MarkAlertPostsHiddenAsync(Guid territoryId, IReadOnlyCollection<Guid> postIds, CancellationToken cancellationToken)
    {
        foreach (var kv in _alerts.Where(kv => kv.Key.TerritoryId == territoryId && postIds.Contains(kv.Value.PostId)).ToList())
            _alerts[kv.Key] = kv.Value with { Hidden = true };
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, Guid>> ListLinksAsync(Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        IReadOnlyDictionary<string, Guid> links = _links
            .Where(pair => pair.Key.TerritoryId == territoryId && pair.Key.Code == code)
            .ToDictionary(pair => pair.Key.ExternalId, pair => pair.Value.MapEntityId, StringComparer.Ordinal);
        return Task.FromResult(links);
    }

    public Task UpsertPlaceDetailsAsync(IReadOnlyList<MapPlaceDetails> details, CancellationToken cancellationToken)
    {
        foreach (var item in details)
            _details[item.MapEntityId] = item;
        return Task.CompletedTask;
    }

    public Task DeletePlaceDetailsAsync(Guid territoryId, string sourceCode, IReadOnlyCollection<Guid> mapEntityIds, CancellationToken cancellationToken)
    {
        var code = Key(sourceCode);
        foreach (var id in mapEntityIds)
        {
            if (_details.TryGetValue(id, out var current) && current.TerritoryId == territoryId && Key(current.SourceCode) == code)
                _details.TryRemove(id, out _);
        }

        return Task.CompletedTask;
    }

    public Task<MapPlaceDetails?> GetPlaceDetailsAsync(Guid mapEntityId, CancellationToken cancellationToken) =>
        Task.FromResult(_details.TryGetValue(mapEntityId, out var details) ? details : null);
}
