using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Domain.Wallets;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>Configuração da moeda territorial (valores do deploy).</summary>
public sealed class CommunityWalletOptions
{
    public const string SectionName = "CommunityWallet";

    /// <summary>Teto de créditos comunitários por território e mês.</summary>
    public long MonthlyCreditCap { get; set; } = CommunityCurrency.DefaultMonthlyCreditCap;
}

/// <summary>Um lançamento como a pessoa vê: com o nome de quem estava do outro lado.</summary>
public sealed record WalletEntryView(CommunityLedgerEntry Entry, string? CounterpartyName);

public sealed record WalletEntryPage(IReadOnlyList<WalletEntryView> Items, bool HasMore);

/// <summary>Um crédito comunitário na lista pública: para quem e quem deu.</summary>
public sealed record WalletCreditView(CommunityLedgerEntry Entry, string RecipientName, string CuratorName);

public sealed record WalletCreditPage(IReadOnlyList<WalletCreditView> Items, bool HasMore);

/// <summary>A carteira da pessoa no território e o que existe de Aratá ali.</summary>
public sealed record WalletSummary(
    Guid TerritoryId,
    long Balance,
    long InCirculation,
    long CreditedThisMonth,
    long MonthlyCreditCap,
    bool CanCredit);

/// <summary>Alguém do território para quem dá para enviar.</summary>
public sealed record WalletRecipient(Guid UserId, string DisplayName, bool IsResident);

public sealed record TransferInput(Guid TerritoryId, Guid ToUserId, long Amount, string? Note, string? IdempotencyKey);

public sealed record CreditInput(Guid TerritoryId, Guid ToUserId, long Amount, string Reason, string? IdempotencyKey);

/// <summary>
/// Carteira territorial (FASE22), 1ª entrega. Membros do território têm uma carteira em Aratá; a
/// moeda nasce pelos créditos comunitários que a curadoria dá por contribuições (com motivo e teto
/// mensal, numa lista pública) e circula entre vizinhos por envios. Comprar Aratá com reais fica
/// desligado até o modelo regulatório ser decidido.
/// </summary>
public sealed class CommunityWalletService
{
    public const int MaxPageSize = 50;
    private const int MaxOffset = 5_000;

    private readonly ICommunityWalletRepository _wallets;
    private readonly ITerritoryMembershipRepository _memberships;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly IUserRepository _users;
    private readonly IUserBlockRepository _blocks;
    private readonly IEventBus _eventBus;
    private readonly CommunityWalletOptions _options;

    public CommunityWalletService(
        ICommunityWalletRepository wallets,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IEventBus eventBus,
        CommunityWalletOptions? options = null)
    {
        _wallets = wallets;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _eventBus = eventBus;
        _options = options ?? new CommunityWalletOptions();
    }

    public async Task<CommunityResult<WalletSummary>> GetSummaryAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, territoryId, ct))
            return CommunityResult<WalletSummary>.Fail(CommunityError.Forbidden, "Only members have a wallet in this territory.");

        var now = DateTime.UtcNow;
        var balance = await _wallets.GetBalanceAsync(territoryId, userId, ct);
        var supply = await _wallets.GetSupplyAsync(territoryId, CommunityCurrency.MonthStartUtc(now), ct);
        var canCredit = await _accessEvaluator.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct);
        return CommunityResult<WalletSummary>.Ok(new WalletSummary(
            territoryId, balance, supply.InCirculation, supply.CreditedThisMonth, _options.MonthlyCreditCap, canCredit));
    }

    public async Task<WalletEntryPage> ListEntriesAsync(Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null || !await IsMemberAsync(userId, territoryId, ct))
            return new WalletEntryPage(Array.Empty<WalletEntryView>(), false);

        var entries = await _wallets.ListEntriesAsync(territoryId, userId, skip.Value, size + 1, ct);
        var page = entries.Take(size).ToList();
        var names = await NamesAsync(page.Where(e => e.CounterpartyUserId.HasValue).Select(e => e.CounterpartyUserId!.Value), ct);
        var items = page
            .Select(e => new WalletEntryView(e, e.CounterpartyUserId is { } other ? names.GetValueOrDefault(other) : null))
            .ToList();
        return new WalletEntryPage(items, entries.Count > size);
    }

    public async Task<WalletCreditPage> ListCreditsAsync(Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken ct)
    {
        var (skip, size) = Page(pageNumber, pageSize);
        if (skip is null || !await IsMemberAsync(userId, territoryId, ct))
            return new WalletCreditPage(Array.Empty<WalletCreditView>(), false);

        var credits = await _wallets.ListCreditsAsync(territoryId, skip.Value, size + 1, ct);
        var page = credits.Take(size).ToList();
        var ids = page.Select(e => e.AccountUserId).Concat(page.Where(e => e.CounterpartyUserId.HasValue).Select(e => e.CounterpartyUserId!.Value));
        var names = await NamesAsync(ids, ct);
        var items = page.Select(e => new WalletCreditView(
                e,
                names.GetValueOrDefault(e.AccountUserId) ?? string.Empty,
                e.CounterpartyUserId is { } curator ? names.GetValueOrDefault(curator) ?? string.Empty : string.Empty))
            .ToList();
        return new WalletCreditPage(items, credits.Count > size);
    }

    /// <summary>Membros do território pelo nome, para escolher para quem enviar (sem a própria pessoa e sem bloqueios).</summary>
    public async Task<IReadOnlyList<WalletRecipient>> SearchRecipientsAsync(Guid userId, Guid territoryId, string? query, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, territoryId, ct))
            return Array.Empty<WalletRecipient>();

        var memberIds = await _memberships.ListUserIdsByTerritoryAsync(territoryId, null, ct);
        var residents = (await _memberships.ListUserIdsByTerritoryAsync(territoryId, MembershipRole.Resident, ct)).ToHashSet();
        var blockedByMe = (await _blocks.GetBlockedUserIdsAsync(userId, ct)).ToHashSet();
        var candidates = memberIds.Where(id => id != userId && !blockedByMe.Contains(id)).ToList();
        // Lista vazia significaria "sem filtro" na busca por nome: aqui é ninguém.
        if (candidates.Count == 0) return Array.Empty<WalletRecipient>();
        var users = await _users.SearchByDisplayNameAsync(query?.Trim(), candidates, 40, ct);

        var result = new List<WalletRecipient>(users.Count);
        foreach (var user in users)
        {
            if (await _blocks.ExistsAsync(user.Id, userId, ct)) continue;
            result.Add(new WalletRecipient(user.Id, user.DisplayName, residents.Contains(user.Id)));
            if (result.Count == 20) break;
        }

        return result;
    }

    /// <summary>Envia Aratá para outro membro do território. Sem saldo, 409; repetir a mesma chave não envia de novo.</summary>
    public async Task<CommunityResult<WalletEntryView>> TransferAsync(Guid userId, TransferInput input, CancellationToken ct)
    {
        if (input.Amount is < 1 or > CommunityCurrency.MaxTransfer)
            return CommunityResult<WalletEntryView>.Fail(CommunityError.Invalid, $"Amount must be between 1 and {CommunityCurrency.MaxTransfer}.");
        if (input.Note is { Length: > CommunityCurrency.MaxNoteLength } || input.IdempotencyKey is { Length: > CommunityCurrency.MaxIdempotencyKeyLength })
            return CommunityResult<WalletEntryView>.Fail(CommunityError.Invalid, "Note or key is too long.");
        if (input.ToUserId == userId)
            return CommunityResult<WalletEntryView>.Fail(CommunityError.Invalid, "You cannot send to yourself.");
        if (!await IsMemberAsync(userId, input.TerritoryId, ct))
            return CommunityResult<WalletEntryView>.Fail(CommunityError.Forbidden, "Only members have a wallet in this territory.");
        if (!await IsMemberAsync(input.ToUserId, input.TerritoryId, ct) ||
            await _blocks.ExistsAsync(input.ToUserId, userId, ct) ||
            await _blocks.ExistsAsync(userId, input.ToUserId, ct))
            return CommunityResult<WalletEntryView>.Fail(CommunityError.NotFound, "Recipient not found in this territory.");

        var now = DateTime.UtcNow;
        var operationId = Guid.NewGuid();
        var debit = new CommunityLedgerEntry(Guid.NewGuid(), input.TerritoryId, userId, -input.Amount, LedgerEntryKind.Transfer,
            operationId, input.ToUserId, input.Note, input.IdempotencyKey, now);
        var credit = new CommunityLedgerEntry(Guid.NewGuid(), input.TerritoryId, input.ToUserId, input.Amount, LedgerEntryKind.Transfer,
            operationId, userId, input.Note, null, now);

        var write = await _wallets.TryTransferAsync(debit, credit, ct);
        switch (write.Outcome)
        {
            case WalletWriteOutcome.InsufficientBalance:
                return CommunityResult<WalletEntryView>.Fail(CommunityError.Conflict, "Insufficient balance.");
            case WalletWriteOutcome.Duplicate:
                return CommunityResult<WalletEntryView>.Ok(await ViewAsync(write.Entry!, ct));
        }

        var me = await _users.GetByIdAsync(userId, ct);
        await _eventBus.PublishAsync(new WalletNotificationEvent(
            input.ToUserId, WalletNotificationKind.Received, input.TerritoryId, input.Amount, me?.DisplayName ?? "Um vizinho", debit.Note, now), ct);
        return CommunityResult<WalletEntryView>.Ok(await ViewAsync(write.Entry ?? debit, ct));
    }

    /// <summary>
    /// A curadoria dá um crédito comunitário a um membro por uma contribuição, com motivo. Respeita o
    /// teto mensal do território e entra na lista pública de créditos.
    /// </summary>
    public async Task<CommunityResult<WalletCreditView>> CreditAsync(Guid curatorId, CreditInput input, CancellationToken ct)
    {
        var reason = input.Reason?.Trim() ?? string.Empty;
        if (input.Amount is < 1 or > CommunityCurrency.MaxCredit)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, $"Amount must be between 1 and {CommunityCurrency.MaxCredit}.");
        if (reason.Length is < 3 or > CommunityCurrency.MaxNoteLength || input.IdempotencyKey is { Length: > CommunityCurrency.MaxIdempotencyKeyLength })
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, "A reason (3 to 140 characters) is required.");
        if (!await _accessEvaluator.HasCapabilityAsync(curatorId, input.TerritoryId, MembershipCapabilityType.Curator, ct))
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Forbidden, "Only curators give community credits.");
        if (input.ToUserId == curatorId)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, "Curators cannot credit themselves.");
        if (!await IsMemberAsync(input.ToUserId, input.TerritoryId, ct))
            return CommunityResult<WalletCreditView>.Fail(CommunityError.NotFound, "Recipient not found in this territory.");

        var now = DateTime.UtcNow;
        var entry = new CommunityLedgerEntry(Guid.NewGuid(), input.TerritoryId, input.ToUserId, input.Amount, LedgerEntryKind.Credit,
            Guid.NewGuid(), curatorId, reason, input.IdempotencyKey is null ? null : $"credit:{curatorId:N}:{input.IdempotencyKey}", now);
        var write = await _wallets.TryCreditAsync(entry, _options.MonthlyCreditCap, CommunityCurrency.MonthStartUtc(now), ct);
        if (write.Outcome == WalletWriteOutcome.CapReached)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Conflict, "This month's community credit limit has been reached.");

        var saved = write.Entry ?? entry;
        var names = await NamesAsync(new[] { saved.AccountUserId, curatorId }, ct);
        if (write.Outcome == WalletWriteOutcome.Done)
        {
            await _eventBus.PublishAsync(new WalletNotificationEvent(
                saved.AccountUserId, WalletNotificationKind.Credited, input.TerritoryId, saved.Amount,
                names.GetValueOrDefault(curatorId) ?? "a curadoria", saved.Note, now), ct);
        }

        return CommunityResult<WalletCreditView>.Ok(new WalletCreditView(
            saved, names.GetValueOrDefault(saved.AccountUserId) ?? string.Empty, names.GetValueOrDefault(curatorId) ?? string.Empty));
    }

    private async Task<WalletEntryView> ViewAsync(CommunityLedgerEntry entry, CancellationToken ct)
    {
        string? name = null;
        if (entry.CounterpartyUserId is { } other)
            name = (await _users.GetByIdAsync(other, ct))?.DisplayName;
        return new WalletEntryView(entry, name);
    }

    private async Task<bool> IsMemberAsync(Guid userId, Guid territoryId, CancellationToken ct) =>
        await _memberships.GetByUserAndTerritoryAsync(userId, territoryId, ct) is not null;

    private async Task<Dictionary<Guid, string>> NamesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<Guid, string>();
        var users = await _users.ListByIdsAsync(distinct, ct);
        return users.ToDictionary(u => u.Id, u => u.DisplayName);
    }

    private static (int? Skip, int Size) Page(int pageNumber, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        return skip > MaxOffset ? (null, size) : ((int)skip, size);
    }
}
