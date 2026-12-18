using Arah.Api.Security;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Services;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Intelligence;

/// <summary>
/// Administração da inteligência territorial (TI-1, só SystemAdmin): situação da ingestão, cota do
/// dia, saúde dos provedores, últimos sinais e o botão de desligamento de emergência.
/// </summary>
[ApiController]
[Route("api/v1/admin/intelligence")]
[Produces("application/json")]
[Tags("Admin")]
public sealed class AdminIntelligenceController : ControllerBase
{
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly SignalIngestionService _ingestion;
    private readonly IIntelligenceStore _store;
    private readonly IntelligenceOptions _options;

    public AdminIntelligenceController(
        CurrentUserAccessor currentUserAccessor,
        AccessEvaluator accessEvaluator,
        SignalIngestionService ingestion,
        IIntelligenceStore store,
        IntelligenceOptions options)
    {
        _currentUserAccessor = currentUserAccessor;
        _accessEvaluator = accessEvaluator;
        _ingestion = ingestion;
        _store = store;
        _options = options;
    }

    public sealed record ProviderStatus(string Key, bool Enabled, int QuotaUsedToday, int DailyQuota, string? Health, string? HealthDetail, DateTime? CheckedAtUtc,
        DateTime? LastRunAtUtc = null, int LastFetched = 0, int LastStored = 0, int LastRejected = 0, bool ContractDrift = false, string? DriftDetail = null);

    public sealed record SignalSummary(Guid Id, string Provider, string Category, string Severity, string Title, string Attribution, DateTime? StartsAtUtc, DateTime? ExpiresAtUtc, DateTime ReceivedAtUtc);

    public sealed record IntelligenceStatusResponse(bool Enabled, bool EmergencyOff, IReadOnlyList<ProviderStatus> Providers, IReadOnlyList<SignalSummary> LatestSignals);

    /// <summary>Corpo do botão: <c>off</c> é obrigatório (ausente não vira <c>false</c>).</summary>
    public sealed record EmergencyOffRequest(bool? Off);

    /// <summary>Situação da ingestão (configuração, cota, saúde e os 20 sinais mais recentes).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IntelligenceStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IntelligenceStatusResponse>> Get(CancellationToken cancellationToken)
    {
        var denied = await RequireAdminAsync(cancellationToken);
        if (denied.Result is not null) return denied.Result;

        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        var health = await _store.ListProviderHealthAsync(cancellationToken);
        var providers = new List<ProviderStatus>();
        foreach (var (key, p) in _options.Providers)
        {
            health.TryGetValue(key, out var h);
            // TI-701: a última busca diz se a resposta saiu do formato combinado.
            var run = await _store.GetProviderRunAsync(key, cancellationToken);
            providers.Add(new ProviderStatus(key, p.Enabled, await _store.GetQuotaUsageAsync(key, day, cancellationToken),
                _options.DailyQuotaFor(key), h?.Status.ToString(), h?.Detail, h?.CheckedAtUtc,
                run?.RanAtUtc, run?.Fetched ?? 0, run?.Stored ?? 0, run?.Rejected ?? 0, run?.ContractDrift ?? false, run?.DriftDetail));
        }

        var signals = (await _store.ListSignalsAsync(20, cancellationToken))
            .Select(s => new SignalSummary(s.Id, s.ProviderKey, s.Category, s.Severity, s.Title, s.Attribution, s.StartsAtUtc, s.ExpiresAtUtc, s.ReceivedAtUtc))
            .ToList();
        return Ok(new IntelligenceStatusResponse(_options.Enabled, await _ingestion.IsEmergencyOffAsync(cancellationToken), providers, signals));
    }

    /// <summary>Liga (off=true) ou solta o desligamento de emergência: a ingestão para na hora, em todas as instâncias.</summary>
    [HttpPost("emergency-off")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SetEmergencyOff([FromBody] EmergencyOffRequest? request, CancellationToken cancellationToken)
    {
        var denied = await RequireAdminAsync(cancellationToken);
        if (denied.Result is not null) return denied.Result;
        if (request?.Off is not { } off) return BadRequest(new { error = "off (true ou false) é obrigatório." });
        await _ingestion.SetEmergencyOffAsync(off, denied.UserId, cancellationToken);
        return NoContent();
    }

    private async Task<(ActionResult? Result, Guid UserId)> RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return (Unauthorized(), Guid.Empty);
        var isAdmin = await _accessEvaluator.HasSystemPermissionAsync(user.User.Id, SystemPermissionType.SystemAdmin, cancellationToken);
        return isAdmin ? (null, user.User.Id) : (StatusCode(StatusCodes.Status403Forbidden), user.User.Id);
    }
}
