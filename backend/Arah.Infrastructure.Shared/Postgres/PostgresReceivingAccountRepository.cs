using Arah.Application.Interfaces;
using Arah.Domain.Financial;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Shared.Postgres;

/// <summary>Contas de recebimento ("Receber pelo Arah") no SharedDbContext; o commit vem do IUnitOfWork.</summary>
public sealed class PostgresReceivingAccountRepository : IReceivingAccountRepository
{
    private readonly SharedDbContext _dbContext;

    public PostgresReceivingAccountRepository(SharedDbContext dbContext) => _dbContext = dbContext;

    public async Task<ReceivingAccount?> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.ReceivingAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<ReceivingAccount>> ListByUsersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.ToList();
        var records = await _dbContext.ReceivingAccounts.AsNoTracking().Where(a => ids.Contains(a.UserId)).ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task AddAsync(ReceivingAccount account, CancellationToken cancellationToken)
    {
        _dbContext.ReceivingAccounts.Add(account.ToRecord());
        return Task.CompletedTask;
    }

    public async Task UpdateAsync(ReceivingAccount account, CancellationToken cancellationToken)
    {
        var record = await _dbContext.ReceivingAccounts.FirstOrDefaultAsync(a => a.Id == account.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.HolderName = account.HolderName;
        record.DocumentType = account.DocumentType;
        record.Document = account.Document;
        record.PixKeyType = account.PixKeyType;
        record.PixKey = account.PixKey;
        record.Status = account.Status;
        record.ProviderAccountId = account.ProviderAccountId;
        record.StatusReason = account.StatusReason;
        record.UpdatedAtUtc = account.UpdatedAtUtc;
    }

    public async Task DeleteByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await _dbContext.ReceivingAccounts.Where(a => a.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
