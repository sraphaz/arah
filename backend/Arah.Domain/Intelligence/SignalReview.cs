namespace Arah.Domain.Intelligence;

/// <summary>Uma parcela da nota de relevância (rótulo e pontos), para a curadoria ver de onde veio a nota.</summary>
public sealed record ScorePart(string Label, int Points);

/// <summary>Validade do sinal no momento da decisão.</summary>
public enum SignalFreshness
{
    Fresh,
    /// <summary>Sem validade informada e antigo demais para ainda valer.</summary>
    Stale,
    /// <summary>Validade informada já passou.</summary>
    Expired,
}

/// <summary>Situação do sinal para um território.</summary>
public enum SignalMatchStatus
{
    /// <summary>Correlacionado, abaixo do corte da política: guardado, sem item na fila.</summary>
    BelowThreshold,
    /// <summary>Na fila da curadoria (WorkItem SignalReview aberto).</summary>
    InReview,
    Approved,
    Adjusted,
    Rejected,
    /// <summary>Venceu antes de alguém decidir; saiu da fila.</summary>
    Expired,
    /// <summary>Publicado no território (TI-3).</summary>
    Published,
    /// <summary>Publicado e já encerrado (venceu ou a curadoria resolveu): saiu do feed e do mapa.</summary>
    Ended,
}

/// <summary>Tipo de registro na linha do tempo do alerta (só acrescenta, nunca edita).</summary>
public enum AlertUpdateKind
{
    Published,
    Update,
    Resolved,
    Expired,
}

/// <summary>Um registro na linha do tempo do alerta publicado.</summary>
public sealed record AlertUpdate(Guid Id, Guid MatchId, Guid TerritoryId, AlertUpdateKind Kind, string Text, Guid AuthorUserId, DateTime CreatedAtUtc);

/// <summary>Decisão da curadoria sobre um sinal.</summary>
public enum SignalReviewOutcome
{
    Approve,
    Adjust,
    Reject,
}

/// <summary>Ajustes da curadoria; <c>ValidUntilUtc</c> informa até quando vale um sinal que veio sem validade.</summary>
public sealed record SignalAdjustment(string? Title, string? Summary, string? Severity, DateTime? ValidUntilUtc = null);

/// <summary>Regras do sinal para um território (correlação, nota e revisão), sem depender de banco.</summary>
public static class SignalReviewRules
{
    public const int ScoringVersion = 1;
    public const int MaxJustification = 2000;

    private static readonly HashSet<string> Severities = new(StringComparer.OrdinalIgnoreCase) { "info", "watch", "warning", "emergency" };

    /// <summary>Validade: vencido se passou do fim; sem fim, velho demais depois de <paramref name="staleAfter"/>.</summary>
    public static SignalFreshness Freshness(ExternalSignal signal, DateTime nowUtc, TimeSpan staleAfter)
    {
        if (signal.ExpiresAtUtc is { } expires) return expires <= nowUtc ? SignalFreshness.Expired : SignalFreshness.Fresh;
        var reference = signal.StartsAtUtc ?? signal.PublishedAtUtc ?? signal.ReceivedAtUtc;
        return nowUtc - reference > staleAfter ? SignalFreshness.Stale : SignalFreshness.Fresh;
    }

    /// <summary>Área de um território: o retângulo da fronteira ou, sem fronteira, o raio (padrão 10 km) em volta do centro.</summary>
    public static GeoBoundingBox TerritoryArea(double latitude, double longitude, IReadOnlyList<(double Latitude, double Longitude)>? boundary, double? radiusKm)
    {
        if (boundary is { Count: >= 3 })
            return new GeoBoundingBox(boundary.Min(p => p.Longitude), boundary.Min(p => p.Latitude), boundary.Max(p => p.Longitude), boundary.Max(p => p.Latitude));
        var km = radiusKm is > 0 ? radiusKm.Value : 10;
        var dLat = km / 111.0;
        var dLon = km / (111.0 * Math.Max(0.1, Math.Cos(latitude * Math.PI / 180)));
        return new GeoBoundingBox(longitude - dLon, latitude - dLat, longitude + dLon, latitude + dLat);
    }

    /// <summary>Quanto da área do território a área do sinal cobre (0 a 1); null se não se tocam.</summary>
    public static double? Coverage(GeoBoundingBox signal, GeoBoundingBox territory)
    {
        var w = Math.Max(signal.West, territory.West);
        var e = Math.Min(signal.East, territory.East);
        var s = Math.Max(signal.South, territory.South);
        var n = Math.Min(signal.North, territory.North);
        if (w > e || s > n) return null;
        var area = (territory.East - territory.West) * (territory.North - territory.South);
        return area <= 0 ? 1 : Math.Clamp((e - w) * (n - s) / area, 0, 1);
    }

    /// <summary>
    /// Nota determinística (0 a 100) em parcelas: gravidade (até 60), confiança da fonte (até 20) e
    /// quanto do território a área cobre (até 20; um ponto dentro do território vale 10).
    /// </summary>
    public static IReadOnlyList<ScorePart> Score(ExternalSignal signal, double coverage)
    {
        var severity = signal.Severity switch { "emergency" => 60, "warning" => 50, "watch" => 30, _ => 10 };
        var confidence = signal.Confidence is { } c ? (int)Math.Round(c * 20) : 10;
        var isPoint = signal.Area.West == signal.Area.East && signal.Area.South == signal.Area.North;
        var area = isPoint ? 10 : Math.Max(5, (int)Math.Round(coverage * 20));
        return new[]
        {
            new ScorePart("gravidade", severity),
            new ScorePart("confiança da fonte", confidence),
            new ScorePart("área no território", area),
        };
    }

    public static int Total(IEnumerable<ScorePart> parts) => Math.Clamp(parts.Sum(p => p.Points), 0, 100);

    /// <summary>
    /// Confere uma decisão. Devolve null se pode, ou o motivo. Ajustar e recusar exigem justificativa;
    /// aprovar e ajustar não valem para sinal vencido ou velho demais; publicar exige validade (do sinal ou
    /// informada no ajuste).
    /// </summary>
    public static string? Validate(
        SignalReviewOutcome outcome, string? justification, SignalAdjustment? adjustment, SignalFreshness freshness,
        bool hasValidity = true, DateTime nowUtc = default)
    {
        var why = justification?.Trim();
        if (outcome is SignalReviewOutcome.Reject or SignalReviewOutcome.Adjust && string.IsNullOrEmpty(why))
            return "justificativa obrigatória para ajustar ou recusar";
        if (why is { Length: > MaxJustification })
            return "justificativa longa demais";
        if (outcome is SignalReviewOutcome.Approve or SignalReviewOutcome.Adjust && freshness != SignalFreshness.Fresh)
            return freshness == SignalFreshness.Expired ? "sinal vencido não pode ser aprovado" : "sinal antigo demais não pode ser aprovado";
        if (outcome == SignalReviewOutcome.Approve && !hasValidity)
            return "sinal sem validade: ajuste informando até quando vale";
        if (adjustment?.ValidUntilUtc is { } until && outcome == SignalReviewOutcome.Adjust && until <= nowUtc)
            return "a validade informada já passou";
        if (outcome == SignalReviewOutcome.Adjust)
        {
            if (adjustment is null || (string.IsNullOrWhiteSpace(adjustment.Title) && string.IsNullOrWhiteSpace(adjustment.Summary)
                    && string.IsNullOrWhiteSpace(adjustment.Severity) && adjustment.ValidUntilUtc is null))
                return "ajuste sem mudança";
            if (!hasValidity && adjustment.ValidUntilUtc is null)
                return "sinal sem validade: informe até quando vale";
            if (adjustment.Title is { Length: > 200 }) return "título longo demais";
            if (adjustment.Summary is { Length: > 1000 }) return "resumo longo demais";
            if (adjustment.Severity is { } sev && !string.IsNullOrWhiteSpace(sev) && !Severities.Contains(sev.Trim()))
                return "gravidade inválida";
        }

        return null;
    }
}

/// <summary>
/// O sinal correlacionado a um território: nota em parcelas, situação e a decisão da curadoria (com o
/// retrato da política usada). Decidido uma vez só.
/// </summary>
public sealed record SignalTerritoryMatch(
    Guid Id,
    Guid SignalId,
    Guid TerritoryId,
    int Score,
    IReadOnlyList<ScorePart> ScoreParts,
    SignalMatchStatus Status,
    Guid? WorkItemId,
    DateTime CreatedAtUtc,
    Guid? DecidedByUserId = null,
    DateTime? DecidedAtUtc = null,
    string? Justification = null,
    string? AdjustedTitle = null,
    string? AdjustedSummary = null,
    string? AdjustedSeverity = null,
    string? PolicySnapshotJson = null,
    DateTime? SlaAlertedAtUtc = null,
    Guid? PublishedPostId = null,
    DateTime? ValidUntilUtc = null)
{
    public bool IsDecided => Status is SignalMatchStatus.Approved or SignalMatchStatus.Adjusted or SignalMatchStatus.Rejected
        or SignalMatchStatus.Expired or SignalMatchStatus.Published or SignalMatchStatus.Ended;
}
