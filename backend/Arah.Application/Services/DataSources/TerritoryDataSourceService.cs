using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.DataSources;
using Arah.Application.Models;
using Arah.Domain.DataSources;
using Arah.Domain.Feed;
using Arah.Domain.Membership;
using Arah.Domain.Territories;
using Arah.Modules.Map.Application.Interfaces;
using Arah.Modules.Map.Domain;

namespace Arah.Application.Services.DataSources;

/// <summary>Uma fonte como a tela de configurações do território mostra.</summary>
public sealed record TerritoryDataSourceView(
    ExternalDataSource Source,
    bool Enabled,
    bool EnabledIsDefault,
    int RefreshMinutes,
    bool RefreshIsDefault,
    DateTime? LastRunAtUtc,
    DateTime? NextRunAtUtc,
    string? LastStatus,
    string? LastError,
    int LastItemCount,
    bool CanToggle);

/// <summary>Um alerta oficial em vigor, como as telas mostram: o mesmo que está no feed (<c>PostId</c>).</summary>
public sealed record OfficialAlertView(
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
/// Alertas oficiais em vigor e as fontes que não deu para conferir (falharam, nunca rodaram ou estão
/// paradas há muito tempo). Com fonte sem conferir, a tela não pode dizer "nenhum alerta".
/// </summary>
public sealed record OfficialAlertsView(IReadOnlyList<OfficialAlertView> Alerts, IReadOnlyList<string> UncheckedSources);

/// <summary>Resultado de uma execução de fonte.</summary>
public sealed record DataSourceRunResult(int Fetched, int Added, int Matched, int AlreadyKnown);

/// <summary>
/// Fontes de dados abertos por território: cada fonte é uma funcionalidade que nasce ligada e
/// tem frequência própria. A curadoria liga, desliga e ajusta a frequência; o agendador roda as
/// que venceram. Lugares importados entram no mapa como sugestão (status Suggested) e passam pelo
/// fluxo de sempre: moradores confirmam, a curadoria valida ou rejeita. Um lugar rejeitado nunca
/// volta, porque o identificador externo fica guardado.
/// </summary>
public sealed class TerritoryDataSourceService
{
    /// <summary>Autor dos pontos importados (não é uma pessoa; não existe na tabela de usuários).</summary>
    public static readonly Guid SeedingUserId = Guid.Parse("00000000-0000-0000-0000-0000da7a5eed");

    private const int MaxErrorLength = 500;

    private readonly ITerritoryDataSourceStore _store;
    private readonly ITerritoryRepository _territories;
    private readonly IMapRepository _map;
    private readonly IReadOnlyDictionary<string, IPlacesSourceConnector> _connectors;
    private readonly IReadOnlyDictionary<string, IAlertsSourceConnector> _alertConnectors;
    private readonly IFeedRepository? _feed;
    private readonly IPostGeoAnchorRepository? _anchors;
    private readonly AlertCacheService? _alertCache;
    private readonly ITerritoryMembershipRepository? _memberships;
    private readonly IOutbox? _outbox;
    private readonly AccessEvaluator _access;
    private readonly IAuditLogger _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DataSourcesOptions _options;
    private readonly MapEntityCacheService? _mapCache;
    private readonly CacheInvalidationService? _cacheInvalidation;

    public TerritoryDataSourceService(
        ITerritoryDataSourceStore store,
        ITerritoryRepository territories,
        IMapRepository map,
        IEnumerable<IPlacesSourceConnector> connectors,
        AccessEvaluator access,
        IAuditLogger audit,
        IUnitOfWork unitOfWork,
        DataSourcesOptions? options = null,
        MapEntityCacheService? mapCache = null,
        CacheInvalidationService? cacheInvalidation = null,
        IEnumerable<IAlertsSourceConnector>? alertConnectors = null,
        IFeedRepository? feed = null,
        IPostGeoAnchorRepository? anchors = null,
        AlertCacheService? alertCache = null,
        ITerritoryMembershipRepository? memberships = null,
        IOutbox? outbox = null)
    {
        _store = store;
        _territories = territories;
        _map = map;
        _connectors = connectors.ToDictionary(c => c.SourceCode, StringComparer.OrdinalIgnoreCase);
        _access = access;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _options = options ?? new DataSourcesOptions();
        _mapCache = mapCache;
        _cacheInvalidation = cacheInvalidation;
        _alertConnectors = (alertConnectors ?? Array.Empty<IAlertsSourceConnector>())
            .ToDictionary(c => c.SourceCode, StringComparer.OrdinalIgnoreCase);
        _feed = feed;
        _anchors = anchors;
        _alertCache = alertCache;
        _memberships = memberships;
        _outbox = outbox;
    }

    /// <summary>A fonte já tem conector rodando neste servidor.</summary>
    private bool CanRun(ExternalDataSource source) =>
        source.Available && (_connectors.ContainsKey(source.Code) || (_alertConnectors.ContainsKey(source.Code) && _feed is not null));

    /// <summary>Fontes do território com a configuração de fato (curadoria).</summary>
    public async Task<CommunityResult<IReadOnlyList<TerritoryDataSourceView>>> ListAsync(
        Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var denied = await CheckCuratorAsync(userId, territoryId, cancellationToken);
        if (denied is not null)
            return CommunityResult<IReadOnlyList<TerritoryDataSourceView>>.Fail(denied.Value.Error, denied.Value.Message);

        var isAdmin = await _access.IsSystemAdminAsync(userId, cancellationToken);
        var settings = (await _store.ListSettingsAsync(territoryId, cancellationToken))
            .ToDictionary(s => s.SourceCode, StringComparer.OrdinalIgnoreCase);
        var views = ExternalDataSourceCatalog.All
            .Select(source => ToView(source, settings.GetValueOrDefault(source.Code), isAdmin))
            .ToList();
        return CommunityResult<IReadOnlyList<TerritoryDataSourceView>>.Ok(views);
    }

    /// <summary>
    /// Liga/desliga a fonte e ajusta a frequência. <paramref name="refreshMinutes"/> nulo não muda;
    /// zero volta ao padrão da fonte; fora dos limites da fonte é inválido.
    /// </summary>
    public async Task<CommunityResult<TerritoryDataSourceView>> UpdateAsync(
        Guid userId,
        Guid territoryId,
        string sourceCode,
        bool? enabled,
        int? refreshMinutes,
        CancellationToken cancellationToken)
    {
        var denied = await CheckCuratorAsync(userId, territoryId, cancellationToken);
        if (denied is not null)
            return CommunityResult<TerritoryDataSourceView>.Fail(denied.Value.Error, denied.Value.Message);

        var source = ExternalDataSourceCatalog.Find(sourceCode);
        if (source is null)
            return CommunityResult<TerritoryDataSourceView>.Fail(CommunityError.NotFound, "Data source not found.");

        var isAdmin = await _access.IsSystemAdminAsync(userId, cancellationToken);
        var now = DateTime.UtcNow;
        var current = await _store.GetSettingAsync(territoryId, source.Code, cancellationToken)
            ?? TerritoryDataSourceSetting.Default(territoryId, source.Code, now);
        var next = current;

        if (enabled is { } on && on != current.IsEnabled(source))
        {
            if (source.AdminOnlyToggle && !isAdmin)
                return CommunityResult<TerritoryDataSourceView>.Fail(
                    CommunityError.Forbidden, "Official risk alerts can only be turned off by the platform administration.");

            next = next with { Enabled = on };
            // Religada e nunca rodou (ou atrasada): roda na próxima passada do agendador.
            if (on && (next.NextRunAtUtc is null || next.NextRunAtUtc > now))
                next = next with { NextRunAtUtc = now };
        }

        if (refreshMinutes is { } minutes)
        {
            if (minutes == 0)
            {
                next = next with { RefreshMinutes = null };
            }
            else
            {
                var asked = TimeSpan.FromMinutes(minutes);
                if (minutes < 0 || asked < source.MinRefresh || asked > source.MaxRefresh)
                    return CommunityResult<TerritoryDataSourceView>.Fail(
                        CommunityError.Invalid,
                        $"Refresh must be between {(int)source.MinRefresh.TotalMinutes} and {(int)source.MaxRefresh.TotalMinutes} minutes.");
                next = next with { RefreshMinutes = minutes };
            }

            // A próxima execução segue a frequência nova a partir da última.
            if (next.LastRunAtUtc is { } last)
                next = next with { NextRunAtUtc = last + next.EffectiveRefresh(source) };
        }

        if (next != current)
        {
            next = next with { UpdatedAtUtc = now, UpdatedByUserId = userId };
            await _store.UpsertSettingAsync(next, cancellationToken);

            // Fonte de alertas desligada: os alertas dela em vigor saem do feed e do mapa.
            if (source.Kind == DataSourceKind.Alerts && !next.IsEnabled(source) && current.IsEnabled(source))
                await HideAlertPostsAsync(territoryId, source.Code, null, cancellationToken);
            await _audit.LogAsync(
                new AuditEntry($"datasource.updated.{source.Code}", userId, territoryId, territoryId, now),
                cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            InvalidateMap(territoryId);
        }

        return CommunityResult<TerritoryDataSourceView>.Ok(ToView(source, next, isAdmin));
    }

    /// <summary>"Atualizar agora" na tela de configurações (curadoria).</summary>
    public async Task<CommunityResult<TerritoryDataSourceView>> RunNowAsync(
        Guid userId, Guid territoryId, string sourceCode, CancellationToken cancellationToken)
    {
        var denied = await CheckCuratorAsync(userId, territoryId, cancellationToken);
        if (denied is not null)
            return CommunityResult<TerritoryDataSourceView>.Fail(denied.Value.Error, denied.Value.Message);

        var source = ExternalDataSourceCatalog.Find(sourceCode);
        if (source is null)
            return CommunityResult<TerritoryDataSourceView>.Fail(CommunityError.NotFound, "Data source not found.");
        if (!CanRun(source))
            return CommunityResult<TerritoryDataSourceView>.Fail(CommunityError.Conflict, "This data source is not available yet.");

        var setting = await _store.GetSettingAsync(territoryId, source.Code, cancellationToken)
            ?? TerritoryDataSourceSetting.Default(territoryId, source.Code, DateTime.UtcNow);
        if (!setting.IsEnabled(source))
            return CommunityResult<TerritoryDataSourceView>.Fail(CommunityError.Conflict, "This data source is turned off for the territory.");

        var territory = (await _territories.GetByIdAsync(territoryId, cancellationToken))!;
        var after = await RunAsync(territory, source, setting, userId, DateTime.UtcNow, cancellationToken);
        var isAdmin = await _access.IsSystemAdminAsync(userId, cancellationToken);
        return CommunityResult<TerritoryDataSourceView>.Ok(ToView(source, after, isAdmin));
    }

    /// <summary>
    /// Passada do agendador: roda as fontes ligadas e vencidas dos territórios ativos, as mais
    /// atrasadas primeiro, até <see cref="DataSourcesOptions.MaxRunsPerTick"/>. Devolve quantas rodaram.
    /// </summary>
    public async Task<int> RunDueAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            return 0;

        var runnable = ExternalDataSourceCatalog.All
            .Where(CanRun)
            .ToList();
        if (runnable.Count == 0)
            return 0;

        var due = new List<(Territory Territory, ExternalDataSource Source, TerritoryDataSourceSetting Setting, DateTime DueAt)>();
        foreach (var territory in await _territories.ListByStatusAsync(TerritoryStatus.Active, cancellationToken))
        {
            var settings = (await _store.ListSettingsAsync(territory.Id, cancellationToken))
                .ToDictionary(s => s.SourceCode, StringComparer.OrdinalIgnoreCase);
            foreach (var source in runnable)
            {
                var setting = settings.GetValueOrDefault(source.Code)
                    ?? TerritoryDataSourceSetting.Default(territory.Id, source.Code, nowUtc);
                if (!setting.IsEnabled(source))
                    continue;

                // Nunca rodou: vence na hora (território novo já nasce com mapa).
                var dueAt = setting.NextRunAtUtc ?? DateTime.MinValue;
                if (dueAt <= nowUtc)
                    due.Add((territory, source, setting, dueAt));
            }
        }

        var ran = 0;
        foreach (var item in due.OrderBy(d => d.DueAt).Take(_options.MaxRunsPerTick))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await RunAsync(item.Territory, item.Source, item.Setting, SeedingUserId, nowUtc, cancellationToken);
            ran++;
        }

        return ran;
    }

    /// <summary>Pontos do mapa que devem sumir: sugestões ainda não validadas de fontes desligadas.</summary>
    public async Task<IReadOnlySet<Guid>> GetHiddenMapEntityIdsAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var settings = await _store.ListSettingsAsync(territoryId, cancellationToken);
        var disabled = settings
            .Select(s => (Setting: s, Source: ExternalDataSourceCatalog.Find(s.SourceCode)))
            .Where(x => x.Source is not null && !x.Setting.IsEnabled(x.Source))
            .Select(x => x.Source!.Code)
            .ToList();
        if (disabled.Count == 0)
            return new HashSet<Guid>();
        return await _store.ListMapEntityIdsAsync(territoryId, disabled, cancellationToken);
    }

    private async Task<TerritoryDataSourceSetting> RunAsync(
        Territory territory,
        ExternalDataSource source,
        TerritoryDataSourceSetting setting,
        Guid actorUserId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var interval = setting.EffectiveRefresh(source);
        TerritoryDataSourceSetting after;
        try
        {
            var result = _connectors.ContainsKey(source.Code)
                ? await SeedPlacesAsync(territory, source, nowUtc, cancellationToken)
                : await PublishAlertsAsync(territory, source, nowUtc, cancellationToken);
            after = setting with
            {
                LastRunAtUtc = nowUtc,
                NextRunAtUtc = nowUtc + interval + Jitter(territory.Id, interval),
                LastStatus = TerritoryDataSourceSetting.StatusOk,
                LastError = null,
                LastItemCount = result.Added,
                ConsecutiveFailures = 0
            };
            await _audit.LogAsync(
                new AuditEntry($"datasource.run.{source.Code}", actorUserId, territory.Id, territory.Id, nowUtc),
                cancellationToken);
        }
        // Timeout do HttpClient também é OperationCanceledException: só é cancelamento de verdade quando o
        // token de quem chamou foi cancelado; senão é falha da fonte (registra e tenta de novo depois).
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Falhou: tenta de novo mais cedo, dobrando a espera a cada falha, sem passar da frequência normal.
            var failures = setting.ConsecutiveFailures + 1;
            var backoff = TimeSpan.FromMinutes(Math.Min(interval.TotalMinutes, 30 * Math.Pow(2, Math.Min(failures - 1, 10))));
            var message = ex.Message.Length > MaxErrorLength ? ex.Message[..MaxErrorLength] : ex.Message;
            after = setting with
            {
                LastRunAtUtc = nowUtc,
                NextRunAtUtc = nowUtc + backoff,
                LastStatus = TerritoryDataSourceSetting.StatusError,
                LastError = message,
                ConsecutiveFailures = failures
            };
        }

        after = after with { UpdatedAtUtc = nowUtc };
        // Só o resultado da execução: se a curadoria mudou a fonte enquanto ela rodava, a mudança fica.
        await _store.RecordRunAsync(after, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return await _store.GetSettingAsync(territory.Id, source.Code, cancellationToken) ?? after;
    }

    private async Task<DataSourceRunResult> SeedPlacesAsync(
        Territory territory, ExternalDataSource source, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var connector = _connectors[source.Code];
        var fetched = await connector.FetchAsync(territory, _options.DefaultRadiusKm, cancellationToken);

        var known = await _store.ListLinksAsync(territory.Id, source.Code, cancellationToken);
        var existing = (await _map.ListByTerritoryAsync(territory.Id, cancellationToken)).ToList();

        var seen = new List<string>();
        var links = new List<SeededMapEntityLink>();
        // Descrição, foto, endereço...: entram (ou são atualizados) também nos lugares já importados.
        var details = new List<MapPlaceDetails>();
        // Lugar que a fonte já descreveu e agora não diz mais nada: os detalhes antigos saem.
        var cleared = new List<Guid>();
        void Details(ExternalPlace place, Guid entityId)
        {
            if (place.Details is { IsEmpty: false } d)
                details.Add(ToDetails(d, entityId, territory.Id, source.Code, nowUtc));
            else
                cleared.Add(entityId);
        }
        var added = 0;
        var matched = 0;
        var alreadyKnown = 0;

        foreach (var place in fetched)
        {
            if (string.IsNullOrWhiteSpace(place.ExternalId) || string.IsNullOrWhiteSpace(place.Name))
                continue;
            if (!TerritoryGeometry.Contains(territory, place.Latitude, place.Longitude, _options.DefaultRadiusKm))
                continue;

            // Já importado (ou rejeitado pela curadoria): só marca que a fonte ainda tem.
            if (known.TryGetValue(place.ExternalId, out var knownEntityId))
            {
                seen.Add(place.ExternalId);
                Details(place, knownEntityId);
                alreadyKnown++;
                continue;
            }

            // Já existe no mapa (alguém sugeriu, ou outra fonte trouxe): liga sem duplicar.
            var twin = FindTwin(existing, place, _options.DedupDistanceMeters);
            if (twin is not null)
            {
                links.Add(new SeededMapEntityLink(territory.Id, source.Code, place.ExternalId, twin.Id, nowUtc, nowUtc));
                Details(place, twin.Id);
                matched++;
                continue;
            }

            if (added >= _options.MaxPlacesPerRun)
                continue;

            var name = place.Name.Trim();
            if (name.Length > 200) name = name[..200];
            var entity = new MapEntity(
                Guid.NewGuid(),
                territory.Id,
                SeedingUserId,
                name,
                place.Category,
                place.Latitude,
                place.Longitude,
                MapEntityStatus.Suggested,
                MapEntityVisibility.Public,
                0,
                nowUtc,
                place.Kind);
            await _map.AddAsync(entity, cancellationToken);
            existing.Add(entity);
            links.Add(new SeededMapEntityLink(territory.Id, source.Code, place.ExternalId, entity.Id, nowUtc, nowUtc));
            Details(place, entity.Id);
            added++;
        }

        if (added > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
            InvalidateMap(territory.Id);
        }

        // Depois do commit dos pontos: se cair aqui, a próxima execução casa pelo nome e posição.
        if (links.Count > 0)
            await _store.AddLinksAsync(links, cancellationToken);
        if (seen.Count > 0)
            await _store.TouchLinksAsync(territory.Id, source.Code, seen, nowUtc, cancellationToken);
        if (details.Count > 0)
            await _store.UpsertPlaceDetailsAsync(details, cancellationToken);
        if (cleared.Count > 0)
            await _store.DeletePlaceDetailsAsync(territory.Id, source.Code, cleared, cancellationToken);

        return new DataSourceRunResult(fetched.Count, added, matched, alreadyKnown);
    }

    /// <summary>
    /// Detalhes públicos de um lugar do mapa (descrição, foto com crédito, endereço...), para quem pode ver
    /// o lugar; nulo quando o lugar não existe, a pessoa não vê, ou nenhuma fonte trouxe detalhes.
    /// </summary>
    public async Task<MapPlaceDetails?> GetPlaceDetailsAsync(Guid territoryId, Guid entityId, Guid? userId, CancellationToken cancellationToken)
    {
        var entity = await _map.GetByIdAsync(entityId, cancellationToken);
        if (entity is null || entity.TerritoryId != territoryId)
            return null;
        if (entity.Visibility != MapEntityVisibility.Public &&
            (userId is null || !await _access.IsResidentAsync(userId.Value, territoryId, cancellationToken)))
            return null;
        return await _store.GetPlaceDetailsAsync(entityId, cancellationToken);
    }

    private static MapPlaceDetails ToDetails(ExternalPlaceDetails d, Guid entityId, Guid territoryId, string sourceCode, DateTime nowUtc) =>
        new(entityId, territoryId, sourceCode,
            Clip(d.Description, 1000), Clip(d.ImageUrl, 1000), Clip(d.ImageCredit, 300), Clip(d.Address, 300),
            Clip(d.Phone, 80), Clip(d.Website, 500), Clip(d.OpeningHours, 300), nowUtc);

    private static string? Clip(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length > max ? trimmed[..max] : trimmed;
    }

    /// <summary>
    /// Alertas oficiais: esconde os vencidos e publica os novos como post de alerta público (todos veem,
    /// sem passar pela curadoria e sem depender do recurso "posts de alerta"), com pin no mapa.
    /// </summary>
    private async Task<DataSourceRunResult> PublishAlertsAsync(
        Territory territory, ExternalDataSource source, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var gate = AlertGate(territory.Id);
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await PublishAlertsCoreAsync(territory, source, nowUtc, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<DataSourceRunResult> PublishAlertsCoreAsync(
        Territory territory, ExternalDataSource source, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await HideAlertPostsAsync(territory.Id, source.Code, nowUtc, cancellationToken);

        var connector = _alertConnectors[source.Code];
        IReadOnlyList<ExternalAlert> fetched;
        PartialAlertsFetchException? partial = null;
        try
        {
            fetched = await connector.FetchAsync(territory, _options.DefaultRadiusKm, cancellationToken);
        }
        catch (PartialAlertsFetchException ex)
        {
            // Publica o que veio e só depois conta a execução como falha.
            partial = ex;
            fetched = ex.Alerts;
        }

        var known = await _store.ListAlertExternalIdsAsync(territory.Id, source.Code, cancellationToken);
        var fresh = fetched
            .Where(a => !string.IsNullOrWhiteSpace(a.ExternalId) && !known.Contains(a.ExternalId) && a.ExpiresAtUtc > nowUtc)
            .GroupBy(a => a.ExternalId)
            .Select(g => g.First())
            .ToList();
        if (fresh.Count == 0)
            return partial is null ? new DataSourceRunResult(fetched.Count, 0, 0, fetched.Count) : throw partial;

        // Agrupadas (focos de calor): tudo da execução num post. Senão, um post por aviso, e o mesmo aviso
        // repetido (o INMET publica a mesma tempestade em vários avisos seguidos) vira um post só.
        var batches = connector.GroupNewItems
            ? new List<List<ExternalAlert>> { fresh }
            : fresh.GroupBy(a => a.Title).Select(g => g.OrderByDescending(a => a.ExpiresAtUtc).ToList()).ToList();

        // Avisos iguais a um que ainda está no feed só estendem o prazo dele.
        var openByTitle = new Dictionary<string, Guid>(StringComparer.Ordinal);
        if (!connector.GroupNewItems)
        {
            foreach (var postId in await _store.ListVisibleAlertPostIdsAsync(territory.Id, source.Code, null, cancellationToken))
            {
                if (await _feed!.GetPostAsync(postId, cancellationToken) is { Status: PostStatus.Published } open)
                    openByTitle.TryAdd(open.Title, open.Id);
            }
        }

        var records = new List<TerritorySourceAlert>();
        var created = 0;
        var merged = 0;
        foreach (var batch in batches)
        {
            var first = batch[0];
            var grouped = connector.GroupNewItems && batch.Count > 1;
            var title = Truncate(grouped ? $"{batch.Count} × {first.Title}" : first.Title, 200);
            var expiresAt = batch.Max(a => a.ExpiresAtUtc);

            if (!connector.GroupNewItems && openByTitle.TryGetValue(title, out var openPostId))
            {
                records.AddRange(batch.Select(a =>
                    new TerritorySourceAlert(territory.Id, source.Code, a.ExternalId, openPostId, expiresAt, nowUtc, false, a.Severity)));
                merged += batch.Count;
                continue;
            }

            var content = grouped
                ? string.Join("\n", batch.Take(10).Select(a => "• " + a.Description))
                  + (batch.Count > 10 ? $"\n… e mais {batch.Count - 10}." : string.Empty)
                : first.Description;
            content = $"{content}\n\n{source.Attribution}";

            var post = new CommunityPost(
                Guid.NewGuid(),
                territory.Id,
                SeedingUserId,
                title,
                Truncate(content, 4000),
                PostType.Alert,
                PostVisibility.Public,
                PostStatus.Published,
                null,
                nowUtc,
                tags: new[] { "alerta", source.Code });
            await _feed!.AddPostAsync(post, cancellationToken);

            if (_anchors is not null)
            {
                var points = batch.SelectMany(a => a.Points).Take(20).ToList();
                if (points.Count == 0)
                    points.Add(new AlertPoint(territory.Latitude, territory.Longitude));
                await _anchors.AddAsync(
                    points.Select(p => new Arah.Modules.Map.Domain.PostGeoAnchor(
                        Guid.NewGuid(), post.Id, p.Latitude, p.Longitude, Common.Constants.Posts.PostAnchorType, nowUtc)).ToList(),
                    cancellationToken);
            }

            records.AddRange(batch.Select(a =>
                new TerritorySourceAlert(territory.Id, source.Code, a.ExternalId, post.Id, expiresAt, nowUtc, false, a.Severity)));
            openByTitle.TryAdd(title, post.Id);
            created++;

            // Risco alto avisa os membros, uma vez por alerta: o repetido só estende o prazo, acima.
            if (batch.Any(a => OfficialAlertSeverity.IsHigh(a.Severity)))
                await NotifyMembersAsync(territory.Id, post.Id, title, source.Attribution, nowUtc, cancellationToken);
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        await _store.AddAlertsAsync(records, cancellationToken);
        InvalidateFeed(territory.Id);
        if (partial is not null)
            throw partial;
        return new DataSourceRunResult(fetched.Count, created, merged, fetched.Count - fresh.Count);
    }

    private static readonly JsonSerializerOptions NotificationJson = new(JsonSerializerDefaults.Web);

    /// <summary>"alert.created" respeita a preferência "alertas" de cada pessoa e abre a tela Alertas.</summary>
    private async Task NotifyMembersAsync(
        Guid territoryId, Guid postId, string title, string attribution, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (_outbox is null || _memberships is null)
            return;
        var recipients = await _memberships.ListUserIdsByTerritoryAsync(territoryId, null, cancellationToken);
        if (recipients.Count == 0)
            return;
        var payload = new NotificationDispatchPayload("alert.created", recipients, title, attribution,
            new Dictionary<string, string>
            {
                ["territoryId"] = territoryId.ToString(),
                ["postId"] = postId.ToString()
            });
        await _outbox.EnqueueAsync(
            new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, NotificationJson), nowUtc),
            cancellationToken);
    }

    /// <summary>
    /// Alertas oficiais em vigor no território, para a tela Alertas e "Para saber": os mesmos posts que o
    /// feed mostra, com grau e prazo. Públicos: valem também para visitantes. Mais graves primeiro.
    /// </summary>
    public async Task<OfficialAlertsView> ListOfficialAlertsAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (_feed is null)
            return new OfficialAlertsView(Array.Empty<OfficialAlertView>(), Array.Empty<string>());

        var alerts = new List<OfficialAlertView>();
        var open = await _store.ListOpenAlertsAsync(territoryId, nowUtc, cancellationToken);
        foreach (var group in open.GroupBy(a => a.PostId))
        {
            // Post apagado ou escondido pela moderação não volta por aqui.
            if (await _feed.GetPostAsync(group.Key, cancellationToken) is not { Status: PostStatus.Published } post)
                continue;
            var source = ExternalDataSourceCatalog.Find(group.First().SourceCode);
            if (source is null)
                continue;
            alerts.Add(new OfficialAlertView(
                post.Id,
                post.Title,
                post.Content,
                group.Select(a => a.Severity).MaxBy(OfficialAlertSeverity.Rank),
                source.Code,
                source.Attribution,
                source.Url,
                post.CreatedAtUtc,
                group.Max(a => a.ExpiresAtUtc)));
        }

        var settings = (await _store.ListSettingsAsync(territoryId, cancellationToken))
            .ToDictionary(s => s.SourceCode, StringComparer.OrdinalIgnoreCase);
        var unverified = new List<string>();
        foreach (var source in ExternalDataSourceCatalog.All.Where(s => s.Kind == DataSourceKind.Alerts && CanRun(s)))
        {
            var setting = settings.GetValueOrDefault(source.Code)
                ?? TerritoryDataSourceSetting.Default(territoryId, source.Code, nowUtc);
            if (setting.IsEnabled(source) && !IsFresh(source, setting, nowUtc))
                unverified.Add(source.Name);
        }

        return new OfficialAlertsView(
            alerts.OrderByDescending(a => OfficialAlertSeverity.Rank(a.Severity)).ThenBy(a => a.ExpiresAtUtc).ToList(),
            unverified);
    }

    /// <summary>A última consulta deu certo e não é velha demais (até três intervalos, no mínimo 6 h).</summary>
    private static bool IsFresh(ExternalDataSource source, TerritoryDataSourceSetting setting, DateTime nowUtc)
    {
        if (setting.LastStatus != TerritoryDataSourceSetting.StatusOk || setting.LastRunAtUtc is not { } last)
            return false;
        var limit = TimeSpan.FromHours(Math.Max(6, setting.EffectiveRefresh(source).TotalHours * 3));
        return nowUtc - last <= limit;
    }

    private static readonly ConcurrentDictionary<Guid, DateTime> LastExpirySweepUtc = new();

    /// <summary>De quanto em quanto tempo, no máximo, a leitura do feed confere alertas vencidos.</summary>
    internal static readonly TimeSpan ExpirySweepInterval = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Tira do feed e do mapa os alertas oficiais já vencidos do território, sem esperar a próxima
    /// sincronização da fonte. Chamado ao abrir o feed (no máximo a cada <see cref="ExpirySweepInterval"/>
    /// por território): onde o servidor dorme entre acessos, a sincronização agendada pode passar dias sem
    /// rodar e o aviso vencido ficava no feed como se valesse.
    /// </summary>
    public async Task<bool> HideExpiredAlertsAsync(Guid territoryId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (_feed is null || _alertConnectors.Count == 0)
            return false;
        // Reserva atômica: duas aberturas simultâneas do feed não fazem a conferência duas vezes.
        while (true)
        {
            if (LastExpirySweepUtc.TryGetValue(territoryId, out var last))
            {
                if (nowUtc - last < ExpirySweepInterval)
                    return false;
                if (LastExpirySweepUtc.TryUpdate(territoryId, nowUtc, last))
                    break;
            }
            else if (LastExpirySweepUtc.TryAdd(territoryId, nowUtc))
            {
                break;
            }
        }

        // Mesma trava da publicação de alertas: a conferência não esconde um post em que a sincronização
        // acabou de juntar um aviso novo ainda válido.
        var gate = AlertGate(territoryId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            foreach (var sourceCode in _alertConnectors.Keys)
                await HideAlertPostsAsync(territoryId, sourceCode, nowUtc, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
        return true;
    }

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> AlertGates = new();

    /// <summary>Uma escrita de alertas por território de cada vez (nesta instância).</summary>
    private static SemaphoreSlim AlertGate(Guid territoryId) => AlertGates.GetOrAdd(territoryId, _ => new SemaphoreSlim(1, 1));

    /// <summary>Tira do feed e do mapa os alertas da fonte: vencidos, ou todos (fonte desligada).</summary>
    private async Task HideAlertPostsAsync(Guid territoryId, string sourceCode, DateTime? expiredBeforeUtc, CancellationToken cancellationToken)
    {
        if (_feed is null)
            return;
        var postIds = await _store.ListVisibleAlertPostIdsAsync(territoryId, sourceCode, expiredBeforeUtc, cancellationToken);
        if (postIds.Count == 0)
            return;
        foreach (var postId in postIds)
            await _feed.UpdateStatusAsync(postId, PostStatus.Hidden, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        await _store.MarkAlertPostsHiddenAsync(territoryId, postIds, cancellationToken);
        InvalidateFeed(territoryId);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    /// <summary>Ponto do mapa que é o mesmo lugar: perto e com nome igual ou um contendo o outro.</summary>
    public static MapEntity? FindTwin(IEnumerable<MapEntity> existing, ExternalPlace place, double maxDistanceMeters)
    {
        var key = NameKey(place.Name);
        if (key.Length == 0)
            return null;

        foreach (var entity in existing)
        {
            var distanceMeters = TerritoryGeometry.DistanceKm(entity.Latitude, entity.Longitude, place.Latitude, place.Longitude) * 1000;
            if (distanceMeters > maxDistanceMeters)
                continue;

            var other = NameKey(entity.Name);
            if (other == key)
                return entity;
            if (other.Length >= 4 && key.Length >= 4 && (other.Contains(key, StringComparison.Ordinal) || key.Contains(other, StringComparison.Ordinal)))
                return entity;
        }

        return null;
    }

    /// <summary>Nome sem acento, caixa, pontuação nem espaços ("Cachoeira do Sonho!" → "cachoeiradosonho").</summary>
    public static string NameKey(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;
        var decomposed = name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(c))
                builder.Append(c);
        }

        return builder.ToString();
    }

    /// <summary>Atraso fixo por território (até 10% do intervalo, no máximo 1 h) para não consultar tudo junto.</summary>
    public static TimeSpan Jitter(Guid territoryId, TimeSpan interval)
    {
        var maxMinutes = (int)Math.Min(60, interval.TotalMinutes / 10);
        if (maxMinutes <= 0)
            return TimeSpan.Zero;
        var bytes = territoryId.ToByteArray();
        var seed = BitConverter.ToUInt16(bytes, 0);
        return TimeSpan.FromMinutes(seed % (maxMinutes + 1));
    }

    private TerritoryDataSourceView ToView(ExternalDataSource source, TerritoryDataSourceSetting? setting, bool isAdmin)
    {
        var s = setting ?? TerritoryDataSourceSetting.Default(Guid.Empty, source.Code, DateTime.UtcNow);
        return new TerritoryDataSourceView(
            source,
            s.IsEnabled(source),
            s.Enabled is null,
            (int)s.EffectiveRefresh(source).TotalMinutes,
            s.RefreshMinutes is null,
            s.LastRunAtUtc,
            s.NextRunAtUtc,
            s.LastStatus,
            s.LastError,
            s.LastItemCount,
            !source.AdminOnlyToggle || isAdmin);
    }

    private async Task<(CommunityError Error, string Message)?> CheckCuratorAsync(
        Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var territory = await _territories.GetByIdAsync(territoryId, cancellationToken);
        if (territory is null)
            return (CommunityError.NotFound, "Territory not found.");
        var isCurator = await _access.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken);
        return isCurator ? null : (CommunityError.Forbidden, "Only the territory curation can manage data sources.");
    }

    private void InvalidateFeed(Guid territoryId)
    {
        _cacheInvalidation?.InvalidateFeedCache(territoryId);
        _alertCache?.InvalidateTerritoryAlerts(territoryId);
    }

    private void InvalidateMap(Guid territoryId)
    {
        _mapCache?.InvalidateTerritoryEntities(territoryId);
        _cacheInvalidation?.InvalidateMapEntityCache(territoryId);
    }
}
