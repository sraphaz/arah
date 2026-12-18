using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Models;
using Arah.Domain.Intelligence;
using Arah.Domain.Membership;

namespace Arah.Application.Services.Intelligence;

/// <summary>Pedido de mudança da política (todos os campos; a tela manda a política inteira).</summary>
public sealed record IntelligencePolicyUpdate(
    IReadOnlyList<string> EnabledCategories,
    int ReviewThreshold,
    int ReviewSlaMinutes,
    string MinNotifySeverity,
    IReadOnlyList<string> AutoPublishCategories);

public enum PolicyUpdateStatus { Done, Forbidden, Invalid }

public sealed record PolicyUpdateResult(PolicyUpdateStatus Status, string? Message, TerritoryIntelligencePolicy? Policy);

/// <summary>
/// Política de inteligência por território (TI-202): lida por todo mundo (transparência), mudada pela
/// curadoria. Território sem política gravada usa o modelo do piloto. Mudanças não retroagem sobre
/// decisões já gravadas e ficam auditadas com o antes e o depois.
/// </summary>
public sealed class IntelligencePolicyService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IIntelligenceStore _store;
    private readonly IntelligenceOptions _options;
    private readonly AccessEvaluator? _access;
    private readonly IAuditLogger? _audit;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly Func<DateTime> _clock;

    public IntelligencePolicyService(
        IIntelligenceStore store,
        IntelligenceOptions options,
        AccessEvaluator? access = null,
        IAuditLogger? audit = null,
        IUnitOfWork? unitOfWork = null,
        Func<DateTime>? clock = null)
    {
        _store = store;
        _options = options;
        _access = access;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <summary>A política em vigor: a gravada ou, sem ela, o modelo (com os valores da configuração).</summary>
    public async Task<TerritoryIntelligencePolicy> GetAsync(Guid territoryId, CancellationToken ct) =>
        await _store.GetPolicyAsync(territoryId, ct) ?? Default(territoryId);

    public TerritoryIntelligencePolicy Default(Guid territoryId) =>
        IntelligencePolicyRules.Default(territoryId, _options.ReviewThreshold, _options.ReviewSlaHours * 60, _options.AutoPublishCategories);

    /// <summary>Últimas mudanças da política (transparência: quem mudou o quê e quando).</summary>
    public Task<IReadOnlyList<IntelligencePolicyChange>> ListChangesAsync(Guid territoryId, CancellationToken ct) =>
        _store.ListPolicyChangesAsync(territoryId, 20, ct);

    public async Task<bool> CanEditAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        _access is not null && await _access.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct);

    public async Task<PolicyUpdateResult> UpdateAsync(Guid userId, Guid territoryId, IntelligencePolicyUpdate request, CancellationToken ct)
    {
        if (!await CanEditAsync(userId, territoryId, ct))
            return new PolicyUpdateResult(PolicyUpdateStatus.Forbidden, null, null);

        var enabled = Normalize(request.EnabledCategories);
        var auto = Normalize(request.AutoPublishCategories);
        var severity = (request.MinNotifySeverity ?? "").Trim().ToLowerInvariant();
        if (IntelligencePolicyRules.Validate(enabled, request.ReviewThreshold, request.ReviewSlaMinutes, severity, auto) is { } reason)
            return new PolicyUpdateResult(PolicyUpdateStatus.Invalid, reason, null);

        var before = await GetAsync(territoryId, ct);
        // Ligar publicação sem revisão afeta todo o território: só curadoria plena (não a provisória da fundação).
        var addsAuto = auto.Except(before.AutoPublishCategories, StringComparer.OrdinalIgnoreCase).Any();
        if (addsAuto && (_access is null || !await _access.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct)))
            return new PolicyUpdateResult(PolicyUpdateStatus.Forbidden, "publicação automática exige curadoria confirmada", null);

        var now = _clock();
        var after = new TerritoryIntelligencePolicy(territoryId, enabled, request.ReviewThreshold, request.ReviewSlaMinutes, severity, auto, now, userId);
        // A política e o registro da mudança (antes e depois) gravam juntos.
        var change = new IntelligencePolicyChange(Guid.NewGuid(), territoryId, userId, now,
            JsonSerializer.Serialize(Snapshot(before), Json), JsonSerializer.Serialize(Snapshot(after), Json));
        await _store.UpsertPolicyAsync(after, change, ct);

        if (_audit is not null)
        {
            await _audit.LogAsync(new AuditEntry("intelligence.policy.updated", userId, territoryId, change.Id, now), ct);
            if (_unitOfWork is not null) await _unitOfWork.CommitAsync(ct);
        }

        return new PolicyUpdateResult(PolicyUpdateStatus.Done, null, after);
    }

    private static object Snapshot(TerritoryIntelligencePolicy p) => new
    {
        p.EnabledCategories,
        p.ReviewThreshold,
        p.ReviewSlaMinutes,
        p.MinNotifySeverity,
        p.AutoPublishCategories,
    };

    private static List<string> Normalize(IReadOnlyList<string>? values) =>
        (values ?? Array.Empty<string>())
        .Where(v => !string.IsNullOrWhiteSpace(v))
        .Select(v => v.Trim().ToLowerInvariant())
        .Distinct()
        .ToList();
}
