using Arah.Application.Interfaces;
using Arah.Domain.Fiscal;

namespace Arah.Application.Services.Fiscal;

/// <summary>
/// Gate de venda da FASE62.a: num território com pacote fiscal ativo que exige KYC (ex.: brazil.v1),
/// a loja só publica itens à venda, liga pagamentos e recebe pedidos pagos com o cadastro fiscal
/// aprovado. Sem pacote ativo, nada muda (comércio legado).
/// </summary>
public sealed class MerchantFiscalGate
{
    public const string KycCapability = "kyc";

    public const string BlockedMessage =
        "This territory requires an approved fiscal registration (CPF/CNPJ) before the store can sell.";

    private readonly ITerritoryFiscalPackBindingRepository _bindings;
    private readonly IFiscalPackCatalog _catalog;
    private readonly IMerchantFiscalProfileRepository _profiles;

    public MerchantFiscalGate(
        ITerritoryFiscalPackBindingRepository bindings,
        IFiscalPackCatalog catalog,
        IMerchantFiscalProfileRepository profiles)
    {
        _bindings = bindings;
        _catalog = catalog;
        _profiles = profiles;
    }

    /// <summary>Se o território exige o cadastro fiscal das lojas.</summary>
    public async Task<bool> IsRequiredAsync(Guid territoryId, CancellationToken cancellationToken) =>
        await ActiveKycBindingAsync(territoryId, cancellationToken) is not null;

    /// <summary>Pacote ativo com KYC no território (ou null).</summary>
    public async Task<TerritoryFiscalPackBinding?> ActiveKycBindingAsync(Guid territoryId, CancellationToken cancellationToken)
    {
        var binding = await _bindings.GetByTerritoryIdAsync(territoryId, cancellationToken);
        if (binding is null || !binding.IsActive) return null;
        var pack = _catalog.GetById(binding.PackId);
        return pack is not null && pack.Capabilities.Contains(KycCapability, StringComparer.OrdinalIgnoreCase) ? binding : null;
    }

    /// <summary>Motivo de a loja não poder vender agora, ou null se pode.</summary>
    public async Task<string?> GetBlockReasonAsync(Guid storeId, Guid territoryId, CancellationToken cancellationToken)
    {
        if (!await IsRequiredAsync(territoryId, cancellationToken)) return null;
        var profile = await _profiles.GetByStoreIdAsync(storeId, cancellationToken);
        return profile is { IsApproved: true } ? null : BlockedMessage;
    }

    /// <summary>Lojas, entre as dadas, que não podem vender agora (para o checkout de várias lojas).</summary>
    public async Task<IReadOnlySet<Guid>> BlockedStoresAsync(
        IReadOnlyCollection<(Guid StoreId, Guid TerritoryId)> stores,
        CancellationToken cancellationToken)
    {
        var blocked = new HashSet<Guid>();
        var requiring = new List<Guid>();
        foreach (var territoryGroup in stores.GroupBy(s => s.TerritoryId))
        {
            if (await IsRequiredAsync(territoryGroup.Key, cancellationToken))
                requiring.AddRange(territoryGroup.Select(s => s.StoreId));
        }

        if (requiring.Count == 0) return blocked;
        var approved = (await _profiles.ListByStoreIdsAsync(requiring, cancellationToken))
            .Where(p => p.IsApproved)
            .Select(p => p.StoreId)
            .ToHashSet();
        foreach (var storeId in requiring.Where(id => !approved.Contains(id))) blocked.Add(storeId);
        return blocked;
    }
}
