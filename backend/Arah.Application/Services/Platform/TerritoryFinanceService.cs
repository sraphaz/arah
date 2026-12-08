using Arah.Application.Interfaces;
using Arah.Domain.Membership;

namespace Arah.Application.Services;

/// <summary>Configuração da gestão financeira dos territórios (seção <c>TerritoryFinance</c>).</summary>
public sealed class TerritoryFinanceOptions
{
    public const string SectionName = "TerritoryFinance";

    /// <summary>Quantas pessoas podem fazer a gestão financeira de um território ao mesmo tempo.</summary>
    public int MaxManagers { get; set; } = 3;

    /// <summary>Período padrão do resumo financeiro, em dias.</summary>
    public int OverviewDays { get; set; } = 30;

    /// <summary>Período máximo que o resumo aceita, em dias.</summary>
    public int MaxOverviewDays { get; set; } = 366;

    public void Validate()
    {
        if (MaxManagers is < 1 or > 50) throw new InvalidOperationException("TerritoryFinance:MaxManagers must be between 1 and 50.");
        if (MaxOverviewDays is < 1 or > 3660) throw new InvalidOperationException("TerritoryFinance:MaxOverviewDays must be between 1 and 3660.");
        if (OverviewDays < 1 || OverviewDays > MaxOverviewDays)
            throw new InvalidOperationException("TerritoryFinance:OverviewDays must be between 1 and MaxOverviewDays.");
    }
}

public sealed record FinanceManagerView(Guid UserId, string DisplayName, DateTime SinceUtc, bool IsMe);

public sealed record FinanceCandidateView(Guid UserId, string DisplayName);

public sealed record TerritoryFinanceTeam(IReadOnlyList<FinanceManagerView> Managers, int MaxManagers, bool CanManageTeam, bool CanViewFinance);

public sealed record TerritoryFinanceBalance(long RevenueCents, long ExpensesCents, long NetCents, string Currency);

public sealed record TerritoryFinanceOverview(
    Guid TerritoryId,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int Days,
    string Currency,
    int SalesCount,
    decimal GrossAmount,
    decimal FeeAmount,
    IReadOnlyList<ConsolidatedPayoutLine> Lines,
    TerritoryFinanceBalance? Balance,
    bool CanManageTeam);

/// <summary>
/// Gestão financeira do território: a curadoria nomeia moradores para ver as finanças do território (saldo,
/// receitas, despesas, repasses) e ajustar os repasses, sem depender do administrador do sistema. O administrador
/// continua podendo tudo.
/// </summary>
public sealed class TerritoryFinanceService
{
    private readonly AccessEvaluator _access;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly IMembershipCapabilityRepository _capabilities;
    private readonly MembershipCapabilityService _capabilityService;
    private readonly IUserRepository _users;
    private readonly PayoutConsolidationService _payouts;
    private readonly IPlatformFinancialBalanceRepository _balances;
    private readonly IResourceLock _locks;
    private readonly TerritoryFinanceOptions _options;

    public TerritoryFinanceService(
        AccessEvaluator access,
        ITerritoryMembershipRepository memberships,
        IMembershipCapabilityRepository capabilities,
        MembershipCapabilityService capabilityService,
        IUserRepository users,
        PayoutConsolidationService payouts,
        IPlatformFinancialBalanceRepository balances,
        TerritoryFinanceOptions? options = null,
        IResourceLock? locks = null)
    {
        _access = access;
        _memberships = memberships;
        _capabilities = capabilities;
        _capabilityService = capabilityService;
        _users = users;
        _payouts = payouts;
        _balances = balances;
        _options = options ?? new TerritoryFinanceOptions();
        _locks = locks ?? NoResourceLock.Instance;
    }

    /// <summary>Quem pode ver as finanças do território: gestão financeira ou administrador do sistema.</summary>
    public Task<bool> CanViewAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        _access.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.FinancialManager, ct);

    /// <summary>Quem nomeia e tira a gestão financeira: curadoria do território ou administrador do sistema.</summary>
    /// <summary>Nomeia e tira a equipe financeira: curadoria eleita (a provisória da fundação não).</summary>
    public Task<bool> CanManageTeamAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        _access.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct);

    public async Task<CommunityResult<TerritoryFinanceOverview>> GetOverviewAsync(Guid userId, Guid territoryId, int? days, CancellationToken ct)
    {
        if (!await CanViewAsync(userId, territoryId, ct))
        {
            return CommunityResult<TerritoryFinanceOverview>.Fail(CommunityError.Forbidden, "Only the territory's finance team can see this.");
        }

        var period = days ?? _options.OverviewDays;
        if (period < 1 || period > _options.MaxOverviewDays)
        {
            return CommunityResult<TerritoryFinanceOverview>.Fail(CommunityError.Invalid, $"Days must be between 1 and {_options.MaxOverviewDays}.");
        }

        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-period);
        var consolidated = await _payouts.GetConsolidatedAsync(territoryId, from, to, ct);
        if (consolidated.IsFailure)
        {
            return CommunityResult<TerritoryFinanceOverview>.Fail(CommunityError.Invalid, consolidated.Error ?? "Consolidation failed.");
        }

        var c = consolidated.Value!;
        var balance = await _balances.GetByTerritoryIdAsync(territoryId, ct);
        return CommunityResult<TerritoryFinanceOverview>.Ok(new TerritoryFinanceOverview(
            territoryId, c.FromUtc, c.ToUtc, period, c.Currency, c.TransactionCount, c.TotalGrossAmount, c.TotalFeeAmount, c.Lines,
            balance is null ? null : new TerritoryFinanceBalance(balance.TotalRevenueInCents, balance.TotalExpensesInCents, balance.NetBalanceInCents, balance.Currency),
            await CanManageTeamAsync(userId, territoryId, ct)));
    }

    public async Task<CommunityResult<TerritoryFinanceTeam>> GetTeamAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        var canView = await CanViewAsync(userId, territoryId, ct);
        var canManage = await CanManageTeamAsync(userId, territoryId, ct);
        if (!canView && !canManage)
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Forbidden, "Only curators and the finance team can see this.");
        }

        return CommunityResult<TerritoryFinanceTeam>.Ok(new TerritoryFinanceTeam(await ManagersAsync(userId, territoryId, ct), _options.MaxManagers, canManage, canView));
    }

    /// <summary>Moradores que podem ser nomeados (busca pelo nome), sem quem já está na gestão.</summary>
    public async Task<CommunityResult<IReadOnlyList<FinanceCandidateView>>> SearchCandidatesAsync(Guid userId, Guid territoryId, string? query, CancellationToken ct)
    {
        if (!await CanManageTeamAsync(userId, territoryId, ct))
        {
            return CommunityResult<IReadOnlyList<FinanceCandidateView>>.Fail(CommunityError.Forbidden, "Only curators can appoint the finance team.");
        }

        var current = (await ManagersAsync(userId, territoryId, ct)).Select(m => m.UserId).ToHashSet();
        var residentIds = (await _memberships.ListResidentUserIdsAsync(territoryId, ct)).Where(id => !current.Contains(id)).ToList();
        var users = await _users.ListByIdsAsync(residentIds, ct);
        var q = (query ?? string.Empty).Trim();
        var found = users
            .Where(u => !u.IsDeleted && (q.Length == 0 || u.DisplayName.Contains(q, StringComparison.CurrentCultureIgnoreCase)))
            .OrderBy(u => u.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Take(20)
            .Select(u => new FinanceCandidateView(u.Id, u.DisplayName))
            .ToList();
        return CommunityResult<IReadOnlyList<FinanceCandidateView>>.Ok(found);
    }

    public async Task<CommunityResult<TerritoryFinanceTeam>> AppointAsync(Guid userId, Guid territoryId, Guid targetUserId, CancellationToken ct)
    {
        if (!await CanManageTeamAsync(userId, territoryId, ct))
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Forbidden, "Only curators can appoint the finance team.");
        }

        // Uma nomeação por território de cada vez: o limite de pessoas não estoura com dois cliques.
        await using var held = await _locks.AcquireAsync(new[] { $"finance-team:{territoryId}" }, ct);
        var membership = await _memberships.GetByUserAndTerritoryAsync(targetUserId, territoryId, ct);
        if (membership is null || !await _access.IsResidentAsync(targetUserId, territoryId, ct))
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Invalid, "Only verified residents can join the finance team.");
        }

        if (await _capabilities.HasCapabilityAsync(membership.Id, MembershipCapabilityType.FinancialManager, ct))
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Conflict, "This person is already on the finance team.");
        }

        var current = await _capabilities.ListMembershipIdsWithCapabilityAsync(MembershipCapabilityType.FinancialManager, territoryId, ct);
        if (current.Count >= _options.MaxManagers)
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Conflict, $"The finance team already has {_options.MaxManagers} people.");
        }

        var actorMembership = await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, ct);
        var granted = await _capabilityService.GrantAsync(membership.Id, MembershipCapabilityType.FinancialManager, userId, actorMembership?.Id,
            "Gestão financeira do território", ct);
        if (!granted.IsSuccess)
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Conflict, granted.Error ?? "Could not appoint.");
        }

        await _access.InvalidateMembershipCacheAsync(targetUserId, territoryId, ct);
        return await GetTeamAsync(userId, territoryId, ct);
    }

    /// <summary>A curadoria tira alguém da gestão; a própria pessoa também pode sair.</summary>
    public async Task<CommunityResult<TerritoryFinanceTeam>> RemoveAsync(Guid userId, Guid territoryId, Guid targetUserId, CancellationToken ct)
    {
        if (userId != targetUserId && !await CanManageTeamAsync(userId, territoryId, ct))
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Forbidden, "Only curators can change the finance team.");
        }

        await using var held = await _locks.AcquireAsync(new[] { $"finance-team:{territoryId}" }, ct);
        var membership = await _memberships.GetByUserAndTerritoryAsync(targetUserId, territoryId, ct);
        var capability = membership is null
            ? null
            : (await _capabilities.GetActiveByMembershipIdAsync(membership.Id, ct)).FirstOrDefault(c => c.CapabilityType == MembershipCapabilityType.FinancialManager);
        if (capability is null)
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.NotFound, "This person is not on the finance team.");
        }

        var revoked = await _capabilityService.RevokeAsync(capability.Id, userId, ct);
        if (!revoked.IsSuccess)
        {
            return CommunityResult<TerritoryFinanceTeam>.Fail(CommunityError.Conflict, revoked.Error ?? "Could not remove.");
        }

        await _access.InvalidateMembershipCacheAsync(targetUserId, territoryId, ct);
        var canSee = await CanViewAsync(userId, territoryId, ct) || await CanManageTeamAsync(userId, territoryId, ct);
        return canSee
            ? await GetTeamAsync(userId, territoryId, ct)
            : CommunityResult<TerritoryFinanceTeam>.Ok(new TerritoryFinanceTeam(Array.Empty<FinanceManagerView>(), _options.MaxManagers, false, false));
    }

    private async Task<IReadOnlyList<FinanceManagerView>> ManagersAsync(Guid me, Guid territoryId, CancellationToken ct)
    {
        var membershipIds = await _capabilities.ListMembershipIdsWithCapabilityAsync(MembershipCapabilityType.FinancialManager, territoryId, ct);
        var rows = new List<(Guid UserId, DateTime Since)>();
        foreach (var membershipId in membershipIds)
        {
            var membership = await _memberships.GetByIdAsync(membershipId, ct);
            if (membership is null) continue;
            var capability = (await _capabilities.GetActiveByMembershipIdAsync(membershipId, ct))
                .FirstOrDefault(c => c.CapabilityType == MembershipCapabilityType.FinancialManager);
            if (capability is null) continue;
            rows.Add((membership.UserId, capability.GrantedAtUtc));
        }

        var users = (await _users.ListByIdsAsync(rows.Select(r => r.UserId).ToList(), ct)).ToDictionary(u => u.Id);
        return rows
            .Where(r => users.TryGetValue(r.UserId, out var u) && !u.IsDeleted)
            .OrderBy(r => r.Since)
            .Select(r => new FinanceManagerView(r.UserId, users[r.UserId].DisplayName, r.Since, r.UserId == me))
            .ToList();
    }
}
