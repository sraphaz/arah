using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Modules.Marketplace.Application.Interfaces;
using Arah.Modules.Marketplace.Domain;
using Arah.Domain.Membership;

namespace Arah.Application.Services;

public sealed class StoreService
{
    private readonly IStoreRepository _storeRepository;
    private readonly IUserRepository _userRepository;
    private readonly AccessEvaluator _accessEvaluator;
    private readonly MembershipAccessRules _accessRules;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CacheInvalidationService? _cacheInvalidation;
    private readonly Arah.Application.Services.Fiscal.MerchantFiscalGate? _fiscalGate;
    private readonly TerritoryFeatureFlagGuard? _featureGuard;

    public StoreService(
        IStoreRepository storeRepository,
        IUserRepository userRepository,
        AccessEvaluator accessEvaluator,
        MembershipAccessRules accessRules,
        IUnitOfWork unitOfWork,
        CacheInvalidationService? cacheInvalidation = null,
        Arah.Application.Services.Fiscal.MerchantFiscalGate? fiscalGate = null,
        TerritoryFeatureFlagGuard? featureGuard = null)
    {
        _storeRepository = storeRepository;
        _userRepository = userRepository;
        _accessEvaluator = accessEvaluator;
        _accessRules = accessRules;
        _unitOfWork = unitOfWork;
        _cacheInvalidation = cacheInvalidation;
        _fiscalGate = fiscalGate;
        _featureGuard = featureGuard;
    }

    public async Task<Result<Store>> UpsertMyStoreAsync(
        Guid territoryId,
        Guid userId,
        string displayName,
        string? description,
        StoreContactVisibility contactVisibility,
        string? phone,
        string? whatsapp,
        string? email,
        string? instagram,
        string? website,
        string? preferredContactMethod,
        CancellationToken cancellationToken)
    {
        // Verificar aceite de políticas obrigatórias
        var policiesResult = await _accessEvaluator.HasAcceptedRequiredPoliciesAsync(userId, cancellationToken);
        if (policiesResult.IsFailure || !policiesResult.Value)
        {
            var pendingPolicies = await _accessEvaluator.GetPendingPoliciesAsync(userId, cancellationToken);
            var errorMessage = "You must accept the required terms of service and privacy policies before creating stores.";
            if (pendingPolicies is not null && !pendingPolicies.IsEmpty)
            {
                var pendingTermsCount = pendingPolicies.RequiredTerms.Count;
                var pendingPoliciesCount = pendingPolicies.RequiredPrivacyPolicies.Count;
                if (pendingTermsCount > 0 || pendingPoliciesCount > 0)
                {
                    errorMessage = $"You must accept {pendingTermsCount + pendingPoliciesCount} required policy(ies) before creating stores.";
                }
            }
            return Result<Store>.Failure(errorMessage);
        }

        // Verificar regras de marketplace
        if (!await _accessRules.CanCreateStoreOrItemInMarketplaceAsync(userId, territoryId, cancellationToken)
            && !await _accessRules.OptInToMarketplaceAsync(userId, territoryId, cancellationToken))
        {
            // Verificar se é Curator (pode gerenciar stores de outros)
            var isCurator = await _accessEvaluator.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken);
            if (!isCurator)
            {
                return Result<Store>.Failure("Only confirmed residents (marketplace enabled + opt-in) or curators can manage stores.");
            }
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Result<Store>.Failure("Display name is required.");
        }

        var existing = await _storeRepository.GetByOwnerAsync(territoryId, userId, cancellationToken);
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            var store = new Store(
                Guid.NewGuid(),
                territoryId,
                userId,
                displayName,
                description,
                StoreStatus.Active,
                false,
                contactVisibility,
                phone,
                whatsapp,
                email,
                instagram,
                website,
                preferredContactMethod,
                now,
                now);

            await _storeRepository.AddAsync(store, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            
            // Invalidar cache de store
            _cacheInvalidation?.InvalidateStoreCache(territoryId, store.Id);
            
            return Result<Store>.Success(store);
        }

        existing.UpdateDetails(
            displayName,
            description,
            contactVisibility,
            phone,
            whatsapp,
            email,
            instagram,
            website,
            preferredContactMethod,
            now);

        await _storeRepository.UpdateAsync(existing, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        
        // Invalidar cache de store
        _cacheInvalidation?.InvalidateStoreCache(territoryId, existing.Id);
        
        return Result<Store>.Success(existing);
    }

    public Task<Store?> GetMyStoreAsync(Guid territoryId, Guid userId, CancellationToken cancellationToken)
    {
        return _storeRepository.GetByOwnerAsync(territoryId, userId, cancellationToken);
    }

    public async Task<Result<Store>> UpdateStoreAsync(
        Guid storeId,
        Guid userId,
        string? displayName,
        string? description,
        StoreContactVisibility? contactVisibility,
        string? phone,
        string? whatsapp,
        string? email,
        string? instagram,
        string? website,
        string? preferredContactMethod,
        CancellationToken cancellationToken)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, cancellationToken);
        if (store is null)
        {
            return Result<Store>.Failure("Store not found.");
        }

        if (displayName is not null && string.IsNullOrWhiteSpace(displayName))
        {
            return Result<Store>.Failure("Display name is required.");
        }

        if (!await CanManageStoreAsync(store, userId, cancellationToken))
        {
            return Result<Store>.Failure("Not authorized.");
        }

        var now = DateTime.UtcNow;

        store.UpdateDetails(
            displayName ?? store.DisplayName,
            description ?? store.Description,
            contactVisibility ?? store.ContactVisibility,
            phone ?? store.Phone,
            whatsapp ?? store.Whatsapp,
            email ?? store.Email,
            instagram ?? store.Instagram,
            website ?? store.Website,
            preferredContactMethod ?? store.PreferredContactMethod,
            now);

        await _storeRepository.UpdateAsync(store, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        
        // Invalidar cache de store
        _cacheInvalidation?.InvalidateStoreCache(store.TerritoryId, store.Id);
        
        return Result<Store>.Success(store);
    }

    public async Task<Result<Store>> SetStoreStatusAsync(
        Guid storeId,
        Guid userId,
        StoreStatus status,
        CancellationToken cancellationToken)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, cancellationToken);
        if (store is null)
        {
            return Result<Store>.Failure("Store not found.");
        }

        if (!await CanManageStoreAsync(store, userId, cancellationToken))
        {
            return Result<Store>.Failure("Not authorized.");
        }

        store.SetStatus(status, DateTime.UtcNow);
        await _storeRepository.UpdateAsync(store, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        
        // Invalidar cache de store
        _cacheInvalidation?.InvalidateStoreCache(store.TerritoryId, store.Id);
        
        return Result<Store>.Success(store);
    }

    public async Task<Result<Store>> SetPaymentsEnabledAsync(
        Guid storeId,
        Guid userId,
        bool enabled,
        CancellationToken cancellationToken)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, cancellationToken);
        if (store is null)
        {
            return Result<Store>.Failure("Store not found.");
        }

        if (!await CanManageStoreAsync(store, userId, cancellationToken))
        {
            return Result<Store>.Failure("Not authorized.");
        }

        if (enabled && _fiscalGate is not null &&
            await _fiscalGate.GetBlockReasonAsync(store.Id, store.TerritoryId, cancellationToken) is { } fiscalBlock)
        {
            return Result<Store>.Failure(fiscalBlock);
        }

        // Receber pelo app não depende de assinatura: a Arah só cobra a taxa sobre a venda confirmada,
        // descontada no repasse. Planos pagos são extras opcionais (ver FASE55, cobrança após venda).
        store.SetPaymentsEnabled(enabled, DateTime.UtcNow);
        await _storeRepository.UpdateAsync(store, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        
        // Invalidar cache de store
        _cacheInvalidation?.InvalidateStoreCache(store.TerritoryId, store.Id);
        
        return Result<Store>.Success(store);
    }

    /// <summary>
    /// "Produzo aqui": põe a loja no catálogo de produtores do território, ou a tira dele. Fica fora da edição
    /// da loja para um app antigo, que não conhece a marca, não a apagar ao salvar.
    /// </summary>
    public async Task<Result<Store>> SetProducesLocallyAsync(
        Guid storeId,
        Guid userId,
        bool producesLocally,
        CancellationToken cancellationToken)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, cancellationToken);
        if (store is null)
        {
            return Result<Store>.Failure("Store not found.");
        }

        if (!await CanManageStoreAsync(store, userId, cancellationToken))
        {
            return Result<Store>.Failure("Not authorized.");
        }

        if (_featureGuard?.EnsureMarketplaceEnabled(store.TerritoryId) is { IsFailure: true } closed)
        {
            return Result<Store>.Failure(closed.Error!);
        }

        store.SetProducesLocally(producesLocally, DateTime.UtcNow);
        await _storeRepository.UpdateAsync(store, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        // Invalidar cache de store
        _cacheInvalidation?.InvalidateStoreCache(store.TerritoryId, store.Id);

        return Result<Store>.Success(store);
    }

    private async Task<bool> CanManageStoreAsync(Store store, Guid userId, CancellationToken cancellationToken)
    {
        if (store.OwnerUserId == userId)
        {
            return true;
        }

        // Verificar se tem capacidade de Curator no território da Store
        return await _accessEvaluator.HasCapabilityAsync(
            userId,
            store.TerritoryId,
            MembershipCapabilityType.Curator,
            cancellationToken);
    }

    private async Task<bool> IsResidentOrCuratorAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        // Verificar se tem capacidade de Curator
        if (await _accessEvaluator.HasCapabilityAsync(userId, territoryId, MembershipCapabilityType.Curator, cancellationToken))
        {
            return true;
        }

        return await _accessEvaluator.IsResidentAsync(userId, territoryId, cancellationToken);
    }
}
