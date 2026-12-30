using Arah.Application.Events;
using Arah.Application.Interfaces;
using Arah.Domain.Membership;
using Arah.Domain.Wallets;
using Arah.Modules.Moderation.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>
/// Padrões da moeda territorial vindos do deploy (seção "CommunityWallet"). Cada território pode
/// ajustar os seus pela curadoria; sem ajuste, valem estes.
/// </summary>
public sealed class CommunityWalletOptions
{
    public const string SectionName = "CommunityWallet";

    public string CurrencyName { get; set; } = "Aratá";
    public string CurrencySymbol { get; set; } = "A̧";

    /// <summary>Teto de créditos comunitários por território e mês.</summary>
    public long MonthlyCreditCap { get; set; } = 5_000;
    public long MaxTransfer { get; set; } = 10_000;
    public long MaxCredit { get; set; } = 500;
    // Sem valor inicial de propósito: o binder de configuração somaria a lista do deploy à padrão.
    public long[]? TransferPresets { get; set; }
    public long[]? CreditPresets { get; set; }

    public static readonly long[] DefaultTransferPresets = { 20, 50, 80, 120 };
    public static readonly long[] DefaultCreditPresets = { 10, 30, 50, 100 };

    /// <summary>Teto absoluto que nenhum território passa ao se ajustar (proteção do deploy).</summary>
    public long HardMaxAmount { get; set; } = 1_000_000;

    /// <summary>Os padrões como ajustes do território (sem quem ajustou).</summary>
    public CommunityWalletSettings Defaults(Guid territoryId) => new(
        territoryId, CurrencyName, CurrencySymbol, MonthlyCreditCap, MaxTransfer, MaxCredit,
        TransferPresets ?? DefaultTransferPresets, CreditPresets ?? DefaultCreditPresets, DateTime.MinValue, null);
}

/// <summary>O que a curadoria muda na moeda do território.</summary>
public sealed record WalletSettingsInput(
    string CurrencyName,
    string CurrencySymbol,
    long MonthlyCreditCap,
    long MaxTransfer,
    long MaxCredit,
    IReadOnlyList<long>? TransferPresets,
    IReadOnlyList<long>? CreditPresets);

/// <summary>Um lançamento como a pessoa vê: com o nome de quem estava do outro lado.</summary>
public sealed record WalletEntryView(CommunityLedgerEntry Entry, string? CounterpartyName);

public sealed record WalletEntryPage(IReadOnlyList<WalletEntryView> Items, bool HasMore);

/// <summary>Um crédito comunitário na lista pública: para quem e quem deu.</summary>
public sealed record WalletCreditView(CommunityLedgerEntry Entry, string RecipientName, string CuratorName);

public sealed record WalletCreditPage(IReadOnlyList<WalletCreditView> Items, bool HasMore);

/// <summary>Um ajuste das regras da moeda, com o nome de quem mudou.</summary>
public sealed record CurrencyRulesRevisionView(CurrencyRulesRevision Revision, string? CuratorName);

public sealed record CurrencyRulesPage(IReadOnlyList<CurrencyRulesRevisionView> Items, bool HasMore);

/// <summary>A carteira da pessoa no território e o que existe de Aratá ali.</summary>
public sealed record WalletSummary(
    Guid TerritoryId,
    long Balance,
    long InCirculation,
    long CreditedThisMonth,
    bool CanCredit,
    CommunityWalletSettings Settings);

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
    private readonly ICommunityWalletSettingsRepository? _settings;
    private readonly IUnitOfWork? _unitOfWork;

    public CommunityWalletService(
        ICommunityWalletRepository wallets,
        ITerritoryMembershipRepository memberships,
        AccessEvaluator accessEvaluator,
        IUserRepository users,
        IUserBlockRepository blocks,
        IEventBus eventBus,
        CommunityWalletOptions? options = null,
        ICommunityWalletSettingsRepository? settings = null,
        IUnitOfWork? unitOfWork = null)
    {
        _wallets = wallets;
        _memberships = memberships;
        _accessEvaluator = accessEvaluator;
        _users = users;
        _blocks = blocks;
        _eventBus = eventBus;
        _options = options ?? new CommunityWalletOptions();
        _settings = settings;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Os ajustes que valem no território: os da curadoria ou, sem eles, os do deploy.</summary>
    public async Task<CommunityWalletSettings> GetSettingsAsync(Guid territoryId, CancellationToken ct) =>
        (_settings is null ? null : await _settings.GetAsync(territoryId, ct)) ?? _options.Defaults(territoryId);

    /// <summary>A curadoria ajusta nome, símbolo, tetos e atalhos da moeda do território.</summary>
    public async Task<CommunityResult<CommunityWalletSettings>> UpdateSettingsAsync(
        Guid curatorId, Guid territoryId, WalletSettingsInput input, CancellationToken ct)
    {
        if (_settings is null)
            return CommunityResult<CommunityWalletSettings>.Fail(CommunityError.Invalid, "Wallet settings are not available.");
        if (!await _accessEvaluator.HasFullCapabilityAsync(curatorId, territoryId, MembershipCapabilityType.Curator, ct))
            return CommunityResult<CommunityWalletSettings>.Fail(CommunityError.Forbidden, "Only curators adjust the territory currency.");
        var hardMax = Math.Max(1, _options.HardMaxAmount);
        if (input.MonthlyCreditCap > hardMax || input.MaxTransfer > hardMax || input.MaxCredit > hardMax)
            return CommunityResult<CommunityWalletSettings>.Fail(CommunityError.Invalid, $"Amounts must be at most {hardMax}.");

        CommunityWalletSettings settings;
        try
        {
            settings = new CommunityWalletSettings(territoryId, input.CurrencyName, input.CurrencySymbol,
                input.MonthlyCreditCap, input.MaxTransfer, input.MaxCredit,
                input.TransferPresets ?? Array.Empty<long>(), input.CreditPresets ?? Array.Empty<long>(),
                DateTime.UtcNow, curatorId);
        }
        catch (ArgumentException ex)
        {
            return CommunityResult<CommunityWalletSettings>.Fail(CommunityError.Invalid, ex.Message);
        }

        await _settings.SaveAsync(settings, _options.Defaults(territoryId), ct);
        return CommunityResult<CommunityWalletSettings>.Ok(settings);
    }

    /// <summary>O que a curadoria mudou nas regras da moeda, com quem mudou. Qualquer membro vê.</summary>
    public async Task<CommunityResult<CurrencyRulesPage>> ListRulesHistoryAsync(
        Guid userId, Guid territoryId, int pageNumber, int pageSize, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, territoryId, ct))
            return CommunityResult<CurrencyRulesPage>.Fail(CommunityError.Forbidden, "Only members see the currency rules.");
        var (skip, size) = Page(pageNumber, pageSize);
        if (_settings is null || skip is null)
            return CommunityResult<CurrencyRulesPage>.Ok(new CurrencyRulesPage(Array.Empty<CurrencyRulesRevisionView>(), false));

        var revisions = await _settings.ListRevisionsAsync(territoryId, skip.Value, size + 1, ct);
        var page = revisions.Take(size).ToList();
        var names = await NamesAsync(page.Select(r => r.ChangedByUserId), ct);
        return CommunityResult<CurrencyRulesPage>.Ok(new CurrencyRulesPage(
            page.Select(r => new CurrencyRulesRevisionView(r, names.GetValueOrDefault(r.ChangedByUserId))).ToList(),
            revisions.Count > size));
    }

    public async Task<CommunityResult<WalletSummary>> GetSummaryAsync(Guid userId, Guid territoryId, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, territoryId, ct))
            return CommunityResult<WalletSummary>.Fail(CommunityError.Forbidden, "Only members have a wallet in this territory.");

        var now = DateTime.UtcNow;
        var balance = await _wallets.GetBalanceAsync(territoryId, userId, ct);
        var supply = await _wallets.GetSupplyAsync(territoryId, CommunityCurrency.MonthStartUtc(now), ct);
        var canCredit = await _accessEvaluator.HasFullCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, ct);
        var settings = await GetSettingsAsync(territoryId, ct);
        return CommunityResult<WalletSummary>.Ok(new WalletSummary(
            territoryId, balance, supply.InCirculation, supply.CreditedThisMonth, canCredit, settings));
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
        var settings = await GetSettingsAsync(input.TerritoryId, ct);
        if (input.Amount < 1 || input.Amount > settings.MaxTransfer)
            return CommunityResult<WalletEntryView>.Fail(CommunityError.Invalid, $"Amount must be between 1 and {settings.MaxTransfer}.");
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
            input.ToUserId, WalletNotificationKind.Received, input.TerritoryId, input.Amount, me?.DisplayName ?? "Um vizinho", debit.Note, now,
            settings.CurrencyName, settings.CurrencySymbol), ct);
        await CommitNoticesAsync(ct);
        return CommunityResult<WalletEntryView>.Ok(await ViewAsync(write.Entry ?? debit, ct));
    }

    /// <summary>
    /// A curadoria dá um crédito comunitário a um membro por uma contribuição, com motivo. Respeita o
    /// teto mensal do território e entra na lista pública de créditos.
    /// </summary>
    public async Task<CommunityResult<WalletCreditView>> CreditAsync(Guid curatorId, CreditInput input, CancellationToken ct)
    {
        var reason = input.Reason?.Trim() ?? string.Empty;
        var settings = await GetSettingsAsync(input.TerritoryId, ct);
        if (input.Amount < 1 || input.Amount > settings.MaxCredit)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, $"Amount must be between 1 and {settings.MaxCredit}.");
        if (reason.Length is < 3 or > CommunityCurrency.MaxNoteLength || input.IdempotencyKey is { Length: > CommunityCurrency.MaxIdempotencyKeyLength })
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, "A reason (3 to 140 characters) is required.");
        if (!await _accessEvaluator.HasFullCapabilityAsync(curatorId, input.TerritoryId, MembershipCapabilityType.Curator, ct))
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Forbidden, "Only curators give community credits.");
        if (input.ToUserId == curatorId)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Invalid, "Curators cannot credit themselves.");
        if (!await IsMemberAsync(input.ToUserId, input.TerritoryId, ct))
            return CommunityResult<WalletCreditView>.Fail(CommunityError.NotFound, "Recipient not found in this territory.");

        var now = DateTime.UtcNow;
        var entry = new CommunityLedgerEntry(Guid.NewGuid(), input.TerritoryId, input.ToUserId, input.Amount, LedgerEntryKind.Credit,
            Guid.NewGuid(), curatorId, reason, input.IdempotencyKey is null ? null : $"credit:{curatorId:N}:{input.IdempotencyKey}", now);
        var write = await _wallets.TryCreditAsync(entry, settings.MonthlyCreditCap, CommunityCurrency.MonthStartUtc(now), ct);
        if (write.Outcome == WalletWriteOutcome.CapReached)
            return CommunityResult<WalletCreditView>.Fail(CommunityError.Conflict, "This month's community credit limit has been reached.");

        var saved = write.Entry ?? entry;
        var names = await NamesAsync(new[] { saved.AccountUserId, curatorId }, ct);
        if (write.Outcome == WalletWriteOutcome.Done)
        {
            await _eventBus.PublishAsync(new WalletNotificationEvent(
                saved.AccountUserId, WalletNotificationKind.Credited, input.TerritoryId, saved.Amount,
                names.GetValueOrDefault(curatorId) ?? "a curadoria", saved.Note, now,
                settings.CurrencyName, settings.CurrencySymbol), ct);
            await CommitNoticesAsync(ct);
        }

        return CommunityResult<WalletCreditView>.Ok(new WalletCreditView(
            saved, names.GetValueOrDefault(saved.AccountUserId) ?? string.Empty, names.GetValueOrDefault(curatorId) ?? string.Empty));
    }

    /// <summary>
    /// O livro grava na hora (no próprio repositório); o aviso entra no outbox da unidade de trabalho,
    /// que precisa ser confirmada para o aviso não se perder.
    /// </summary>
    private Task CommitNoticesAsync(CancellationToken ct) =>
        _unitOfWork is null ? Task.CompletedTask : _unitOfWork.CommitAsync(ct);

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

    internal static (int? Skip, int Size) Page(int pageNumber, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = ((long)Math.Max(pageNumber, 1) - 1) * size;
        return skip > MaxOffset ? (null, size) : ((int)skip, size);
    }
}
