using Arah.Application.Interfaces;
using Arah.Domain.Fiscal;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryMerchantFiscalProfileRepository : IMerchantFiscalProfileRepository
{
    private readonly InMemoryDataStore _store;

    public InMemoryMerchantFiscalProfileRepository(InMemoryDataStore store) => _store = store;

    private List<MerchantFiscalProfile> Profiles => _store.MerchantFiscalProfiles;

    public Task<MerchantFiscalProfile?> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken)
    {
        lock (Profiles) return Task.FromResult(Profiles.FirstOrDefault(p => p.StoreId == storeId));
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByStoreIdsAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken)
    {
        lock (Profiles) return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles.Where(p => storeIds.Contains(p.StoreId)).ToList());
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (Profiles) return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles.Where(p => p.OwnerUserId == ownerUserId).ToList());
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByStatusAsync(MerchantKycStatus status, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles
                .Where(p => p.KycStatus == status)
                .OrderBy(p => p.SubmittedAtUtc)
                .Skip(skip)
                .Take(take)
                .ToList());
        }
    }

    public Task AddAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            if (Profiles.Any(p => p.StoreId == profile.StoreId))
                throw new InvalidOperationException($"Store {profile.StoreId} already has a fiscal profile.");
            Profiles.Add(profile);
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            var index = Profiles.FindIndex(p => p.StoreId == profile.StoreId);
            if (index < 0) throw new InvalidOperationException($"Fiscal profile for store {profile.StoreId} not found.");
            Profiles[index] = profile;
        }

        return Task.CompletedTask;
    }

    public Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (Profiles) Profiles.RemoveAll(p => p.OwnerUserId == ownerUserId);
        return Task.CompletedTask;
    }
}
