using System.Globalization;
using System.Text;
using Arah.Application.Interfaces;
using Arah.Application.Services.Projects;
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
public sealed record InsightIndicator(string Key, int? Value, bool Capped);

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
    InsightReference? ActionTarget);

public sealed record TerritoryInsightsView(
    DateTime GeneratedAtUtc,
    IReadOnlyList<InsightDimension> Dimensions,
    IReadOnlyList<TerritoryInsight> Insights);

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
    private const int MaxEvidence = 5;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "para", "com", "sem", "uma", "umas", "uns", "por", "pelo", "pela", "que", "dos", "das", "nos", "nas", "meu", "minha",
        "preciso", "precisa", "procuro", "procura", "quero", "alguem", "alguém", "ofereco", "ofereço", "tenho", "vendo", "faco",
        "faço", "servico", "serviço", "ajuda", "urgente", "favor", "casa", "aqui", "bairro", "demonstracao", "demonstração"
    };

    private readonly AccessEvaluator _access;
    private readonly IDemandRepository _demands;
    private readonly IGroupBuyRepository _groupBuys;
    private readonly IStoreRepository _stores;
    private readonly ITerritoryEventRepository _events;
    private readonly INaturalAssetRepository _naturalAssets;
    private readonly IHealthAlertRepository _alerts;
    private readonly IVotingRepository _votings;
    private readonly TerritoryProjectService _projects;
    private readonly IUserBlockRepository _blocks;
    private readonly Func<DateTime> _clock;

    public TerritoryInsightsService(
        AccessEvaluator access,
        IDemandRepository demands,
        IGroupBuyRepository groupBuys,
        IStoreRepository stores,
        ITerritoryEventRepository events,
        INaturalAssetRepository naturalAssets,
        IHealthAlertRepository alerts,
        IVotingRepository votings,
        TerritoryProjectService projects,
        IUserBlockRepository blocks,
        Func<DateTime>? clock = null)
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
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public async Task<TerritoryInsightsView> GetAsync(Guid? viewerUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        var now = _clock();
        var isResident = viewerUserId is { } v && await _access.IsResidentAsync(v, territoryId, cancellationToken);
        // Pedidos e compras coletivas seguem as regras dos seus módulos: só membros veem, e nunca de quem a pessoa bloqueou.
        var isMember = viewerUserId is { } m && await _access.GetRoleAsync(m, territoryId, cancellationToken) is not null;
        var blocked = viewerUserId is { } b
            ? await TryAsync(async () => (await _blocks.GetBlockedUserIdsAsync(b, cancellationToken)).ToHashSet())
            : new HashSet<Guid>();
        // Sem a lista de bloqueios não dá para respeitar o bloqueio: pedidos e compras ficam indisponíveis.
        var canReadPeople = isMember && blocked is not null;
        var blockedIds = blocked ?? new HashSet<Guid>();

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
        var projects = await TryAsync(() => _projects.ListForInsightsAsync(viewerUserId, territoryId, cancellationToken));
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
                && (x.Visibility == VotingVisibility.AllMembers || (isResident && x.Visibility == VotingVisibility.ResidentsOnly)))
            .GroupBy(x => x.Id).Select(g => g.First())
            .ToList());

        var activeProjects = projects?.Active.Where(p => p.Status == ProjectStatus.Active).ToList();
        // Mais ativos do que a amostra lida: os números tirados da amostra são "ao menos".
        var sampled = projects is not null && projects.ActiveTotal > projects.Active.Count;
        var governance = new List<InsightIndicator> { Count("open_votings", votings?.Count) };
        if (projects?.ProposedTotal is { } proposedTotal)
        {
            governance.Add(new InsightIndicator("proposed_projects", proposedTotal, false));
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
                new InsightIndicator("active_projects", projects?.ActiveTotal, false),
                new InsightIndicator("completed_projects", projects?.CompletedTotal, false),
                new InsightIndicator("open_project_needs",
                    activeProjects?.Sum(p => p.Needs.Count(n => n.Status == ProjectNeedStatus.Open)), sampled),
                Count("upcoming_events", events?.Count)
            }),
            new("nature", new[]
            {
                Count("natural_assets", naturalAssets),
                Count("active_alerts", alerts?.Count),
                new InsightIndicator("care_projects",
                    activeProjects?.Count(p => p.Category is ProjectCategory.Regeneration or ProjectCategory.Care), sampled)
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

        var proposed = projects?.Proposed;
        if (proposed is { Count: > 0 })
        {
            // Só a curadoria recebe projetos propostos (ListForInsightsAsync filtra).
            insights.Add(new TerritoryInsight(
                "pending-project-approval", "governance", "high", null,
                Facts(("count", (projects!.ProposedTotal ?? proposed.Count).ToString(CultureInfo.InvariantCulture))),
                proposed.Take(MaxEvidence).Select(p => new InsightReference("Project", p.Id, p.Title)).ToList(),
                "decide_project",
                new InsightReference("Project", proposed[0].Id, proposed[0].Title)));
        }

        return new TerritoryInsightsView(now, dimensions, insights);
    }

    /// <summary>Palavras que caracterizam um título: minúsculas, sem acento, 4+ letras, sem palavras de enchimento.</summary>
    public static IReadOnlySet<string> Keywords(string title)
    {
        var normalized = title.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return builder.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 4 && !w.All(char.IsDigit))
            .Select(Singular)
            // Depois do singular: "bairros" vira "bairro", que é palavra de enchimento.
            .Where(w => !StopWords.Contains(w))
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Plural simples do português ("mudas" e "muda" contam juntos).</summary>
    private static string Singular(string word) =>
        word.Length > 4 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word;

    private static IEnumerable<TerritoryInsight> SimilarNeeds(IReadOnlyList<Demand> demands)
    {
        var needs = demands.Where(d => d.Direction == DemandDirection.Need).ToList();
        return needs
            .SelectMany(d => Keywords(d.Title).Select(k => (Keyword: k, Demand: d)))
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
        var offers = demands.Where(d => d.Direction == DemandDirection.Offer).Select(d => (Offer: d, Keywords: Keywords(d.Title))).ToList();
        var used = new HashSet<Guid>();
        foreach (var need in demands.Where(d => d.Direction == DemandDirection.Need).OrderByDescending(d => d.CreatedAtUtc))
        {
            if (used.Count / 2 >= MaxInsightsPerRule) yield break;
            var keywords = Keywords(need.Title);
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

    private static IEnumerable<TerritoryInsight> ProjectsNeedingHelp(IReadOnlyList<TerritoryProject> activeProjects) =>
        activeProjects
            .Select(p => (Project: p, Open: p.Needs.Where(n => n.Status == ProjectNeedStatus.Open).ToList()))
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

    private static InsightIndicator Count(string key, int? value) =>
        new(key, value, value is >= SourceLimit);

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
