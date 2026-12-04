using Arah.Domain.Fiscal;

namespace Arah.Application.Interfaces;

/// <summary>Cadastro fiscal das lojas (FASE62.a). Grava junto com a unidade de trabalho.</summary>
public interface IMerchantFiscalProfileRepository
{
    Task<MerchantFiscalProfile?> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MerchantFiscalProfile>> ListByStoreIdsAsync(IReadOnlyCollection<Guid> storeIds, CancellationToken cancellationToken);

    /// <summary>Cadastros da pessoa (exportação LGPD e exclusão da conta).</summary>
    Task<IReadOnlyList<MerchantFiscalProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken);

    /// <summary>Fila da conferência, mais antigos primeiro.</summary>
    Task<IReadOnlyList<MerchantFiscalProfile>> ListByStatusAsync(MerchantKycStatus status, int skip, int take, CancellationToken cancellationToken);

    Task AddAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken);

    Task UpdateAsync(MerchantFiscalProfile profile, CancellationToken cancellationToken);

    /// <summary>
    /// Grava a decisão da conferência só se o cadastro ainda está pendente e na versão conferida
    /// (<paramref name="expectedRevision"/>), numa operação só. Devolve se gravou.
    /// </summary>
    Task<bool> TrySaveReviewAsync(MerchantFiscalProfile reviewed, int expectedRevision, CancellationToken cancellationToken);

    Task DeleteByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken);
}
