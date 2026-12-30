using Arah.Application.Interfaces;
using Arah.Domain.Wallets;

namespace Arah.Infrastructure.Shared.InMemory;

/// <summary>Livro da carteira territorial em memória. Uma trava só: saldo, teto e chave conferidos juntos.</summary>
public sealed class InMemoryCommunityWalletRepository : ICommunityWalletRepository, ICommunityFundRepository, ICommunityWalletSettingsRepository
{
    private readonly InMemorySharedStore _store;

    public InMemoryCommunityWalletRepository(InMemorySharedStore store) => _store = store;

    private List<CommunityLedgerEntry> Ledger => _store.CommunityLedger;

    public Task<long> GetBalanceAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        lock (Ledger)
        {
            return Task.FromResult(Balance(territoryId, userId));
        }
    }

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        Query(e => e.TerritoryId == territoryId && e.AccountUserId == userId, skip, take);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        Query(e => e.AccountUserId == userId, skip, take);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListCreditsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken) =>
        Query(e => e.TerritoryId == territoryId && e.Kind == LedgerEntryKind.Credit, skip, take);

    public Task<WalletWrite> TryTransferAsync(CommunityLedgerEntry debit, CommunityLedgerEntry credit, CancellationToken cancellationToken)
    {
        lock (Ledger)
        {
            var existing = Existing(debit);
            if (existing is not null) return Task.FromResult(new WalletWrite(WalletWriteOutcome.Duplicate, existing));
            if (Balance(debit.TerritoryId, debit.AccountUserId) + debit.Amount < 0)
                return Task.FromResult(new WalletWrite(WalletWriteOutcome.InsufficientBalance, null));
            Ledger.Add(debit);
            Ledger.Add(credit);
            return Task.FromResult(new WalletWrite(WalletWriteOutcome.Done, debit));
        }
    }

    public Task<WalletWrite> TryCreditAsync(CommunityLedgerEntry credit, long monthlyCap, DateTime monthStartUtc, CancellationToken cancellationToken)
    {
        lock (Ledger)
        {
            var existing = Existing(credit);
            if (existing is not null) return Task.FromResult(new WalletWrite(WalletWriteOutcome.Duplicate, existing));
            if (CreditedSince(credit.TerritoryId, monthStartUtc) + credit.Amount > monthlyCap)
                return Task.FromResult(new WalletWrite(WalletWriteOutcome.CapReached, null));
            Ledger.Add(credit);
            return Task.FromResult(new WalletWrite(WalletWriteOutcome.Done, credit));
        }
    }

    public Task<CurrencySupply> GetSupplyAsync(Guid territoryId, DateTime monthStartUtc, CancellationToken cancellationToken)
    {
        lock (Ledger)
        {
            var inCirculation = Ledger.Where(e => e.TerritoryId == territoryId && e.Kind is (LedgerEntryKind.Credit or LedgerEntryKind.Reversal)).Sum(e => e.Amount);
            return Task.FromResult(new CurrencySupply(inCirculation, CreditedSince(territoryId, monthStartUtc)));
        }
    }

    public Task<long> GetFundBalanceAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        lock (Ledger)
        {
            return Task.FromResult(FundBalance(territoryId));
        }
    }

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListFundEntriesAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken) =>
        Query(e => IsFundEntry(e, territoryId), skip, take);

    public Task<WalletWrite> TryContributeAsync(CommunityLedgerEntry contribution, CancellationToken cancellationToken) =>
        AddIfCovered(contribution, () => Balance(contribution.TerritoryId, contribution.AccountUserId));

    public Task<WalletWrite> TryAllocateAsync(CommunityLedgerEntry allocation, CancellationToken cancellationToken) =>
        AddIfCovered(allocation, () => FundBalance(allocation.TerritoryId));

    private Task<WalletWrite> AddIfCovered(CommunityLedgerEntry entry, Func<long> available)
    {
        lock (Ledger)
        {
            var existing = Existing(entry);
            if (existing is not null) return Task.FromResult(new WalletWrite(WalletWriteOutcome.Duplicate, existing));
            if (available() < Math.Abs(entry.Amount))
                return Task.FromResult(new WalletWrite(WalletWriteOutcome.InsufficientBalance, null));
            Ledger.Add(entry);
            return Task.FromResult(new WalletWrite(WalletWriteOutcome.Done, entry));
        }
    }

    private long FundBalance(Guid territoryId) => Ledger.Where(e => IsFundEntry(e, territoryId)).Sum(CommunityFund.ChangeOf);

    private static bool IsFundEntry(CommunityLedgerEntry e, Guid territoryId) =>
        e.TerritoryId == territoryId && e.Kind is (LedgerEntryKind.FundContribution or LedgerEntryKind.FundAllocation);

    private long Balance(Guid territoryId, Guid userId) =>
        Ledger.Where(e => e.TerritoryId == territoryId && e.AccountUserId == userId).Sum(e => e.Amount);

    private long CreditedSince(Guid territoryId, DateTime fromUtc) =>
        Ledger.Where(e => e.TerritoryId == territoryId && e.Kind == LedgerEntryKind.Credit && e.CreatedAtUtc >= fromUtc).Sum(e => e.Amount);

    private CommunityLedgerEntry? Existing(CommunityLedgerEntry entry) =>
        entry.IdempotencyKey is null
            ? null
            : Ledger.FirstOrDefault(e => e.AccountUserId == entry.AccountUserId && e.IdempotencyKey == entry.IdempotencyKey);

    private Task<IReadOnlyList<CommunityLedgerEntry>> Query(Func<CommunityLedgerEntry, bool> where, int skip, int take)
    {
        lock (Ledger)
        {
            IReadOnlyList<CommunityLedgerEntry> list = Ledger
                .Where(where)
                .OrderByDescending(e => e.CreatedAtUtc)
                .ThenBy(e => e.Id)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<CommunityWalletSettings?> GetAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        lock (_store.CommunityWalletSettings)
        {
            return Task.FromResult(_store.CommunityWalletSettings.GetValueOrDefault(territoryId));
        }
    }

    public Task SaveAsync(CommunityWalletSettings settings, CommunityWalletSettings defaults, CancellationToken cancellationToken)
    {
        lock (_store.CommunityWalletSettings)
        {
            var before = _store.CommunityWalletSettings.GetValueOrDefault(settings.TerritoryId) ?? defaults;
            _store.CommunityWalletSettings[settings.TerritoryId] = settings;
            if (CurrencyRulesRevision.Between(Guid.NewGuid(), before, settings) is { } revision) _store.CurrencyRulesRevisions.Add(revision);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CurrencyRulesRevision>> ListRevisionsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken)
    {
        lock (_store.CommunityWalletSettings)
        {
            // A lista só cresce: do fim para o começo é da mais recente para a mais antiga.
            IReadOnlyList<CurrencyRulesRevision> list = _store.CurrencyRulesRevisions
                .Where(r => r.TerritoryId == territoryId)
                .Reverse()
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }
    }
}
