using Arah.Application.Interfaces;
using Arah.Domain.Fiscal;
using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

/// <summary>Cadastro fiscal das lojas no Postgres; grava no commit da unidade de trabalho.</summary>
public sealed class PostgresMerchantFiscalProfileRepository : IMerchantFiscalProfileRepository
{
    private readonly ArahDbContext _dbContext;

    public PostgresMerchantFiscalProfileRepository(ArahDbContext dbContext) => _dbContext = dbContext;

    public async Task<MerchantFiscalProfile?> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken)
    {
        var record = await _dbContext.MerchantFiscalProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.StoreId == storeId, cancellationToken);
        return record?.ToDomain();
    }

    public async Task<IReadOnlyList<MerchantFiscalProfile>> ListByStoreIdsAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken)
    {
        if (storeIds.Count == 0) return Array.Empty<MerchantFiscalProfile>();
        var records = await _dbContext.MerchantFiscalProfiles.AsNoTracking()
            .Where(p => storeIds.Contains(p.StoreId))
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<MerchantFiscalProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        var records = await _dbContext.MerchantFiscalProfiles.AsNoTracking()
            .Where(p => p.OwnerUserId == ownerUserId)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<MerchantFiscalProfile>> ListByStatusAsync(MerchantKycStatus status, int skip, int take, CancellationToken cancellationToken)
    {
        var records = await _dbContext.MerchantFiscalProfiles.AsNoTracking()
            .Where(p => p.KycStatus == (int)status)
            .OrderBy(p => p.SubmittedAtUtc)
            .ThenBy(p => p.StoreId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return records.Select(r => r.ToDomain()).ToList();
    }

    public Task AddAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        var record = new MerchantFiscalProfileRecord();
        profile.CopyTo(record);
        _dbContext.MerchantFiscalProfiles.Add(record);
        return Task.CompletedTask;
    }

    public async Task UpdateAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        var record = await _dbContext.MerchantFiscalProfiles.FirstOrDefaultAsync(p => p.StoreId == profile.StoreId, cancellationToken)
            ?? throw new InvalidOperationException($"Fiscal profile for store {profile.StoreId} not found.");
        profile.CopyTo(record);
    }

    public async Task<bool> TrySaveReviewAsync(MerchantFiscalProfile reviewed, int expectedRevision, CancellationToken cancellationToken)
    {
        // Um UPDATE condicional: a versão e a situação conferidas e a decisão na mesma instrução.
        var pending = (int)MerchantKycStatus.Pending;
        var updated = await _dbContext.MerchantFiscalProfiles
            .Where(p => p.StoreId == reviewed.StoreId && p.Revision == expectedRevision && p.KycStatus == pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.KycStatus, (int)reviewed.KycStatus)
                .SetProperty(p => p.ReviewNote, reviewed.ReviewNote)
                .SetProperty(p => p.ReviewedAtUtc, reviewed.ReviewedAtUtc)
                .SetProperty(p => p.ReviewedByUserId, reviewed.ReviewedByUserId), cancellationToken);
        return updated == 1;
    }

    public async Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken) =>
        await _dbContext.MerchantFiscalProfiles.Where(p => p.OwnerUserId == ownerUserId).ExecuteDeleteAsync(cancellationToken);
}
