using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.Events;
using Arah.Domain.Governance;
using Arah.Domain.Health;
using Arah.Domain.Projects;
using Arah.Modules.Assets.Application.Interfaces;
using Arah.Modules.Assets.Domain;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services.Insights;

/// <summary>Um número da visão. <see cref="Value"/> nulo: a fonte não respondeu (indisponível, nunca zero inventado).</summary>
/// <param name="Previous">O número no fim do mês passado, quando dá para comparar com o que a pessoa vê.</param>
public sealed record InsightIndicator(string Key, int? Value, bool Capped, int? Previous = null);

public sealed record InsightDimension(string Key, IReadOnlyList<InsightIndicator> Indicators);

/// <summary>Referência a uma entidade de origem (fonte de verdade continua no módulo dela).</summary>
public sealed record InsightReference(string Kind, Guid Id, string Title);

/// <summary>
/// Insight determinístico: <see cref="Rule"/> diz qual regra pública disparou (catálogo na FASE64); o app escreve o
/// texto a partir da regra e dos <see cref="Facts"/>. Confiança: <c>high</c> (contagem direta) ou <c>medium</c>
/// (depende de texto parecido ou de agrupamento aproximado), com a limitação nomeada.
/// </summary>
public sealed record TerritoryInsight(
    string Rule,
    string Dimension,
    string Confidence,
    string? Limitation,
    IReadOnlyDictionary<string, string> Facts,
    IReadOnlyList<InsightReference> Evidence,
    string Action,
    InsightReference? ActionTarget,
    string Key = "");

/// <summary>Uma regra do catálogo e se está ligada no território.</summary>
public sealed record InsightRuleState(string Rule, bool Enabled);

public sealed record TerritoryInsightsView(
    DateTime GeneratedAtUtc,
    IReadOnlyList<InsightDimension> Dimensions,
    IReadOnlyList<TerritoryInsight> Insights,
    DateOnly? MeasuringSince = null);

/// <summary>
/// Insights do Território (FASE64, ADR-026): read model calculado na hora sobre os módulos existentes, sem copiar
/// dados. Cada fonte que falha vira indicador indisponível; dado de outro território nunca entra; pedido, projeto
/// e votação "só moradores" ficam fora para quem não mora; pedidos e compras coletivas só para membros e nunca de
/// quem a pessoa bloqueou (as regras dos módulos de origem). Nenhuma regra age: só sugere.
/// </summary>
public sealed class TerritoryInsightsService
{
    /// <summary>Quantas linhas cada fonte lê. Acima disso o número vem marcado como "ou mais".</summary>
    public const int SourceLimit = 200;

    /// <summary>Pedidos abertos com a mesma palavra principal que sugerem compra coletiva ou projeto.</summary>
    public const int SimilarNeedsThreshold = 3;

    /// <summary>Alertas confirmados que sugerem um projeto de cuidado.</summary>
    public const int AlertsThreshold = 2;

    private const int MaxInsightsPerRule = 3;

    /// <summary>Catálogo público das regras (FASE64 e Onda 3). A curadoria pode desligar qualquer uma no território.</summary>
    public static readonly IReadOnlyList<string> Rules = new[]
    {
        "similar-needs", "need-meets-offer", "project-needs-help", "project-need-meets-offer",
        "alerts-call-for-care", "open-decision"
    };

    /// <summary>Quantos projetos abertos têm as necessidades lidas (o resto entra só nas contagens).</summary>
    public const int ProjectSample = 50;
    private const int MaxEvidence = 5;

    private readonly AccessEvaluator _access;
    private readonly IDemandRepository _demands;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IStoreRepository _stores;
    private readonly ITerritoryEventRepository _events;
    private readonly INaturalAssetRepository _naturalAssets;
    private readonly IHealthAlertRepository _alerts;
    private readonly IVotingRepository _votings;
    private readonly IProjectRepository _projects;
    private readonly IUserBlockRepository _blocks;
    private readonly IInsightPreferenceStore? _preferences;
    private readonly Func<DateTime> _clock;
    private readonly ITerritoryInsightSnapshotStore? _snapshots;

    public TerritoryInsightsService(
        AccessEvaluator access,
        IDemandRepository demands,
        IGroupBuyRepository groupBuys,
        IStoreRepository stores,
        ITerritoryEventRepository events,
        INaturalAssetRepository naturalAssets,
        IHealthAlertRepository alerts,
        IVotingRepository votings,
        IProjectRepository projects,
        IUserBlockRepository blocks,
        IInsightPreferenceStore? preferences = null,
        Func<DateTime>? clock = null,
        ITerritoryInsightSnapshotStore? snapshots = null)
    {
        _access = access;
        _demands = demands;
        _groupBuys = groupBuys;
        _stores = stores;
        _events = events;
        _naturalAssets = naturalAssets;
        _alerts = alerts;
        _votings = votings;
        _projects = projects;
        _blocks = blocks;
        _preferences = preferences;
        _clock = clock ?? (() => DateTime.UtcNow);
        _snapshots = snapshots;
    }

    public async Task<TerritoryInsightsView> GetAsync(Guid? viewerUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        var isResident = viewerUserId is { } v && await _access.IsResidentAsync(v, territoryId, cancellationToken);
        // Pedidos e compras coletivas seguem as regras dos seus módulos: só membros veem, e nunca de quem a pessoa bloqueou.
        var role = viewerUserId is { } m ? await _access.GetRoleAsync(m, territoryId, cancellationToken) : null;
        var isMember = role is not null;
        // Mesmas regras de quem vota (VotingService.CanVoteAsync): "só moradores" pelo papel; "só curadoria" pela capacidade.
        var votesAsResident = role == Arah.Domain.Membership.MembershipRole.Resident;
        var votesAsCurator = viewerUserId is { } c && isMember
            && await _access.HasCapabilityAsync(c, territoryId, Arah.Domain.Membership.MembershipCapabilityType.Curator, cancellationToken);
        var blocked = viewerUserId is { } b
            ? await TryAsync(async () => (await _blocks.GetBlockedUserIdsAsync(b, cancellationToken)).ToHashSet())
            : new HashSet<Guid>();
        // Sem a lista de bloqueios não dá para respeitar o bloqueio: pedidos e compras ficam indisponíveis.
        var reader = new Reader(viewerUserId, isResident, isMember, votesAsResident, votesAsCurator,
            isMember && blocked is not null, blocked ?? new HashSet<Guid>());
        var view = await ReadAsync(reader, territoryId, cancellationToken);
        return await CompareAsync(view, reader, territoryId, cancellationToken);
    }

    /// <summary>Quem está olhando e o que as regras dos módulos deixam essa pessoa ver.</summary>
    private sealed record Reader(
        Guid? UserId, bool IsResident, bool IsMember, bool VotesAsResident, bool VotesAsCurator, bool CanReadPeople, HashSet<Guid> BlockedIds);

    /// <summary>Um morador qualquer, sem bloqueios: a régua do retrato mensal.</summary>
    private static readonly Reader AnyResident = new(null, true, true, true, false, true, new HashSet<Guid>());

    /// <summary>
    /// Guarda os números de hoje no retrato do mês (FASE67). Roda todo dia e troca o valor do mês corrente: no fim do
    /// mês fica o último. Só contagens do território, sem nada de pessoas. Fonte que falhou ou número com limite de
    /// leitura não entra, para não virar comparação errada.
    /// </summary>
    public async Task RecordSnapshotAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        if (_snapshots is null) return;
        var view = await ReadAsync(AnyResident, territoryId, cancellationToken);
        var values = view.Dimensions.SelectMany(d => d.Indicators)
            .Where(i => i.Value is not null && !i.Capped)
            .ToDictionary(i => i.Key, i => i.Value!.Value, StringComparer.Ordinal);
        if (values.Count > 0)
            await _snapshots.SaveAsync(territoryId, MonthOf(view.GeneratedAtUtc), values, cancellationToken);
    }

    private static DateOnly MonthOf(DateTime utc) => new(utc.Year, utc.Month, 1);

    /// <summary>
    /// Põe ao lado de cada número o do mês passado. Só para morador sem bloqueios, que vê o mesmo que o retrato mede;
    /// para os demais a diferença diria sobre a permissão, não sobre o território.
    /// </summary>
    private async Task<TerritoryInsightsView> CompareAsync(
        TerritoryInsightsView view, Reader reader, Guid territoryId, CancellationToken cancellationToken)
    {
        if (_snapshots is not { } snapshots) return view;
        var history = await TryAsync(() => snapshots.GetAsync(territoryId, MonthOf(view.GeneratedAtUtc).AddMonths(-1), cancellationToken));
        if (history is null) return view;
        if (!reader.IsResident || reader.BlockedIds.Count > 0 || history.Values.Count == 0)
            return view with { MeasuringSince = history.Since };

        InsightIndicator Compare(InsightIndicator i) =>
            // A curadoria vê votações que o retrato não conta.
            i.Value is null || i.Capped || (reader.VotesAsCurator && i.Key == "open_votings") || !history.Values.TryGetValue(i.Key, out var before)
                ? i
                : i with { Previous = before };

        return view with
        {
            MeasuringSince = history.Since,
            Dimensions = view.Dimensions.Select(d => d with { Indicators = d.Indicators.Select(Compare).ToList() }).ToList()
        };
    }

    private async Task<TerritoryInsightsView> ReadAsync(Reader reader, Guid territoryId, CancellationToken cancellationToken)
    {
        var now = _clock();
        var (viewerUserId, isResident, isMember, votesAsResident, votesAsCurator, canReadPeople, blockedIds) = reader;

        // A leitura de cada fonte tem limite: se alguma página veio cheia, os números tirados dela são "ao menos".
        var demandsCapped = false;
        var demands = !canReadPeople ? null : await TryAsync(async () =>
        {
            var needsAndOffers = await _demands.ListByTerritoryAsync(territoryId, new[] { DemandStatus.Active }, 0, SourceLimit, cancellationToken);
            var trades = await _demands.ListByTerritoryAsync(territoryId, new[] { DemandStatus.Active }, 0, SourceLimit, cancellationToken,
                direction: DemandDirection.Trade);
            demandsCapped = needsAndOffers.Count >= SourceLimit || trades.Count >= SourceLimit;
            return needsAndOffers.Concat(trades)
                .Where(d => d.TerritoryId == territoryId
                    && (d.CreatedByUserId == viewerUserId
                        || ((isResident || d.Visibility == DemandVisibility.Public) && !blockedIds.Contains(d.CreatedByUserId))))
                .GroupBy(d => d.Id).Select(g => g.First())
                .ToList();
        });
        var groupBuysCapped = false;
        var groupBuys = !canReadPeople ? null : await TryAsync(async () =>
        {
            var open = await _groupBuys.ListOpenByTerritoryAsync(territoryId, blockedIds.ToList(), 0, SourceLimit, cancellationToken);
            groupBuysCapped = open.Count >= SourceLimit;
            return open.Where(g => g.TerritoryId == territoryId && g.IsJoinable(now)).ToList();
        });
        var stores = await TryAsync(async () =>
            (await _stores.ListByTerritoryAsync(territoryId, cancellationToken))
            .Where(s => s.TerritoryId == territoryId && s.Status == StoreStatus.Active).ToList());
        var events = await TryAsync(async () =>
            (await _events.ListByTerritoryAsync(territoryId, now, now.AddDays(30), EventStatus.Scheduled, cancellationToken))
            .Where(e => e.TerritoryId == territoryId).ToList());
        // Projetos seguem a regra do módulo: só quem é do território vê.
        var projects = !isMember ? null : await TryAsync(() => ReadProjectsAsync(territoryId, cancellationToken));
        var naturalAssets = await TryAsync(() =>
            _naturalAssets.CountAsync(territoryId, NaturalAssetStatus.Published, null, cancellationToken));
        var alerts = await TryAsync(async () =>
            (await _alerts.ListByTerritoryAsync(territoryId, cancellationToken))
            .Where(a => a.TerritoryId == territoryId && a.Status == HealthAlertStatus.Validated).ToList());
        // Votações como o módulo de origem mostra: só para quem é membro (com conta), abertas ou com o início já chegado,
        // e nunca depois do prazo (lá não se vota mais).
        var votings = !isMember ? null : await TryAsync(async () =>
            (await _votings.ListByTerritoryAsync(territoryId, VotingStatus.Open, null, cancellationToken))
            .Concat((await _votings.ListByTerritoryAsync(territoryId, VotingStatus.Draft, null, cancellationToken))
                .Where(x => x.StartsAtUtc is { } starts && starts <= now))
            .Where(x => x.TerritoryId == territoryId
                && (x.EndsAtUtc is null || x.EndsAtUtc > now)
                && (x.Visibility == VotingVisibility.AllMembers
                    || (votesAsResident && x.Visibility == VotingVisibility.ResidentsOnly)
                    || (votesAsCurator && x.Visibility == VotingVisibility.CuratorsOnly)))
            .GroupBy(x => x.Id).Select(g => g.First())
            .ToList());

        var activeProjects = projects?.Active;
        // Mais abertos do que a amostra lida: os números tirados da amostra são "ao menos".
        var sampled = projects?.Sampled ?? false;
        var governance = new List<InsightIndicator> { Count("open_votings", votings?.Count) };
        if (isMember)
        {
            // Projetos em formação: esperando gente para começar. Fonte que falhou aparece como indisponível.
            governance.Add(new InsightIndicator("proposed_projects", projects?.FormingTotal, projects?.Capped ?? false));
        }

        var dimensions = new List<InsightDimension>
        {
            new("economy", new[]
            {
                new InsightIndicator("open_needs", demands?.Count(d => d.Direction == DemandDirection.Need), demandsCapped),
                new InsightIndicator("open_offers", demands?.Count(d => d.Direction == DemandDirection.Offer), demandsCapped),
                new InsightIndicator("open_trades", demands?.Count(d => d.Direction == DemandDirection.Trade), demandsCapped),
                new InsightIndicator("open_group_buys", groupBuys?.Count, groupBuysCapped),
                Count("active_stores", stores?.Count)
            }),
            new("community", new[]
            {
                new InsightIndicator("active_projects", projects?.ActiveTotal, projects?.Capped ?? false),
                new InsightIndicator("completed_projects", projects?.CompletedTotal, projects?.Capped ?? false),
                new InsightIndicator("open_project_needs", activeProjects?.Sum(p => p.OpenNeeds.Count), sampled),
                Count("upcoming_events", events?.Count)
            }),
            new("nature", new[]
            {
                Count("natural_assets", naturalAssets),
                Count("active_alerts", alerts?.Count),
                new InsightIndicator("care_projects",
                    activeProjects?.Count(p => p.Project.Area is ProjectArea.Regeneration or ProjectArea.Care), sampled)
            }),
            new("governance", governance)
        };

        var insights = new List<TerritoryInsight>();
        if (demands is not null)
        {
            insights.AddRange(SimilarNeeds(demands));
            insights.AddRange(NeedMeetsOffer(demands));
        }

        if (activeProjects is not null)
        {
            insights.AddRange(ProjectsNeedingHelp(activeProjects));
            if (demands is not null)
            {
                insights.AddRange(ProjectNeedMeetsOffer(activeProjects, demands));
            }
        }

        if (alerts is { Count: >= AlertsThreshold })
        {
            insights.Add(new TerritoryInsight(
                "alerts-call-for-care", "nature", "medium", "alerts_not_grouped_by_place",
                Facts(("count", alerts.Count.ToString(CultureInfo.InvariantCulture))),
                alerts.OrderByDescending(a => a.CreatedAtUtc).Take(MaxEvidence).Select(a => new InsightReference("Alert", a.Id, a.Title)).ToList(),
                "create_project",
                null));
        }

        if (votings is { Count: > 0 })
        {
            insights.Add(new TerritoryInsight(
                "open-decision", "governance", "high", null,
                Facts(("count", votings.Count.ToString(CultureInfo.InvariantCulture))),
                votings.Take(MaxEvidence).Select(x => new InsightReference("Voting", x.Id, x.Title)).ToList(),
                "join_voting",
                null));
        }

        // Cada sugestão tem uma chave estável (regra + evidências): a pessoa dispensa e ela não volta; a curadoria
        // desliga a regra e ela some para todo o território.
        var keyed = insights.Select(i => i with { Key = KeyOf(i) }).ToList();
        if (_preferences is { } preferences)
        {
            var disabled = await TryAsync(() => preferences.ListDisabledRulesAsync(territoryId, cancellationToken));
            var dismissed = viewerUserId is { } who
                ? await TryAsync(() => preferences.ListDismissedAsync(who, territoryId, cancellationToken))
                : new HashSet<string>();
            // Sem saber o que foi desligado ou dispensado, não mostra sugestões (melhor nenhuma que uma que a pessoa já tirou).
            keyed = disabled is null || dismissed is null
                ? new List<TerritoryInsight>()
                : keyed.Where(i => !disabled.Contains(i.Rule) && !dismissed.Contains(i.Key)).ToList();
        }

        return new TerritoryInsightsView(now, dimensions, keyed);
    }

    /// <summary>A pessoa dispensa uma sugestão (não volta para ela). Falso se a chave não tem o formato de uma sugestão.</summary>
    public async Task<bool> DismissAsync(Guid userId, Guid territoryId, string key, CancellationToken cancellationToken)
    {
        if (_preferences is null || string.IsNullOrWhiteSpace(key) || key.Length > 120 || !Rules.Any(r => key.StartsWith(r + ":", StringComparison.Ordinal)))
        {
            return false;
        }

        await _preferences.DismissAsync(userId, territoryId, key, _clock(), cancellationToken);
        return true;
    }

    /// <summary>O catálogo com o que está ligado no território e se quem pede pode mudar (curadoria eleita ou administração).</summary>
    public async Task<(IReadOnlyList<InsightRuleState> Rules, bool CanEdit)> GetRulesAsync(
        Guid? viewerUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        var disabled = _preferences is null ? new HashSet<string>() : await _preferences.ListDisabledRulesAsync(territoryId, cancellationToken);
        var canEdit = _preferences is not null && viewerUserId is { } v
            && await _access.HasFullCapabilityAsync(v, territoryId, Arah.Domain.Membership.MembershipCapabilityType.Curator, cancellationToken);
        return (Rules.Select(r => new InsightRuleState(r, !disabled.Contains(r))).ToList(), canEdit);
    }

    /// <summary>Curadoria eleita (ou administração) liga ou desliga uma regra no território. Nulo: regra desconhecida.</summary>
    public async Task<bool?> SetRuleAsync(Guid userId, Guid territoryId, string rule, bool enabled, CancellationToken cancellationToken)
    {
        if (!Rules.Contains(rule))
        {
            return null;
        }

        if (_preferences is null
            || !await _access.HasFullCapabilityAsync(userId, territoryId, Arah.Domain.Membership.MembershipCapabilityType.Curator, cancellationToken))
        {
            return false;
        }

        await _preferences.SetRuleEnabledAsync(territoryId, rule, enabled, userId, _clock(), cancellationToken);
        return true;
    }

    /// <summary>Chave estável da sugestão: regra e as evidências que a sustentam (mudou a evidência, é outra sugestão).</summary>
    public static string KeyOf(TerritoryInsight insight)
    {
        var ids = string.Join(",", insight.Evidence.Select(e => e.Id.ToString("N")).OrderBy(x => x, StringComparer.Ordinal));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ids)))[..16].ToLowerInvariant();
        return $"{insight.Rule}:{hash}";
    }

    private static IEnumerable<TerritoryInsight> SimilarNeeds(IReadOnlyList<Demand> demands)
    {
        var needs = demands.Where(d => d.Direction == DemandDirection.Need).ToList();
        return needs
            .SelectMany(d => TitleKeywords.Of(d.Title).Select(k => (Keyword: k, Demand: d)))
            .GroupBy(x => x.Keyword)
            .Select(g => (Keyword: g.Key, Demands: g.Select(x => x.Demand).DistinctBy(d => d.Id).ToList()))
            // Pedidos de pessoas diferentes: uma pessoa pedindo três vezes não é padrão do território.
            .Where(x => x.Demands.Select(d => d.CreatedByUserId).Distinct().Count() >= SimilarNeedsThreshold)
            .OrderByDescending(x => x.Demands.Count)
            .ThenBy(x => x.Keyword, StringComparer.Ordinal)
            .Take(MaxInsightsPerRule)
            .Select(x => new TerritoryInsight(
                "similar-needs", "economy", "medium", "text_similarity",
                Facts(("keyword", x.Keyword), ("count", x.Demands.Count.ToString(CultureInfo.InvariantCulture))),
                x.Demands.Take(MaxEvidence).Select(d => new InsightReference("Demand", d.Id, d.Title)).ToList(),
                x.Demands.All(d => d.Kind == DemandKind.Item) ? "create_group_buy" : "create_project",
                null));
    }

    private static IEnumerable<TerritoryInsight> NeedMeetsOffer(IReadOnlyList<Demand> demands)
    {
        var offers = demands.Where(d => d.Direction == DemandDirection.Offer).Select(d => (Offer: d, Keywords: TitleKeywords.Of(d.Title))).ToList();
        var used = new HashSet<Guid>();
        foreach (var need in demands.Where(d => d.Direction == DemandDirection.Need).OrderByDescending(d => d.CreatedAtUtc))
        {
            if (used.Count / 2 >= MaxInsightsPerRule) yield break;
            var keywords = TitleKeywords.Of(need.Title);
            var match = offers.FirstOrDefault(o =>
                o.Offer.CreatedByUserId != need.CreatedByUserId && !used.Contains(o.Offer.Id) && o.Keywords.Overlaps(keywords));
            if (match.Offer is null) continue;
            used.Add(need.Id);
            used.Add(match.Offer.Id);
            var keyword = match.Keywords.Intersect(keywords).OrderBy(k => k, StringComparer.Ordinal).First();
            yield return new TerritoryInsight(
                "need-meets-offer", "economy", "medium", "text_similarity",
                Facts(("keyword", keyword)),
                new[] { new InsightReference("Demand", need.Id, need.Title), new InsightReference("Demand", match.Offer.Id, match.Offer.Title) },
                "answer_demand",
                new InsightReference("Demand", need.Id, need.Title));
        }
    }

    /// <summary>Projeto aberto com as necessidades que ainda não estão cobertas pelos compromissos.</summary>
    private sealed record ProjectSnapshot(Project Project, IReadOnlyList<ProjectNeed> OpenNeeds);

    private sealed record ProjectsRead(
        IReadOnlyList<ProjectSnapshot> Active, int ActiveTotal, int CompletedTotal, int FormingTotal, bool Sampled, bool Capped);

    /// <summary>
    /// Lê os projetos do território (até <see cref="SourceLimit"/>) e, para os abertos mais recentes
    /// (até <see cref="ProjectSample"/>), as necessidades e quanto já foi oferecido.
    /// </summary>
    private async Task<ProjectsRead> ReadProjectsAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var all = (await _projects.ListByTerritoryAsync(territoryId, 0, SourceLimit, cancellationToken))
            .Where(p => p.TerritoryId == territoryId && !p.HiddenByModeration)
            .ToList();
        var open = all.Where(p => p.IsOpen).ToList();
        var snapshots = new List<ProjectSnapshot>();
        foreach (var project in open.Take(ProjectSample))
        {
            var needs = await _projects.ListNeedsAsync(project.Id, cancellationToken);
            var commitments = await _projects.ListCommitmentsAsync(project.Id, cancellationToken);
            var committed = commitments.Where(c => c.Counts).GroupBy(c => c.NeedId).ToDictionary(g => g.Key, g => g.Sum(c => c.Quantity));
            snapshots.Add(new ProjectSnapshot(
                project,
                needs.Where(n => n.Requested > committed.GetValueOrDefault(n.Id)).OrderBy(n => n.Order).ToList()));
        }

        return new ProjectsRead(
            snapshots,
            open.Count,
            all.Count(p => p.Status == ProjectStatus.Completed),
            all.Count(p => p.Status == ProjectStatus.Forming),
            // Amostra menor que os abertos, ou página da fonte cheia (abertos antigos podem ter ficado de fora).
            open.Count > snapshots.Count || all.Count >= SourceLimit,
            all.Count >= SourceLimit);
    }

    private static IEnumerable<TerritoryInsight> ProjectsNeedingHelp(IReadOnlyList<ProjectSnapshot> activeProjects) =>
        activeProjects
            .Select(p => (Project: p.Project, Open: p.OpenNeeds))
            .Where(x => x.Open.Count > 0)
            .OrderByDescending(x => x.Open.Count)
            .ThenByDescending(x => x.Project.UpdatedAtUtc)
            .Take(MaxInsightsPerRule)
            .Select(x => new TerritoryInsight(
                "project-needs-help", "community", "high", null,
                Facts(("project", x.Project.Title), ("count", x.Open.Count.ToString(CultureInfo.InvariantCulture)),
                    ("needs", string.Join(", ", x.Open.Take(3).Select(n => n.Title)))),
                new[] { new InsightReference("Project", x.Project.Id, x.Project.Title) },
                "contribute_project",
                new InsightReference("Project", x.Project.Id, x.Project.Title)));

    /// <summary>
    /// Onda 3 — oportunidade de cooperação: uma necessidade em aberto de um projeto combina com algo que alguém do território
    /// oferece. Sugere ao projeto ligar a oferta (e a quem oferece, contribuir). Ofertas já ligadas ao projeto não contam.
    /// </summary>
    private static IEnumerable<TerritoryInsight> ProjectNeedMeetsOffer(IReadOnlyList<ProjectSnapshot> activeProjects, IReadOnlyList<Demand> demands)
    {
        var offers = demands.Where(d => d.Direction == DemandDirection.Offer).Select(d => (Offer: d, Keywords: TitleKeywords.Of(d.Title))).ToList();
        if (offers.Count == 0) yield break;
        var found = 0;
        foreach (var snapshot in activeProjects.OrderByDescending(p => p.Project.UpdatedAtUtc))
        {
            var project = snapshot.Project;
            foreach (var need in snapshot.OpenNeeds)
            {
                var keywords = TitleKeywords.Of(need.Title);
                var match = offers.FirstOrDefault(o => o.Offer.CreatedByUserId != project.CreatedByUserId && o.Keywords.Overlaps(keywords));
                if (match.Offer is null) continue;
                yield return new TerritoryInsight(
                    "project-need-meets-offer", "community", "medium", "text_similarity",
                    Facts(("project", project.Title), ("need", need.Title), ("offer", match.Offer.Title)),
                    new[] { new InsightReference("Project", project.Id, project.Title), new InsightReference("Demand", match.Offer.Id, match.Offer.Title) },
                    "connect_offer",
                    new InsightReference("Project", project.Id, project.Title));
                if (++found >= MaxInsightsPerRule) yield break;
                break;
            }
        }
    }

    /// <summary>Contagem exata (fonte lida inteira ou contada no banco): nunca marcada como "ou mais".</summary>
    private static InsightIndicator Count(string key, int? value) =>
        new(key, value, false);

    private static IReadOnlyDictionary<string, string> Facts(params (string Key, string Value)[] facts) =>
        facts.ToDictionary(f => f.Key, f => f.Value);

    /// <summary>Fonte que falha vira "indisponível" (nulo), sem derrubar a visão inteira.</summary>
    private static async Task<T?> TryAsync<T>(Func<Task<T>> read) where T : class
    {
        try
        {
            return await read();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<int?> TryAsync(Func<Task<int>> read)
    {
        try
        {
            return await read();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }
}
