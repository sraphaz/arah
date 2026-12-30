using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Domain.Wallets;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>
/// Livro da carteira territorial no Postgres. Envio e crédito rodam numa transação com trava
/// consultiva (pg_advisory_xact_lock): da carteira de quem envia, da caixa comum ou dos créditos do território.
/// O índice único (AccountUserId, IdempotencyKey) é a garantia final contra lançamento repetido.
/// </summary>
public sealed class PostgresCommunityWalletRepository : ICommunityWalletRepository, ICommunityFundRepository, ICommunityWalletSettingsRepository
{
    /// <summary>A regra vai pelo nome: o histórico continua legível se a ordem do enum mudar.</summary>
    private static readonly JsonSerializerOptions RevisionJson = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly SharedDbContext _dbContext;

    public PostgresCommunityWalletRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public Task<long> GetBalanceAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken) =>
        _dbContext.CommunityLedgerEntries
            .Where(e => e.TerritoryId == territoryId && e.AccountUserId == userId)
            .SumAsync(e => e.Amount, cancellationToken);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesAsync(Guid territoryId, Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        QueryAsync(_dbContext.CommunityLedgerEntries.Where(e => e.TerritoryId == territoryId && e.AccountUserId == userId), skip, take, cancellationToken);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListEntriesByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken) =>
        QueryAsync(_dbContext.CommunityLedgerEntries.Where(e => e.AccountUserId == userId), skip, take, cancellationToken);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListCreditsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken) =>
        QueryAsync(_dbContext.CommunityLedgerEntries.Where(e => e.TerritoryId == territoryId && e.Kind == LedgerEntryKind.Credit), skip, take, cancellationToken);

    public Task<WalletWrite> TryTransferAsync(CommunityLedgerEntry debit, CommunityLedgerEntry credit, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            await LockWalletAsync(debit, cancellationToken);
            var existing = await ExistingAsync(debit, cancellationToken);
            if (existing is not null) return new WalletWrite(WalletWriteOutcome.Duplicate, existing);

            var balance = await GetBalanceAsync(debit.TerritoryId, debit.AccountUserId, cancellationToken);
            if (balance + debit.Amount < 0) return new WalletWrite(WalletWriteOutcome.InsufficientBalance, null);

            await InsertAsync(debit, cancellationToken);
            await InsertAsync(credit, cancellationToken);
            return new WalletWrite(WalletWriteOutcome.Done, debit);
        }, cancellationToken);

    public Task<WalletWrite> TryCreditAsync(CommunityLedgerEntry credit, long monthlyCap, DateTime monthStartUtc, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            await LockAsync($"credits:{credit.TerritoryId:N}", cancellationToken);
            var existing = await ExistingAsync(credit, cancellationToken);
            if (existing is not null) return new WalletWrite(WalletWriteOutcome.Duplicate, existing);

            var credited = await CreditedSinceAsync(credit.TerritoryId, monthStartUtc, cancellationToken);
            if (credited + credit.Amount > monthlyCap) return new WalletWrite(WalletWriteOutcome.CapReached, null);

            await InsertAsync(credit, cancellationToken);
            return new WalletWrite(WalletWriteOutcome.Done, credit);
        }, cancellationToken);

    public async Task<CurrencySupply> GetSupplyAsync(Guid territoryId, DateTime monthStartUtc, CancellationToken cancellationToken)
    {
        // Envios e a caixa comum só mudam a moeda de lugar: o que existe é o que nasceu menos estornos.
        var inCirculation = await _dbContext.CommunityLedgerEntries
            .Where(e => e.TerritoryId == territoryId && (e.Kind == LedgerEntryKind.Credit || e.Kind == LedgerEntryKind.Reversal))
            .SumAsync(e => e.Amount, cancellationToken);
        return new CurrencySupply(inCirculation, await CreditedSinceAsync(territoryId, monthStartUtc, cancellationToken));
    }

    public async Task<long> GetFundBalanceAsync(Guid territoryId, CancellationToken cancellationToken) =>
        -await FundEntries(territoryId).SumAsync(e => e.Amount, cancellationToken);

    public Task<IReadOnlyList<CommunityLedgerEntry>> ListFundEntriesAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken) =>
        QueryAsync(FundEntries(territoryId), skip, take, cancellationToken);

    public Task<WalletWrite> TryContributeAsync(CommunityLedgerEntry contribution, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            // A mesma trava do envio: enviar e contribuir ao mesmo tempo não gastam o mesmo saldo.
            await LockWalletAsync(contribution, cancellationToken);
            return await InsertIfCoveredAsync(
                contribution, () => GetBalanceAsync(contribution.TerritoryId, contribution.AccountUserId, cancellationToken), cancellationToken);
        }, cancellationToken);

    public Task<WalletWrite> TryAllocateAsync(CommunityLedgerEntry allocation, CancellationToken cancellationToken) =>
        InTransactionAsync(async () =>
        {
            await LockAsync($"fund:{allocation.TerritoryId:N}", cancellationToken);
            return await InsertIfCoveredAsync(
                allocation, () => GetFundBalanceAsync(allocation.TerritoryId, cancellationToken), cancellationToken);
        }, cancellationToken);

    /// <summary>Grava uma vez só, e se o saldo de onde a moeda sai cobrir o valor.</summary>
    private async Task<WalletWrite> InsertIfCoveredAsync(CommunityLedgerEntry entry, Func<Task<long>> available, CancellationToken cancellationToken)
    {
        var existing = await ExistingAsync(entry, cancellationToken);
        // O mesmo lançamento já gravado: a confirmação se perdeu e a gravação está sendo repetida.
        if (existing?.Id == entry.Id) return new WalletWrite(WalletWriteOutcome.Done, existing);
        if (existing is not null) return new WalletWrite(WalletWriteOutcome.Duplicate, existing);
        if (await available() < Math.Abs(entry.Amount)) return new WalletWrite(WalletWriteOutcome.InsufficientBalance, null);

        await InsertAsync(entry, cancellationToken);
        return new WalletWrite(WalletWriteOutcome.Done, entry);
    }

    private IQueryable<CommunityLedgerEntryRecord> FundEntries(Guid territoryId) =>
        _dbContext.CommunityLedgerEntries.Where(e => e.TerritoryId == territoryId &&
            (e.Kind == LedgerEntryKind.FundContribution || e.Kind == LedgerEntryKind.FundAllocation));

    private Task LockWalletAsync(CommunityLedgerEntry entry, CancellationToken cancellationToken) =>
        LockAsync($"wallet:{entry.TerritoryId:N}:{entry.AccountUserId:N}", cancellationToken);

    private Task<long> CreditedSinceAsync(Guid territoryId, DateTime fromUtc, CancellationToken cancellationToken) =>
        _dbContext.CommunityLedgerEntries
            .Where(e => e.TerritoryId == territoryId && e.Kind == LedgerEntryKind.Credit && e.CreatedAtUtc >= fromUtc)
            .SumAsync(e => e.Amount, cancellationToken);

    private async Task<CommunityLedgerEntry?> ExistingAsync(CommunityLedgerEntry entry, CancellationToken cancellationToken)
    {
        var record = await _dbContext.CommunityLedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entry.Id ||
                (entry.IdempotencyKey != null && e.AccountUserId == entry.AccountUserId && e.IdempotencyKey == entry.IdempotencyKey), cancellationToken);
        return record?.ToDomain();
    }

    private async Task LockAsync(string key, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

    private async Task InsertAsync(CommunityLedgerEntry e, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO community_ledger_entries ("Id", "TerritoryId", "AccountUserId", "Amount", "Kind", "OperationId",
                "CounterpartyUserId", "Note", "IdempotencyKey", "CreatedAtUtc")
            VALUES ({e.Id}, {e.TerritoryId}, {e.AccountUserId}, {e.Amount}, {(int)e.Kind}, {e.OperationId},
                {e.CounterpartyUserId}, {e.Note}, {e.IdempotencyKey}, {e.CreatedAtUtc})
            """,
            cancellationToken);

    private async Task<WalletWrite> InTransactionAsync(Func<Task<WalletWrite>> work, CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            var write = await work();
            if (write.Outcome == WalletWriteOutcome.Done)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return write;
        });
    }

    private static async Task<IReadOnlyList<CommunityLedgerEntry>> QueryAsync(
        IQueryable<CommunityLedgerEntryRecord> query,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var records = await query
            .AsNoTracking()
            .OrderByDescending(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<CommunityWalletSettings?> GetAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.CommunityWalletSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TerritoryId == territoryId, cancellationToken);
        return record is null ? null : new CommunityWalletSettings(
            record.TerritoryId, record.CurrencyName, record.CurrencySymbol, record.MonthlyCreditCap,
            record.MaxTransfer, record.MaxCredit, ParsePresets(record.TransferPresets), ParsePresets(record.CreditPresets),
            DateTime.SpecifyKind(record.UpdatedAtUtc, DateTimeKind.Utc), record.UpdatedByUserId);
    }

    public Task SaveAsync(CommunityWalletSettings settings, CommunityWalletSettings defaults, CancellationToken cancellationToken)
    {
        var done = new WalletWrite(WalletWriteOutcome.Done, null);
        var revisionId = Guid.NewGuid();
        return InTransactionAsync(async () =>
        {
            // Dois ajustes ao mesmo tempo: o segundo compara com o que o primeiro gravou.
            await LockAsync($"wallet-settings:{settings.TerritoryId:N}", cancellationToken);
            // A confirmação se perdeu e a gravação está sendo repetida: não passa por cima de um ajuste mais novo.
            if (await _dbContext.CommunityWalletSettingsRevisions.AnyAsync(r => r.Id == revisionId, cancellationToken)) return done;

            var current = await GetAsync(settings.TerritoryId, cancellationToken);
            var revision = CurrencyRulesRevision.Between(revisionId, current ?? defaults, settings);
            if (current is not null && revision is null) return done;

            await UpsertSettingsAsync(settings, cancellationToken);
            if (revision is not null) await InsertRevisionAsync(revision, cancellationToken);
            return done;
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<CurrencyRulesRevision>> ListRevisionsAsync(Guid territoryId, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.CommunityWalletSettingsRevisions
            .AsNoTracking()
            .Where(r => r.TerritoryId == territoryId)
            .OrderByDescending(r => r.ChangedAtUtc)
            .ThenBy(r => r.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => new CurrencyRulesRevision(
            r.Id, r.TerritoryId, r.ChangedByUserId, DateTime.SpecifyKind(r.ChangedAtUtc, DateTimeKind.Utc),
            JsonSerializer.Deserialize<List<CurrencyRuleChange>>(r.ChangesJson, RevisionJson) ?? new List<CurrencyRuleChange>())).ToList();
    }

    private async Task UpsertSettingsAsync(CommunityWalletSettings s, CancellationToken cancellationToken)
    {
        var (transferPresets, creditPresets) = (string.Join(',', s.TransferPresets), string.Join(',', s.CreditPresets));
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO community_wallet_settings ("TerritoryId", "CurrencyName", "CurrencySymbol", "MonthlyCreditCap",
                "MaxTransfer", "MaxCredit", "TransferPresets", "CreditPresets", "UpdatedAtUtc", "UpdatedByUserId")
            VALUES ({s.TerritoryId}, {s.CurrencyName}, {s.CurrencySymbol}, {s.MonthlyCreditCap},
                {s.MaxTransfer}, {s.MaxCredit}, {transferPresets}, {creditPresets}, {s.UpdatedAtUtc}, {s.UpdatedByUserId})
            ON CONFLICT ("TerritoryId") DO UPDATE SET
                "CurrencyName" = EXCLUDED."CurrencyName", "CurrencySymbol" = EXCLUDED."CurrencySymbol",
                "MonthlyCreditCap" = EXCLUDED."MonthlyCreditCap", "MaxTransfer" = EXCLUDED."MaxTransfer",
                "MaxCredit" = EXCLUDED."MaxCredit", "TransferPresets" = EXCLUDED."TransferPresets",
                "CreditPresets" = EXCLUDED."CreditPresets", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc",
                "UpdatedByUserId" = EXCLUDED."UpdatedByUserId"
            """,
            cancellationToken);
    }

    private async Task InsertRevisionAsync(CurrencyRulesRevision r, CancellationToken cancellationToken)
    {
        var changes = JsonSerializer.Serialize(r.Changes, RevisionJson);
        // A hora é a do banco, dentro da trava: a ordem do histórico é a ordem em que os ajustes valeram.
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO community_wallet_settings_revisions ("Id", "TerritoryId", "ChangedByUserId", "ChangedAtUtc", "ChangesJson")
            VALUES ({r.Id}, {r.TerritoryId}, {r.ChangedByUserId}, clock_timestamp(), {changes})
            """,
            cancellationToken);
    }

    private static IReadOnlyList<long> ParsePresets(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Array.Empty<long>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(v => long.TryParse(v, out var n) ? n : 0)
                .Where(n => n > 0)
                .ToList();
}
