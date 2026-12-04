using Arah.Application.Interfaces;
using Arah.Domain.Fiscal;

namespace Arah.Infrastructure.InMemory;

public sealed class InMemoryMerchantFiscalProfileRepository : IMerchantFiscalProfileRepository
{
    private readonly InMemoryDataStore _store;

    public InMemoryMerchantFiscalProfileRepository(InMemoryDataStore store) => _store = store;

    private List<MerchantFiscalProfile> Profiles => _store.MerchantFiscalProfiles;

    /// <summary>
    /// Cópia solta: quem lê muda a própria cópia e só grava pelo Update/TrySaveReview (como no
    /// Postgres), sem mexer no que outro pedido está conferindo.
    /// </summary>
    private static MerchantFiscalProfile Copy(MerchantFiscalProfile p) => new(
        p.StoreId, p.TerritoryId, p.OwnerUserId, p.TaxIdType, p.TaxId, p.LegalName, p.MunicipalityIbge, p.TaxRegime, p.Cnae,
        p.KycStatus, p.ReviewNote, p.SubmittedAtUtc, p.ReviewedAtUtc, p.ReviewedByUserId, p.Revision);

    public Task<MerchantFiscalProfile?> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            var found = Profiles.FirstOrDefault(p => p.StoreId == storeId);
            return Task.FromResult(found is null ? null : Copy(found));
        }
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByStoreIdsAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken)
    {
        lock (Profiles) return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles.Where(p => storeIds.Contains(p.StoreId)).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (Profiles) return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles.Where(p => p.OwnerUserId == ownerUserId).Select(Copy).ToList());
    }

    public Task<IReadOnlyList<MerchantFiscalProfile>> ListByStatusAsync(MerchantKycStatus status, int skip, int take, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            return Task.FromResult<IReadOnlyList<MerchantFiscalProfile>>(Profiles
                .Where(p => p.KycStatus == status)
                .OrderBy(p => p.SubmittedAtUtc)
                .ThenBy(p => p.StoreId)
                .Skip(skip)
                .Take(take)
                .Select(Copy)
                .ToList());
        }
    }

    public Task AddAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            if (Profiles.Any(p => p.StoreId == profile.StoreId))
                throw new InvalidOperationException($"Store {profile.StoreId} already has a fiscal profile.");
            Profiles.Add(Copy(profile));
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            var index = Profiles.FindIndex(p => p.StoreId == profile.StoreId);
            if (index < 0) throw new InvalidOperationException($"Fiscal profile for store {profile.StoreId} not found.");
            Profiles[index] = Copy(profile);
        }

        return Task.CompletedTask;
    }

    public Task<bool> TrySaveReviewAsync(MerchantFiscalProfile reviewed, int expectedRevision, CancellationToken cancellationToken)
    {
        lock (Profiles)
        {
            var index = Profiles.FindIndex(p => p.StoreId == reviewed.StoreId);
            if (index < 0) return Task.FromResult(false);
            var current = Profiles[index];
            if (current.Revision != expectedRevision || current.KycStatus != MerchantKycStatus.Pending) return Task.FromResult(false);
            Profiles[index] = Copy(reviewed);
            return Task.FromResult(true);
        }
    }

    public Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        lock (Profiles) Profiles.RemoveAll(p => p.OwnerUserId == ownerUserId);
        return Task.CompletedTask;
    }
}
