using System.Text.Json;
using Arah.Api.Security;
using Arah.Application.Services.Intelligence;
using Arah.Domain.Intelligence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers.Intelligence;

/// <summary>
/// Política de inteligência do território (TI-202): categorias, nota mínima para a fila, prazo da
/// curadoria, gravidade mínima para avisar e publicação automática. Todo mundo lê (transparência); a
/// curadoria muda. Também o cenário de demonstração (só administração).
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/intelligence")]
[Produces("application/json")]
[Tags("Intelligence")]
public sealed class TerritoryIntelligencePolicyController : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IntelligencePolicyService _policies;
    private readonly IntelligenceScenarioService _scenario;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryIntelligencePolicyController(
        IntelligencePolicyService policies,
        IntelligenceScenarioService scenario,
        CurrentUserAccessor currentUserAccessor)
    {
        _policies = policies;
        _scenario = scenario;
        _currentUserAccessor = currentUserAccessor;
    }

    public sealed record CategoryView(string Key, bool OnByDefault, bool NeverAutoPublish);

    public sealed record PolicyChangeView(DateTime ChangedAtUtc, JsonElement Before, JsonElement After);

    public sealed record PolicyView(
        IReadOnlyList<string> EnabledCategories,
        int ReviewThreshold,
        int ReviewSlaMinutes,
        string MinNotifySeverity,
        IReadOnlyList<string> AutoPublishCategories,
        bool IsDefault,
        DateTime? UpdatedAtUtc,
        IReadOnlyList<CategoryView> Categories,
        IReadOnlyList<string> Severities,
        int MinSlaMinutes,
        int MaxSlaMinutes,
        bool ViewerCanEdit,
        bool ViewerCanRunScenario,
        IReadOnlyList<PolicyChangeView> Changes);

    public sealed record PolicyUpdateRequest(
        IReadOnlyList<string>? EnabledCategories,
        int? ReviewThreshold,
        int? ReviewSlaMinutes,
        string? MinNotifySeverity,
        IReadOnlyList<string>? AutoPublishCategories);

    public sealed record ScenarioResponse(int SignalsCreated, int ReviewsOpened, int AutoPublished);

    /// <summary>A política em vigor (a do modelo, se o território ainda não ajustou), com o histórico de mudanças.</summary>
    [HttpGet("policy")]
    [ProducesResponseType(typeof(PolicyView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        return Ok(await ViewAsync(territoryId, await _policies.GetAsync(territoryId, cancellationToken), user.User.Id, cancellationToken));
    }

    /// <summary>
    /// Curadoria troca a política inteira. 400 com o motivo (categoria desconhecida, fora dos limites,
    /// categoria sensível na publicação automática); 403 sem curadoria (ou curadoria provisória ligando
    /// publicação automática).
    /// </summary>
    [HttpPut("policy")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(PolicyView), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(Guid territoryId, [FromBody] PolicyUpdateRequest? request, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        if (request?.EnabledCategories is null || request.ReviewThreshold is null || request.ReviewSlaMinutes is null
            || request.MinNotifySeverity is null || request.AutoPublishCategories is null)
            return BadRequest(new { error = "envie a política inteira: enabledCategories, reviewThreshold, reviewSlaMinutes, minNotifySeverity, autoPublishCategories" });

        var result = await _policies.UpdateAsync(user.User.Id, territoryId, new IntelligencePolicyUpdate(
            request.EnabledCategories, request.ReviewThreshold.Value, request.ReviewSlaMinutes.Value,
            request.MinNotifySeverity, request.AutoPublishCategories), cancellationToken);
        return result.Status switch
        {
            PolicyUpdateStatus.Forbidden => result.Message is null
                ? StatusCode(StatusCodes.Status403Forbidden)
                : StatusCode(StatusCodes.Status403Forbidden, new { error = result.Message }),
            PolicyUpdateStatus.Invalid => BadRequest(new { error = result.Message }),
            _ => Ok(await ViewAsync(territoryId, result.Policy!, user.User.Id, cancellationToken)),
        };
    }

    /// <summary>
    /// Cenário de demonstração (só administração): cria três sinais fictícios em cima do território e os
    /// passa pela correlação e pela fila. 409 com a função desligada no território.
    /// </summary>
    [HttpPost("scenario")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(ScenarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RunScenario(Guid territoryId, CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (user.Status != TokenStatus.Valid || user.User is null) return Unauthorized();
        var result = await _scenario.RunAsync(user.User.Id, territoryId, cancellationToken);
        return result.Status switch
        {
            ScenarioStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            ScenarioStatus.NotFound => NotFound(),
            ScenarioStatus.FeatureOff => Conflict(new { error = "intelligence_off", message = "Ligue a Inteligência territorial nas funções do território." }),
            _ => Ok(new ScenarioResponse(result.SignalsCreated, result.ReviewsOpened, result.AutoPublished)),
        };
    }

    private async Task<PolicyView> ViewAsync(Guid territoryId, TerritoryIntelligencePolicy policy, Guid viewer, CancellationToken ct)
    {
        var changes = (await _policies.ListChangesAsync(territoryId, ct))
            .Select(c => new PolicyChangeView(c.ChangedAtUtc, Parse(c.BeforeJson), Parse(c.AfterJson)))
            .ToList();
        return new PolicyView(
            policy.EnabledCategories, policy.ReviewThreshold, policy.ReviewSlaMinutes, policy.MinNotifySeverity, policy.AutoPublishCategories,
            policy.IsDefault, policy.UpdatedAtUtc,
            IntelligencePolicyRules.Catalog.Select(c => new CategoryView(c.Key, c.OnByDefault, c.NeverAutoPublish)).ToList(),
            IntelligencePolicyRules.Severities, IntelligencePolicyRules.MinSlaMinutes, IntelligencePolicyRules.MaxSlaMinutes,
            await _policies.CanEditAsync(viewer, territoryId, ct),
            await _scenario.CanRunAsync(viewer, ct),
            changes);
    }

    private static JsonElement Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }
}
