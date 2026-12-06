using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Domain.Membership;
using Arah.Domain.Users;

namespace Arah.Application.Services;

/// <summary>
/// Centraliza regras de acesso relacionadas a Membership.
/// Separa lógica de permissões do AccessEvaluator para facilitar manutenção.
/// </summary>
public sealed class MembershipAccessRules
{
    private readonly ITerritoryMembershipRepository _membershipRepository;
    private readonly IMembershipSettingsRepository _settingsRepository;
    private readonly IUserRepository _userRepository;
    private readonly IFeatureFlagService _featureFlagService;

    public MembershipAccessRules(
        ITerritoryMembershipRepository membershipRepository,
        IMembershipSettingsRepository settingsRepository,
        IUserRepository userRepository,
        IFeatureFlagService featureFlagService)
    {
        _membershipRepository = membershipRepository;
        _settingsRepository = settingsRepository;
        _userRepository = userRepository;
        _featureFlagService = featureFlagService;
    }

    /// <summary>
    /// Verifica se o usuário pode criar uma Store no território.
    /// Regra: Role = Resident && HasAnyVerification()
    /// </summary>
    public async Task<bool> CanCreateStoreAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken);
        if (membership is null)
        {
            return false;
        }

        return membership.Role == MembershipRole.Resident &&
               membership.HasAnyVerification();
    }

    /// <summary>
    /// Verifica se o usuário pode criar um Item (produto/serviço) no território.
    /// Regra: Role = Resident && HasAnyVerification()
    /// </summary>
    public async Task<bool> CanCreateItemAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        return await CanCreateStoreAsync(userId, territoryId, cancellationToken);
    }

    /// <summary>
    /// Faz o opt-in do morador no marketplace do território. Não havia outro caminho para isso na API
    /// (só os testes ligavam a opção), então nenhum morador conseguia abrir a própria loja. Abrir a
    /// própria loja é o gesto de entrar no marketplace: o <see cref="StoreService"/> chama este método.
    /// Só vale para morador verificado em território com o marketplace ligado; devolve se ficou optado.
    /// A gravação vai junto com o commit de quem chamou.
    /// </summary>
    public async Task<bool> OptInToMarketplaceAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        if (!_featureFlagService.IsEnabled(territoryId, FeatureFlag.MarketplaceEnabled))
        {
            return false;
        }

        var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken);
        if (membership is null || membership.Role != MembershipRole.Resident || !membership.HasAnyVerification())
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var settings = await _settingsRepository.GetByMembershipIdAsync(membership.Id, cancellationToken);
        if (settings is null)
        {
            await _settingsRepository.AddAsync(new MembershipSettings(membership.Id, marketplaceOptIn: true, now, now), cancellationToken);
            return true;
        }

        if (!settings.MarketplaceOptIn)
        {
            settings.UpdateMarketplaceOptIn(true, now);
            await _settingsRepository.UpdateAsync(settings, cancellationToken);
        }

        return true;
    }

    /// <summary>
    /// Verifica se o usuário pode criar Store/Item no marketplace.
    /// Regras compostas:
    /// 1. Territory.FeatureFlags.MarketplaceEnabled == true
    /// 2. MembershipSettings.MarketplaceOptIn == true
    /// 3. Membership.Role == Resident
    /// 4. Membership.HasAnyVerification()
    /// </summary>
    public async Task<bool> CanCreateStoreOrItemInMarketplaceAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        // 1. Feature flag (mais barato, cacheável)
        if (!_featureFlagService.IsEnabled(territoryId, FeatureFlag.MarketplaceEnabled))
        {
            return false;
        }

        // 2. Membership (já carregado na maioria dos casos)
        var membership = await _membershipRepository.GetByUserAndTerritoryAsync(userId, territoryId, cancellationToken);
        if (membership is null || membership.Role != MembershipRole.Resident)
        {
            return false;
        }

        if (!membership.HasAnyVerification())
        {
            return false;
        }

        // 3. Settings (requer join)
        var settings = await _settingsRepository.GetByMembershipIdAsync(membership.Id, cancellationToken);
        if (settings?.MarketplaceOptIn != true)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Verifica se o usuário pode operar plenamente no marketplace (publicar / responder interesse).
    /// Requer tudo acima + User.IdentityVerificationStatus == Verified
    /// </summary>
    public async Task<bool> CanPublishItemAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        // Primeiro verifica se pode criar item
        if (!await CanCreateStoreOrItemInMarketplaceAsync(userId, territoryId, cancellationToken))
        {
            return false;
        }

        // 4. User identity verification (requer join)
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        return user.IdentityVerificationStatus == UserIdentityVerificationStatus.Verified;
    }

    /// <summary>
    /// Verifica se o usuário é Resident validado no território.
    /// Regra: Role = Resident && HasAnyVerification()
    /// </summary>
    public async Task<bool> IsVerifiedResidentAsync(Guid userId, Guid territoryId, CancellationToken cancellationToken)
    {
        return await CanCreateStoreAsync(userId, territoryId, cancellationToken);
    }
}
