using System.Globalization;
using System.Text;
using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Feed;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;
using Arah.Modules.Map.Domain;

namespace Arah.Application.Services.Intelligence;

/// <summary>Alerta de inteligência como a comunidade vê (com o bloco de fonte e a linha do tempo).</summary>
public sealed record TerritorialAlertView(
    Guid Id,
    Guid TerritoryId,
    Guid? PostId,
    string Title,
    string? Summary,
    string Severity,
    string Category,
    string Status,
    string SourceBlock,
    string? SourceUrl,
    double? Confidence,
    bool AutoPublished,
    DateTime? StartsAtUtc,
    DateTime? ValidUntilUtc,
    DateTime? PublishedAtUtc,
    IReadOnlyList<AlertTimelineEntryView> Timeline,
    bool ViewerCanUpdate = false,
    AlertAreaView? Area = null);

/// <summary>Onde o alerta vale (retângulo do sinal): o app desenha no mapa e centraliza nele.</summary>
public sealed record AlertAreaView(double West, double South, double East, double North)
{
    public double CenterLatitude => (South + North) / 2;
    public double CenterLongitude => (West + East) / 2;
}

/// <summary>Registro da linha do tempo como a comunidade vê: o tipo vai como texto e sem o id de quem escreveu.</summary>
public sealed record AlertTimelineEntryView(string Kind, string Text, DateTime CreatedAtUtc);

public enum AlertUpdateStatus
{
    Done,
    NotFound,
    Forbidden,
    Invalid,
    Ended,
}

/// <summary>
/// TI-3: leva ao território o sinal aprovado pela curadoria como alerta: post do tipo Alert no feed
/// (com âncora no mapa), bloco de fonte obrigatório, linha do tempo só de acréscimos e notificação
/// <c>intelligence.alert</c> (respeita a preferência "alertas" de cada pessoa). Publicar exige
/// validade; o alerta sai do feed e do mapa quando vence ou a curadoria o encerra.
/// </summary>
public sealed class IntelligencePublisher : ISignalPublisher
{
    public const string ReferenceType = "INTELLIGENCE_ALERT";
    public const int MaxUpdateText = 1000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IIntelligenceStore _store;
    private readonly IFeedRepository _feed;
    private readonly IPostGeoAnchorRepository? _anchors;
    private readonly ITerritoryMembershipRepository? _memberships;
    private readonly IOutbox? _outbox;
    private readonly AccessEvaluator? _access;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly CacheInvalidationService? _cache;
    private readonly Func<DateTime> _clock;

    private readonly IntelligencePolicyService? _policies;

    public IntelligencePublisher(
        IIntelligenceStore store,
        IFeedRepository feed,
        IPostGeoAnchorRepository? anchors = null,
        ITerritoryMembershipRepository? memberships = null,
        IOutbox? outbox = null,
        AccessEvaluator? access = null,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        CacheInvalidationService? cache = null,
        Func<DateTime>? clock = null,
        IntelligencePolicyService? policies = null)
    {
        _policies = policies;
        _store = store;
        _feed = feed;
        _anchors = anchors;
        _memberships = memberships;
        _outbox = outbox;
        _access = access;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _cache = cache;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>Texto obrigatório de fonte: atribuição do provedor e, quando há, o link da fonte.</summary>
    public static string SourceBlock(ExternalSignal signal) =>
        signal.SourceUrl is { Length: > 0 } url ? $"Fonte: {signal.Attribution} — {url}" : $"Fonte: {signal.Attribution}";

    public async Task<SignalTerritoryMatch?> PublishAsync(SignalTerritoryMatch decided, ExternalSignal signal, Guid decidedByUserId, CancellationToken ct)
    {
        var now = _clock();
        // Sem validade não publica; vencido também não.
        if (decided.ValidUntilUtc is not { } validUntil || validUntil <= now) return null;
        if (decided.Status is not (SignalMatchStatus.Approved or SignalMatchStatus.Adjusted)) return null;

        var autoPublished = decided.DecidedByUserId == IntelligenceOptions.SystemUserId;
        var title = Truncate(decided.AdjustedTitle ?? signal.Title, 200);
        var summary = decided.AdjustedSummary ?? signal.Summary;
        var severity = decided.AdjustedSeverity ?? signal.Severity;
        var content = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(summary)) content.AppendLine(summary).AppendLine();
        content.Append("Gravidade: ").Append(SeverityLabel(severity)).Append(" · válido até ")
            .Append(validUntil.ToString("dd/MM HH:mm 'UTC'", CultureInfo.InvariantCulture)).AppendLine();
        if (autoPublished) content.AppendLine("Publicado automaticamente pela política do território.");
        content.AppendLine().Append(SourceBlock(signal));

        // O post tem o mesmo id do alerta: se uma publicação anterior gravou o post e parou antes de
        // marcar o alerta, publicar de novo encontra o post e só conclui (sem duplicar nem notificar de novo).
        var postId = decided.Id;
        if (await _feed.GetPostAsync(postId, ct) is null)
        {
            var post = new CommunityPost(postId, decided.TerritoryId, decidedByUserId, title, Truncate(content.ToString(), 4000),
                PostType.Alert, PostVisibility.Public, PostStatus.Published, null, now,
                referenceType: ReferenceType, referenceId: decided.Id,
                tags: new[] { "alerta", "inteligencia", signal.Category });
            await _feed.AddPostAsync(post, ct);
            if (_anchors is not null)
            {
                var (lat, lon) = ((signal.Area.South + signal.Area.North) / 2, (signal.Area.West + signal.Area.East) / 2);
                await _anchors.AddAsync(new[] { new PostGeoAnchor(Guid.NewGuid(), postId, lat, lon, Arah.Application.Common.Constants.Posts.PostAnchorType, now) }, ct);
            }

            if (_audit is not null)
                await _audit.LogAsync(new AuditEntry("intelligence.alert.published", decidedByUserId, decided.TerritoryId, decided.Id, now), ct);
            // Avisa as pessoas só a partir da gravidade mínima da política (sem ansiedade); abaixo, só feed e mapa.
            var policy = _policies is null ? null : await _policies.GetAsync(decided.TerritoryId, ct);
            if (policy is null || policy.Notifies(severity))
                await NotifyAsync(decided.TerritoryId, decided.Id, postId, title, summary, now, ct);
            // Post, mapa, auditoria e notificação gravados juntos ANTES de marcar o alerta como publicado.
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
            _cache?.InvalidateFeedCache(decided.TerritoryId);
        }

        var published = decided with { Status = SignalMatchStatus.Published, PublishedPostId = postId };
        if (!await _store.TryUpdateMatchAsync(published, decided.Status, ct)) return null;

        await _store.AddAlertUpdateAsync(new AlertUpdate(Guid.NewGuid(), decided.Id, decided.TerritoryId, AlertUpdateKind.Published,
            autoPublished ? "Publicado automaticamente pela política do território." : "Publicado pela curadoria.", decidedByUserId, now), ct);
        return published;
    }

    /// <summary>Alertas do território: no ar e os encerrados recentes.</summary>
    public async Task<IReadOnlyList<TerritorialAlertView>> ListAsync(Guid territoryId, CancellationToken ct)
    {
        var matches = await _store.ListMatchesByTerritoryAsync(territoryId,
            new[] { SignalMatchStatus.Published, SignalMatchStatus.Ended }, 50, ct);
        var list = new List<TerritorialAlertView>();
        foreach (var m in matches)
            if (await ViewAsync(m, withTimeline: false, ct) is { } view) list.Add(view);
        return list;
    }

    /// <summary>Detalhe com a linha do tempo; <c>ViewerCanUpdate</c> diz se quem vê é da curadoria (a mesma regra das atualizações).</summary>
    public async Task<TerritorialAlertView?> GetAsync(Guid territoryId, Guid alertId, CancellationToken ct, Guid? viewerUserId = null)
    {
        var match = await _store.GetMatchAsync(alertId, ct);
        if (match is null || match.TerritoryId != territoryId || match.Status is not (SignalMatchStatus.Published or SignalMatchStatus.Ended))
            return null;
        var view = await ViewAsync(match, withTimeline: true, ct);
        if (view is null || viewerUserId is not { } viewer || _access is null) return view;
        return view with { ViewerCanUpdate = await _access.HasCapabilityAsync(viewer, territoryId, MembershipCapabilityType.Curator, ct) };
    }

    /// <summary>Alerta a partir do post do feed (sem depender da lista dos recentes).</summary>
    public async Task<TerritorialAlertView?> GetByPostAsync(Guid territoryId, Guid postId, CancellationToken ct, Guid? viewerUserId = null)
    {
        var match = await _store.GetMatchByPostAsync(postId, ct);
        return match is null ? null : await GetAsync(territoryId, match.Id, ct, viewerUserId);
    }

    /// <summary>
    /// Curadoria acrescenta uma atualização à linha do tempo (o alerta original não é editado); com
    /// <paramref name="resolved"/>, encerra o alerta (sai do feed e do mapa).
    /// </summary>
    public async Task<AlertUpdateStatus> AddUpdateAsync(Guid curatorUserId, Guid territoryId, Guid alertId, string? text, bool resolved, CancellationToken ct)
    {
        var match = await _store.GetMatchAsync(alertId, ct);
        if (match is null || match.TerritoryId != territoryId || match.Status is not (SignalMatchStatus.Published or SignalMatchStatus.Ended))
            return AlertUpdateStatus.NotFound;
        if (_access is null || !await _access.HasCapabilityAsync(curatorUserId, territoryId, MembershipCapabilityType.Curator, ct))
            return AlertUpdateStatus.Forbidden;
        if (match.Status == SignalMatchStatus.Ended) return AlertUpdateStatus.Ended;
        var body = text?.Trim();
        if (string.IsNullOrEmpty(body) || body.Length > MaxUpdateText) return AlertUpdateStatus.Invalid;

        var now = _clock();
        if (resolved && !await EndAsync(match, now, ct)) return AlertUpdateStatus.Ended;
        await _store.AddAlertUpdateAsync(new AlertUpdate(Guid.NewGuid(), match.Id, territoryId,
            resolved ? AlertUpdateKind.Resolved : AlertUpdateKind.Update, body, curatorUserId, now), ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditEntry(resolved ? "intelligence.alert.resolved" : "intelligence.alert.updated", curatorUserId, territoryId, match.Id, now), ct);
        if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        _cache?.InvalidateFeedCache(territoryId);
        return AlertUpdateStatus.Done;
    }

    /// <summary>
    /// Retoma publicações que pararam no meio (decisão gravada, alerta não publicado): publica de novo
    /// (o post não duplica) ou, se a validade já passou, marca como vencido. Devolve quantas retomou.
    /// </summary>
    public async Task<int> ResumeStrandedAsync(TimeSpan olderThan, CancellationToken ct)
    {
        var now = _clock();
        var resumed = 0;
        foreach (var match in await _store.ListMatchesByStatusAsync(new[] { SignalMatchStatus.Approved, SignalMatchStatus.Adjusted }, null, 200, ct))
        {
            if (match.DecidedAtUtc is { } decidedAt && now - decidedAt < olderThan) continue; // pode estar publicando agora
            var signal = await _store.GetSignalAsync(match.SignalId, ct);
            if (signal is null || match.ValidUntilUtc is not { } until || until <= now)
            {
                await _store.TryUpdateMatchAsync(match with { Status = SignalMatchStatus.Expired }, match.Status, ct);
                continue;
            }

            if (await PublishAsync(match, signal, match.DecidedByUserId ?? IntelligenceOptions.SystemUserId, ct) is not null) resumed++;
        }

        return resumed;
    }

    /// <summary>Encerra os alertas vencidos (varredura). Devolve quantos encerrou.</summary>
    public async Task<int> EndExpiredAsync(CancellationToken ct)
    {
        var now = _clock();
        var ended = 0;
        // O filtro de vencidos vem do banco antes do limite: vencidos não ficam atrás dos que ainda valem.
        foreach (var match in await _store.ListMatchesByStatusAsync(new[] { SignalMatchStatus.Published }, now, 500, ct))
        {
            if (match.ValidUntilUtc is { } until && until > now) continue;
            if (!await EndAsync(match, now, ct)) continue;
            await _store.AddAlertUpdateAsync(new AlertUpdate(Guid.NewGuid(), match.Id, match.TerritoryId, AlertUpdateKind.Expired,
                "A validade do alerta terminou.", IntelligenceOptions.SystemUserId, now), ct);
            _cache?.InvalidateFeedCache(match.TerritoryId);
            ended++;
        }

        if (ended > 0 && _unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        return ended;
    }

    private async Task<bool> EndAsync(SignalTerritoryMatch match, DateTime now, CancellationToken ct)
    {
        // Tira o post do feed e do mapa e grava ANTES de marcar o alerta como encerrado: se parar no
        // meio, o alerta continua no ar e a próxima tentativa (ou a varredura) termina o serviço.
        if (match.PublishedPostId is { } postId)
        {
            await _feed.UpdateStatusAsync(postId, PostStatus.Hidden, ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        }

        return await _store.TryUpdateMatchAsync(match with { Status = SignalMatchStatus.Ended }, SignalMatchStatus.Published, ct);
    }

    private async Task<TerritorialAlertView?> ViewAsync(SignalTerritoryMatch m, bool withTimeline, CancellationToken ct)
    {
        var signal = await _store.GetSignalAsync(m.SignalId, ct);
        if (signal is null) return null;
        var timeline = withTimeline ? await _store.ListAlertUpdatesAsync(m.Id, ct) : Array.Empty<AlertUpdate>();
        return new TerritorialAlertView(
            m.Id, m.TerritoryId, m.PublishedPostId,
            m.AdjustedTitle ?? signal.Title,
            m.AdjustedSummary ?? signal.Summary,
            m.AdjustedSeverity ?? signal.Severity,
            signal.Category,
            m.Status == SignalMatchStatus.Published ? "active" : "ended",
            SourceBlock(signal),
            signal.SourceUrl,
            signal.Confidence,
            m.DecidedByUserId == IntelligenceOptions.SystemUserId,
            signal.StartsAtUtc,
            m.ValidUntilUtc,
            m.DecidedAtUtc,
            timeline.Select(u => new AlertTimelineEntryView(u.Kind.ToString(), u.Text, u.CreatedAtUtc)).ToList(),
            Area: signal.Area.IsValid ? new AlertAreaView(signal.Area.West, signal.Area.South, signal.Area.East, signal.Area.North) : null);
    }

    private async Task NotifyAsync(Guid territoryId, Guid alertId, Guid postId, string title, string? summary, DateTime now, CancellationToken ct)
    {
        if (_outbox is null || _memberships is null) return;
        var recipients = await _memberships.ListUserIdsByTerritoryAsync(territoryId, null, ct);
        if (recipients.Count == 0) return;
        // "intelligence.alert" respeita a preferência "alertas" de cada pessoa no despacho.
        var payload = new NotificationDispatchPayload("intelligence.alert", recipients, $"Alerta: {title}",
            summary is null ? null : Truncate(summary, 200),
            new Dictionary<string, string>
            {
                ["territoryId"] = territoryId.ToString(),
                ["alertId"] = alertId.ToString(),
                ["postId"] = postId.ToString(),
            });
        await _outbox.EnqueueAsync(new OutboxMessage(Guid.NewGuid(), "notification.dispatch", JsonSerializer.Serialize(payload, Json), now), ct);
    }

    private static string SeverityLabel(string severity) => severity switch
    {
        "emergency" => "emergência",
        "warning" => "alerta",
        "watch" => "atenção",
        _ => "informativo",
    };

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
