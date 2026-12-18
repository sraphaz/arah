using Arah.Domain.Intelligence;
using Xunit;

namespace Arah.Tests.Intelligence;

/// <summary>TI-2: regras do sinal para o território (validade, correlação, nota em parcelas e decisão).</summary>
public sealed class SignalReviewDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    private static ExternalSignal Signal(string severity = "warning", double? confidence = 0.8, GeoBoundingBox? area = null,
        DateTime? starts = null, DateTime? expires = null) =>
        new(Guid.NewGuid(), "world-monitor", "X-1", "hash", "desastre", "flood", severity, "Enchente no Rio do Peixe", "Resumo",
            "GDACS", null, "dados via World Monitor · fonte: GDACS", confidence, area ?? new GeoBoundingBox(-46.60, -22.65, -46.48, -22.54),
            null, Array.Empty<string>(), null, starts, expires, Now.AddHours(-1));

    // AC-TI-201-3: sinal vencido ou velho demais.
    [Fact]
    public void AcTi2013_Freshness_ExpiredStaleAndFresh()
    {
        var day = TimeSpan.FromHours(24);
        Assert.Equal(SignalFreshness.Expired, SignalReviewRules.Freshness(Signal(expires: Now.AddMinutes(-1)), Now, day));
        Assert.Equal(SignalFreshness.Fresh, SignalReviewRules.Freshness(Signal(expires: Now.AddHours(1)), Now, day));
        Assert.Equal(SignalFreshness.Stale, SignalReviewRules.Freshness(Signal(starts: Now.AddHours(-30)), Now, day));
        Assert.Equal(SignalFreshness.Fresh, SignalReviewRules.Freshness(Signal(starts: Now.AddHours(-3)), Now, day));
    }

    [Fact]
    public void Correlation_CoversTheTerritory_AndScoreIsDeterministicWithParts()
    {
        var socorro = SignalReviewRules.TerritoryArea(-22.59, -46.53, null, 5);
        Assert.True(socorro.Contains(-22.59, -46.53));
        var coverage = SignalReviewRules.Coverage(Signal().Area, socorro);
        Assert.NotNull(coverage);
        Assert.Null(SignalReviewRules.Coverage(new GeoBoundingBox(10, 10, 11, 11), socorro));

        var parts = SignalReviewRules.Score(Signal(), coverage!.Value);
        Assert.Equal(new[] { "gravidade", "confiança da fonte", "área no território" }, parts.Select(p => p.Label));
        Assert.Equal(50, parts[0].Points);
        Assert.Equal(16, parts[1].Points);
        Assert.Equal(parts, SignalReviewRules.Score(Signal(), coverage.Value)); // mesma entrada, mesma nota
        Assert.InRange(SignalReviewRules.Total(parts), 0, 100);

        // Um ponto dentro do território vale 10 na parcela de área.
        var point = Signal(area: new GeoBoundingBox(-46.53, -22.59, -46.53, -22.59));
        Assert.Equal(10, SignalReviewRules.Score(point, 0)[2].Points);
    }

    // AC-TI-201-2: ajustar e recusar exigem justificativa; ajuste precisa mudar algo.
    [Fact]
    public void AcTi2012_JustificationRequired_ForAdjustAndReject()
    {
        Assert.NotNull(SignalReviewRules.Validate(SignalReviewOutcome.Reject, " ", null, SignalFreshness.Fresh));
        Assert.Null(SignalReviewRules.Validate(SignalReviewOutcome.Reject, "Fora do território", null, SignalFreshness.Fresh));
        Assert.NotNull(SignalReviewRules.Validate(SignalReviewOutcome.Adjust, null, new SignalAdjustment("t", null, null), SignalFreshness.Fresh));
        Assert.Equal("ajuste sem mudança", SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "ok", new SignalAdjustment(" ", null, null), SignalFreshness.Fresh));
        Assert.Equal("gravidade inválida", SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "ok", new SignalAdjustment(null, null, "grave"), SignalFreshness.Fresh));
        Assert.Null(SignalReviewRules.Validate(SignalReviewOutcome.Approve, null, null, SignalFreshness.Fresh));
    }

    // AC-TI-201-3 e AC-TI-302-3: vencido não aprova; publicar exige validade.
    [Fact]
    public void AcTi2013_StaleOrExpiredCannotBeApproved_AndPublishingNeedsValidity()
    {
        Assert.Equal("sinal vencido não pode ser aprovado",
            SignalReviewRules.Validate(SignalReviewOutcome.Approve, null, null, SignalFreshness.Expired));
        Assert.NotNull(SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "ok", new SignalAdjustment("t", null, null), SignalFreshness.Stale));
        Assert.Null(SignalReviewRules.Validate(SignalReviewOutcome.Reject, "venceu", null, SignalFreshness.Expired)); // recusar ainda pode

        Assert.Equal("sinal sem validade: ajuste informando até quando vale",
            SignalReviewRules.Validate(SignalReviewOutcome.Approve, null, null, SignalFreshness.Fresh, hasValidity: false, Now));
        Assert.Equal("sinal sem validade: informe até quando vale",
            SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "ok", new SignalAdjustment("t", null, null), SignalFreshness.Fresh, hasValidity: false, Now));
        Assert.Null(SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "vale 6 h",
            new SignalAdjustment(null, null, null, Now.AddHours(6)), SignalFreshness.Fresh, hasValidity: false, Now));
        Assert.Equal("a validade informada já passou", SignalReviewRules.Validate(SignalReviewOutcome.Adjust, "x",
            new SignalAdjustment(null, null, null, Now.AddHours(-1)), SignalFreshness.Fresh, hasValidity: false, Now));
    }
}
