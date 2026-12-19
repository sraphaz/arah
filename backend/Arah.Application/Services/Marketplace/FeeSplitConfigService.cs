using Arah.Application.Interfaces;
using Arah.Domain.Financial;
using Arah.Domain.Membership;
using Arah.Domain.Users;

namespace Arah.Application.Services;

/// <summary>Piso da parte da plataforma quando a curadoria muda a divisão (a administração não tem piso).</summary>
public sealed class FeeSplitOptions
{
    public const string SectionName = "FeeSplit";

    /// <summary>Parte mínima da plataforma, em pontos percentuais (padrão 20).</summary>
    public decimal MinPlatformSharePercent { get; set; } = 20m;
}

public enum FeeSplitChangeOutcome
{
    Done,
    Unchanged,
    Forbidden,
    Invalid,
    BelowPlatformFloor
}

/// <summary>
/// Divisão da taxa do Mercado por território (implementador local, fundo do território e plataforma).
/// A curadoria eleita (ou a administração) muda; a mudança vale a partir de agora e nunca retroage: a regra
/// anterior fica guardada com a data em que deixou de valer, e pedidos antigos continuam com ela.
/// </summary>
public sealed class FeeSplitConfigService
{
    private readonly IFeeSplitRuleRepository _rules;
    private readonly AccessEvaluator _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IResourceLock _locks;
    private readonly FeeSplitOptions _options;
    private readonly Func<DateTimeOffset> _clock;

    public FeeSplitConfigService(
        IFeeSplitRuleRepository rules,
        AccessEvaluator access,
        IUnitOfWork unitOfWork,
        IResourceLock locks,
        FeeSplitOptions? options = null,
        Func<DateTimeOffset>? clock = null)
    {
        _rules = rules;
        _access = access;
        _unitOfWork = unitOfWork;
        _locks = locks;
        _options = options ?? new FeeSplitOptions();
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public decimal MinPlatformSharePercent => _options.MinPlatformSharePercent;

    /// <summary>Quem pode mudar a divisão: administração do sistema ou curadoria eleita do território.</summary>
    public async Task<(bool CanEdit, bool IsAdmin)> CanEditAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        if (await _access.HasSystemPermissionAsync(userId, SystemPermissionType.SystemAdmin, cancellationToken))
        {
            return (true, true);
        }

        return (await _access.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken), false);
    }

    public async Task<FeeSplitChangeOutcome> SetAsync(
        Guid userId,
        Guid territoryId,
        decimal implementerPercent,
        decimal territoryFundPercent,
        decimal platformPercent,
        CancellationToken cancellationToken)
    {
        var (canEdit, isAdmin) = await CanEditAsync(userId, territoryId, cancellationToken);
        if (!canEdit)
        {
            return FeeSplitChangeOutcome.Forbidden;
        }

        // O banco guarda duas casas (numeric(5,2)): mais casas virariam uma soma diferente de 100 ao ler.
        static bool TwoDecimals(decimal v) => decimal.Round(v, 2) == v;
        if (implementerPercent is < 0 or > 100 || territoryFundPercent is < 0 or > 100 || platformPercent is < 0 or > 100 ||
            !TwoDecimals(implementerPercent) || !TwoDecimals(territoryFundPercent) || !TwoDecimals(platformPercent) ||
            implementerPercent + territoryFundPercent + platformPercent != 100m)
        {
            return FeeSplitChangeOutcome.Invalid;
        }

        if (!isAdmin && platformPercent < _options.MinPlatformSharePercent)
        {
            return FeeSplitChangeOutcome.BelowPlatformFloor;
        }

        // Duas mudanças ao mesmo tempo não podem deixar duas regras valendo.
        await using var held = await _locks.AcquireAsync(new[] { ResourceLockKeys.FeeSplit(territoryId) }, cancellationToken);
        var now = _clock();
        var current = await _rules.GetActiveAsync(territoryId, TransactionQuoteService.DefaultRevenueType, now, cancellationToken);
        if (current is not null &&
            current.ImplementerSharePercent == implementerPercent &&
            current.TerritoryFundSharePercent == territoryFundPercent &&
            current.PlatformSharePercent == platformPercent)
        {
            return FeeSplitChangeOutcome.Unchanged;
        }

        if (current is not null)
        {
            await _rules.SupersedeAsync(current.Id, now, cancellationToken);
        }

        await _rules.AddAsync(new FeeSplitRule(Guid.NewGuid(), territoryId, TransactionQuoteService.DefaultRevenueType,
            implementerPercent, territoryFundPercent, platformPercent, now), cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return FeeSplitChangeOutcome.Done;
    }
}
