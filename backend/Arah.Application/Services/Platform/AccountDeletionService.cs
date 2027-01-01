using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Arah.Modules.Marketplace.Application.Interfaces;

namespace Arah.Application.Services;

/// <summary>
/// Serviço para exclusão de conta com anonimização de dados (LGPD).
/// </summary>
public sealed class AccountDeletionService
{
    private readonly IUserRepository _userRepository;
    private readonly ITerritoryMembershipRepository _membershipRepository;
    private readonly IFeedRepository _feedRepository;
    private readonly ITerritoryEventRepository _eventRepository;
    private readonly INotificationInboxRepository _notificationRepository;
    private readonly IUserPreferencesRepository _preferencesRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AccountContentRetirement? _contentRetirement;
    private readonly ISellerBalanceRepository? _sellerBalances;
    private readonly MediaService? _media;
    private readonly IRefreshTokenStore? _refreshTokens;
    private readonly IStayReviewRepository? _stayReviews;
    private readonly IDeliveryRepository? _deliveries;

    public AccountDeletionService(
        IUserRepository userRepository,
        ITerritoryMembershipRepository membershipRepository,
        IFeedRepository feedRepository,
        ITerritoryEventRepository eventRepository,
        INotificationInboxRepository notificationRepository,
        IUserPreferencesRepository preferencesRepository,
        IUnitOfWork unitOfWork,
        AccountContentRetirement? contentRetirement = null,
        ISellerBalanceRepository? sellerBalances = null,
        MediaService? media = null,
        IRefreshTokenStore? refreshTokens = null,
        IStayReviewRepository? stayReviews = null,
        IDeliveryRepository? deliveries = null)
    {
        _deliveries = deliveries;
        _stayReviews = stayReviews;
        _refreshTokens = refreshTokens;
        _sellerBalances = sellerBalances;
        _media = media;
        _contentRetirement = contentRetirement;
        _userRepository = userRepository;
        _membershipRepository = membershipRepository;
        _feedRepository = feedRepository;
        _notificationRepository = notificationRepository;
        _preferencesRepository = preferencesRepository;
        _feedRepository = feedRepository;
        _eventRepository = eventRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Anonimiza dados pessoais do usuário (LGPD).
    /// Remove informações identificáveis, mantendo dados agregados para estatísticas.
    /// </summary>
    public async Task<Result<bool>> AnonymizeUserDataAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<bool>.Failure("User not found.");
        }

        // Antes de anonimizar: apaga a conta de recebimento (documento e Pix) e encerra o que a pessoa
        // deixou em andamento (hospedagens, rodadas, pedidos, trocas, entregas), avisando quem estava
        // do outro lado. Feito enquanto ela ainda é membro, com as regras de cada função.
        if (_contentRetirement is not null)
        {
            var retired = await _contentRetirement.RetireAsync(userId, cancellationToken);
            // Sem anonimizar enquanto houver algo aberto: quem agendou ficaria sem cancelamento nem reembolso.
            // O que já foi encerrado continua encerrado; a nova tentativa só pega o que sobrou.
            if (retired.HasUnfinished)
            {
                return Result<bool>.Failure("Some bookings could not be closed right now. Please try again in a few minutes.");
            }
        }

        // Anonimizar dados pessoais do usuário
        // Criar novo User com dados anonimizados
        // Nota: User requer CPF ou foreignDocument, então usamos um valor anonimizado
        var anonymizedUser = new User(
            user.Id,
            $"User_{user.Id.ToString("N")[..8]}", // DisplayName anonimizado
            null, // Email removido
            "000.000.000-00", // CPF anonimizado (valor fictício)
            null, // ForeignDocument removido
            null, // PhoneNumber removido
            null, // Address removido
            user.AuthProvider,
            $"{User.DeletedExternalIdPrefix}{user.Id}", // ExternalId anonimizado: o login e os tokens antigos deixam de valer
            false, // 2FA desabilitado
            null, // TwoFactorSecret removido
            null, // TwoFactorRecoveryCodesHash removido
            null, // TwoFactorVerifiedAtUtc removido
            UserIdentityVerificationStatus.Unverified, // Verificação resetada
            null, // IdentityVerifiedAtUtc removido
            null, // AvatarMediaAssetId removido
            null, // Bio removido
            null, // PasswordHash removido
            user.CreatedAtUtc); // Manter data de criação para estatísticas

        // A foto de perfil sai do armazenamento (não só do perfil). Se o armazenamento falhar, a exclusão para
        // aqui e pode ser repetida: o que já foi encerrado continua encerrado.
        if (_media is not null && user.AvatarMediaAssetId is { } avatarId)
        {
            var purged = await _media.PurgeForAccountRemovalAsync(avatarId, user.Id, cancellationToken);
            if (purged.IsFailure)
            {
                return Result<bool>.Failure(purged.Error ?? "Could not remove the profile photo.");
            }
        }

        await _userRepository.UpdateAsync(anonymizedUser, cancellationToken);

        // Remover preferências (dados pessoais)
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId, cancellationToken);
        if (preferences is not null)
        {
            // Criar preferências padrão anonimizadas
            var defaultPreferences = UserPreferences.CreateDefault(userId, DateTime.UtcNow);
            await _preferencesRepository.UpdateAsync(defaultPreferences, cancellationToken);
        }

        // Nota: Posts, eventos e outras entidades mantêm o AuthorUserId para estatísticas,
        // mas os dados pessoais do User já foram anonimizados acima.
        // Se necessário, podemos adicionar lógica adicional para anonimizar conteúdo de posts/eventos.

        await _unitOfWork.CommitAsync(cancellationToken);

        // De novo com a conta já excluída: a avaliação e a posição enviadas enquanto a exclusão rodava. Daqui em diante,
        // nenhuma entra.
        if (_stayReviews is not null) await _stayReviews.ClearAsync(userId, cancellationToken);
        if (_deliveries is not null) await _deliveries.ClearCourierLocationsAsync(userId, cancellationToken);

        // Nenhuma sessão aberta renova depois da exclusão (em qualquer aparelho ou instância).
        _refreshTokens?.RevokeAll(userId);

        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Verifica se o usuário pode ser deletado (sem dependências críticas).
    /// </summary>
    public async Task<Result<bool>> CanDeleteUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<bool>.Failure("User not found.");
        }

        if (user.IsDeleted)
        {
            return Result<bool>.Failure("Account already deleted.");
        }

        // Vendas pagas esperando repasse: a exclusão apagaria a conta de recebimento e o dinheiro ficaria
        // sem destino. A pessoa conclui (ou estorna) as vendas antes; lojas, produtos e pedidos não pagos
        // são encerrados na própria exclusão.
        if (_sellerBalances is not null)
        {
            var balances = await _sellerBalances.GetBySellerUserIdAsync(userId, cancellationToken);
            if (balances.Any(b => b.PendingAmountInCents > 0 || b.ReadyForPayoutAmountInCents > 0))
            {
                return Result<bool>.Failure("You still have paid sales waiting for payout. Finish or refund them before deleting the account.");
            }
        }

        return Result<bool>.Success(true);
    }
}
