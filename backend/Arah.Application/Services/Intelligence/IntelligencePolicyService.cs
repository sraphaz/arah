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

        // Troca otimista: lê a política, confere a permissão contra ela e só grava se ninguém mudou no meio.
        // Se mudou, relê e confere de novo (o histórico registra o antecessor de verdade).
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var stored = await _store.GetPolicyAsync(territoryId, ct);
            var before = stored ?? Default(territoryId);
            // Ligar publicação sem revisão afeta todo o território: só curadoria plena (não a provisória da fundação).
            var addsAuto = auto.Except(before.AutoPublishCategories, StringComparer.OrdinalIgnoreCase).Any();
            if (addsAuto && (_access is null || !await _access.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct)))
                return new PolicyUpdateResult(PolicyUpdateStatus.Forbidden, "publicação automática exige curadoria confirmada", null);

            var now = _clock();
            if (stored?.UpdatedAtUtc is { } previous && now <= previous) now = previous.AddTicks(10); // versão sempre avança
            var after = new TerritoryIntelligencePolicy(territoryId, enabled, request.ReviewThreshold, request.ReviewSlaMinutes, severity, auto, now, userId);
            var change = new IntelligencePolicyChange(Guid.NewGuid(), territoryId, userId, now,
                JsonSerializer.Serialize(Snapshot(before), Json), JsonSerializer.Serialize(Snapshot(after), Json));
            // A política e o registro da mudança (antes e depois) gravam juntos, numa transação.
            if (!await _store.TryReplacePolicyAsync(after, change, stored?.UpdatedAtUtc, ct)) continue;

            // O registro da mudança acima é o histórico oficial. A auditoria geral é um espelho gravado depois
            // (outra base); se falhar, a mudança já valeu e não é desfeita nem vira erro para quem pediu.
            if (_audit is not null)
            {
                try
                {
                    await _audit.LogAsync(new AuditEntry("intelligence.policy.updated", userId, territoryId, change.Id, now), CancellationToken.None);
                    if (_unitOfWork is not null) await _unitOfWork.CommitAsync(CancellationToken.None);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Sem ação: o histórico da política já registra quem, quando, o antes e o depois.
                    _ = ex;
                }
            }

            return new PolicyUpdateResult(PolicyUpdateStatus.Done, null, after);
        }

        return new PolicyUpdateResult(PolicyUpdateStatus.Invalid, "a política mudou enquanto você editava; recarregue e tente de novo", null);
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
