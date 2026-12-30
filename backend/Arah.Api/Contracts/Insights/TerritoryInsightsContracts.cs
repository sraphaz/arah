namespace Arah.Api.Contracts.Insights;

/// <summary>Value nulo: a fonte não respondeu (indisponível). Capped: há pelo menos esse número (a leitura tem limite). Previous: o número no fim do mês passado, só quando é comparável.</summary>
public sealed record InsightIndicatorResponse(string Key, int? Value, bool Capped, int? Previous = null);

/// <summary>Key: economy | community | nature | governance.</summary>
public sealed record InsightDimensionResponse(string Key, IReadOnlyList<InsightIndicatorResponse> Indicators);

/// <summary>Kind: Demand | Project | Alert | Voting.</summary>
public sealed record InsightReferenceResponse(string Kind, Guid Id, string Title);

/// <summary>
/// Rule: similar-needs | need-meets-offer | project-needs-help | project-need-meets-offer | alerts-call-for-care |
/// open-decision | pending-project-approval. Confidence: high | medium. Action: create_group_buy | create_project |
/// answer_demand | contribute_project | connect_offer | join_voting | decide_project. Key: chave estável para dispensar.
/// </summary>
public sealed record TerritoryInsightResponse(
    string Rule,
    string Dimension,
    string Confidence,
    string? Limitation,
    IReadOnlyDictionary<string, string> Facts,
    IReadOnlyList<InsightReferenceResponse> Evidence,
    string Action,
    InsightReferenceResponse? ActionTarget,
    string Key);

public sealed record DismissInsightRequest(string Key);

public sealed record InsightRuleResponse(string Rule, bool Enabled);

public sealed record InsightRulesResponse(IReadOnlyList<InsightRuleResponse> Rules, bool CanEdit);

public sealed record SetInsightRuleRequest(bool Enabled);

public sealed record TerritoryInsightsResponse(
    DateTime GeneratedAtUtc,
    IReadOnlyList<InsightDimensionResponse> Dimensions,
    IReadOnlyList<TerritoryInsightResponse> Insights,
    DateOnly? MeasuringSince = null);
