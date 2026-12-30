using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Domain.Wallets;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>A caixa comum como o membro a vê. <see cref="CanAllocate"/>: é da curadoria e pode usar.</summary>
public sealed record FundSummary(Guid TerritoryId, long Balance, bool CanAllocate, CommunityWalletSettings Settings);

/// <summary>
/// Um movimento da caixa: <see cref="Change"/> positivo entrou, negativo saiu. Só as saídas dizem nomes;
/// quem contribuiu não aparece para ninguém, só a própria pessoa sabe que foi ela (<see cref="Mine"/>).
/// </summary>
public sealed record FundEntryView(CommunityLedgerEntry Entry, long Change, bool Mine, string? RecipientName, string? CuratorName);

public sealed record FundEntryPage(IReadOnlyList<FundEntryView> Items, bool HasMore);

public sealed record FundContributionInput(Guid TerritoryId, long Amount, string? IdempotencyKey);

public sealed record FundAllocationInput(Guid TerritoryId, Guid ToUserId, long Amount, string Purpose, string? IdempotencyKey);

/// <summary>
/// Caixa comum do território (FASE22). Qualquer membro põe parte do saldo; a curadoria usa para apoiar
/// alguém do território, dizendo para quê, e nunca a si mesma. Tudo o que sai fica à vista dos membros.
/// </summary>
public sealed class CommunityFundService
{
    private readonly ICommunityFundRepository _fund;
    private readonly CommunityWalletService _wallet;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IEventBus _eventBus;
    private readonly IUnitOfWork _unitOfWork;

    public CommunityFundService(
        ICommunityFundRepository fund,
        CommunityWalletService wallet,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IEventBus eventBus,
        IUnitOfWork unitOfWork)
    {
        _fund = fund;
        _wallet = wallet;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _eventBus = eventBus;
        _unitOfWork = unitOfWork;
    }

    public async Task<CommunityResult<FundSummary>> GetAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        await IsMemberAsync(userId, territoryId, ct)
            ? CommunityResult<FundSummary>.Ok(await SummaryAsync(userId, territoryId, ct))
            : CommunityResult<FundSummary>.Fail(CommunityError.Forbidden, "Only members see the common fund.");

    public async Task<CommunityResult<FundEntryPage>> ListEntriesAsync(Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, territoryId, ct))
            return CommunityResult<FundEntryPage>.Fail(CommunityError.Forbidden, "Only members see the common fund.");

        var (skip, size) = CommunityWalletService.Page(pageNumber, pageSize);
        if (skip is null) return CommunityResult<FundEntryPage>.Ok(new FundEntryPage(Array.Empty<FundEntryView>(), false));
        var entries = await _fund.ListFundEntriesAsync(territoryId, skip.Value, size + 1, ct);
        return CommunityResult<FundEntryPage>.Ok(new FundEntryPage(
            await ViewsAsync(entries.Take(size).ToList(), userId, ct), entries.Count > size));
    }

    /// <summary>Põe parte do saldo na caixa, até o máximo por envio do território. Sem saldo, 409.</summary>
    public async Task<CommunityResult<FundSummary>> ContributeAsync(Guid userId, FundContributionInput input, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, input.TerritoryId, ct))
            return CommunityResult<FundSummary>.Fail(CommunityError.Forbidden, "Only members contribute to the common fund.");
        var settings = await _wallet.GetSettingsAsync(input.TerritoryId, ct);
        if (input.Amount < 1 || input.Amount > settings.MaxTransfer)
            return CommunityResult<FundSummary>.Fail(CommunityError.Invalid, $"Amount must be between 1 and {settings.MaxTransfer}.");
        if (IsKeyTooLong(input.IdempotencyKey))
            return CommunityResult<FundSummary>.Fail(CommunityError.Invalid, "Key is too long.");

        var write = await _fund.TryContributeAsync(
            CommunityFund.Contribution(input.TerritoryId, userId, input.Amount, KeyOrNull(input.IdempotencyKey), DateTime.UtcNow), ct);
        return write.Outcome == WalletWriteOutcome.InsufficientBalance
            ? CommunityResult<FundSummary>.Fail(CommunityError.Conflict, "Insufficient balance.")
            : CommunityResult<FundSummary>.Ok(await SummaryAsync(userId, input.TerritoryId, ct));
    }

    /// <summary>A curadoria usa a caixa para apoiar um membro. Só até o que há nela (409) e com aviso a quem recebe.</summary>
    public async Task<CommunityResult<FundEntryView>> AllocateAsync(Guid curatorId, FundAllocationInput input, CancellationToken ct)
    {
        if (!await CanAllocateAsync(curatorId, input.TerritoryId, ct))
            return CommunityResult<FundEntryView>.Fail(CommunityError.Forbidden, "Only curators use the common fund.");
        var purpose = input.Purpose?.Trim() ?? string.Empty;
        if (input.Amount < 1)
            return CommunityResult<FundEntryView>.Fail(CommunityError.Invalid, "Amount must be at least 1.");
        if (purpose.Length is < CommunityFund.MinPurposeLength or > CommunityCurrency.MaxNoteLength || IsKeyTooLong(input.IdempotencyKey))
            return CommunityResult<FundEntryView>.Fail(CommunityError.Invalid, "A purpose (3 to 140 characters) is required.");
        if (input.ToUserId == curatorId)
            return CommunityResult<FundEntryView>.Fail(CommunityError.Invalid, "Curators cannot use the common fund for themselves.");
        if (!await IsMemberAsync(input.ToUserId, input.TerritoryId, ct))
            return CommunityResult<FundEntryView>.Fail(CommunityError.NotFound, "Recipient not found in this territory.");

        var allocation = CommunityFund.Allocation(
            input.TerritoryId, input.ToUserId, curatorId, input.Amount, purpose, KeyOrNull(input.IdempotencyKey), DateTime.UtcNow);
        var write = await _fund.TryAllocateAsync(allocation, ct);
        if (write.Outcome == WalletWriteOutcome.InsufficientBalance)
            return CommunityResult<FundEntryView>.Fail(CommunityError.Conflict, "The common fund does not have this amount.");

        var view = (await ViewsAsync(new[] { write.Entry! }, curatorId, ct))[0];
        if (write.Outcome == WalletWriteOutcome.Done) await NotifyAsync(view, ct);
        return CommunityResult<FundEntryView>.Ok(view);
    }

    private async Task NotifyAsync(FundEntryView view, CancellationToken ct)
    {
        var settings = await _wallet.GetSettingsAsync(view.Entry.TerritoryId, ct);
        await _eventBus.PublishAsync(new WalletNotificationEvent(
            view.Entry.AccountUserId, WalletNotificationKind.FundAllocated, view.Entry.TerritoryId, view.Entry.Amount,
            string.IsNullOrEmpty(view.CuratorName) ? "A curadoria" : view.CuratorName, view.Entry.Note, view.Entry.CreatedAtUtc,
            settings.CurrencyName, settings.CurrencySymbol), ct);
        // O livro já gravou; o aviso fica no outbox até a unidade de trabalho confirmar.
        await _unitOfWork.CommitAsync(ct);
    }

    private async Task<FundSummary> SummaryAsync(Guid userId, Guid territoryId, CancellationToken ct) => new(
        territoryId,
        await _fund.GetFundBalanceAsync(territoryId, ct),
        await CanAllocateAsync(userId, territoryId, ct),
        await _wallet.GetSettingsAsync(territoryId, ct));

    private async Task<IReadOnlyList<FundEntryView>> ViewsAsync(IReadOnlyCollection<CommunityLedgerEntry> entries, Guid viewerId, CancellationToken ct)
    {
        var allocations = entries.Where(e => e.Kind == LedgerEntryKind.FundAllocation).ToList();
        var ids = allocations.Select(e => e.AccountUserId).Concat(allocations.Select(e => e.CounterpartyUserId).OfType<Guid>()).Distinct().ToList();
        var names = ids.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _users.ListByIdsAsync(ids, ct)).ToDictionary(u => u.Id, u => u.DisplayName);
        return entries.Select(e => e.Kind == LedgerEntryKind.FundAllocation
            ? new FundEntryView(e, CommunityFund.ChangeOf(e), e.AccountUserId == viewerId, names.GetValueOrDefault(e.AccountUserId),
                e.CounterpartyUserId is { } curator ? names.GetValueOrDefault(curator) : null)
            : new FundEntryView(e, CommunityFund.ChangeOf(e), e.AccountUserId == viewerId, null, null)).ToList();
    }

    private Task<bool> CanAllocateAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        _accessEvaluator.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct);

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, ct) is not null;

    private static bool IsKeyTooLong(string? key) => key is { Length: > CommunityCurrency.MaxIdempotencyKeyLength };

    private static string? KeyOrNull(string? key) => string.IsNullOrWhiteSpace(key) ? null : key.Trim();
}
