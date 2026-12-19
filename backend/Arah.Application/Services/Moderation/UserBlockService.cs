using Arah.Application.Interfaces;
using Arah.Modules.Moderation.Application.Interfaces;
using Arah.Domain.Connections;
using Arah.Modules.Moderation.Domain.Moderation;

namespace Arah.Application.Services;

public sealed class UserBlockService
{
    private readonly IUserBlockRepository _blockRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogger _auditLogger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserBlockCacheService? _cacheService;
    private readonly IUserConnectionRepository? _connectionRepository;

    public UserBlockService(
        IUserBlockRepository blockRepository,
        IUserRepository userRepository,
        IAuditLogger auditLogger,
        IUnitOfWork unitOfWork,
        UserBlockCacheService? cacheService = null,
        IUserConnectionRepository? connectionRepository = null)
    {
        _blockRepository = blockRepository;
        _userRepository = userRepository;
        _auditLogger = auditLogger;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _connectionRepository = connectionRepository;
    }

    public async Task<(bool created, string? error, UserBlock? block)> BlockAsync(
        Guid blockerUserId,
        Guid blockedUserId,
        CancellationToken cancellationToken)
    {
        if (blockerUserId == blockedUserId)
        {
            return (false, "Cannot block yourself.", null);
        }

        var blockedUser = await _userRepository.GetByIdAsync(blockedUserId, cancellationToken);
        if (blockedUser is null)
        {
            return (false, "User not found.", null);
        }

        var exists = await _blockRepository.ExistsAsync(blockerUserId, blockedUserId, cancellationToken);
        if (exists)
        {
            // Bloqueio antigo (de antes desta regra) ou cuja limpeza falhou: refaz a limpeza.
            await EndConnectionsAsync(blockerUserId, blockedUserId, cancellationToken);
            return (false, null, null);
        }

        var block = new UserBlock(blockerUserId, blockedUserId, DateTime.UtcNow);
        await _blockRepository.AddAsync(block, cancellationToken);

        }

        await _auditLogger.LogAsync(
            new Models.AuditEntry("user.blocked", blockerUserId, Guid.Empty, blockedUserId, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        // Invalidate cache when block is created
        _cacheService?.InvalidateBlock(blockerUserId, blockedUserId);

        // Só depois de o bloqueio estar gravado: se esta parte falhar, a conexão continua de pé mas
        // pedir/aceitar já recusam, e bloquear de novo refaz a limpeza (nunca some conexão sem bloqueio).
        await EndConnectionsAsync(blockerUserId, blockedUserId, cancellationToken);

        return (true, null, block);
    }

    /// <summary>
    /// Encerra conexão aceita e pedidos pendentes entre as duas pessoas, nos dois sentidos.
    /// </summary>
    private async Task EndConnectionsAsync(Guid blockerUserId, Guid blockedUserId, CancellationToken cancellationToken)
    {
        if (_connectionRepository is null) return;
        var between = await _connectionRepository.ListBetweenAsync(blockerUserId, blockedUserId, cancellationToken);
        var active = between.Where(c => c.IsActive).ToList();
        if (active.Count == 0) return;
        foreach (var connection in active)
        {
            connection.End(DateTime.UtcNow);
            await _connectionRepository.UpdateAsync(connection, cancellationToken);
        }
        await _unitOfWork.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Pessoas que este usuário bloqueou, com o nome, mais recentes primeiro. É a fonte da tela
    /// "Contas bloqueadas" (antes a lista ficava só no aparelho e se perdia ao trocar de celular).
    /// </summary>
    public async Task<IReadOnlyList<(Guid UserId, string DisplayName, DateTime BlockedAtUtc)>> ListBlockedAsync(
        Guid blockerUserId,
        CancellationToken cancellationToken)
    {
        var blocks = await _blockRepository.ListByBlockerAsync(blockerUserId, cancellationToken);
        if (blocks.Count == 0)
            return Array.Empty<(Guid UserId, string DisplayName, DateTime BlockedAtUtc)>();

        var users = await _userRepository.ListByIdsAsync(blocks.Select(b => b.BlockedUserId).ToList(), cancellationToken);
        var names = users.ToDictionary(u => u.Id, u => u.DisplayName);
        return blocks
            .Select(b => (UserId: b.BlockedUserId, DisplayName: names.GetValueOrDefault(b.BlockedUserId) ?? string.Empty, BlockedAtUtc: b.CreatedAtUtc))
            .ToList();
    }

    public async Task UnblockAsync(
        Guid blockerUserId,
        Guid blockedUserId,
        CancellationToken cancellationToken)
    {
        await _blockRepository.RemoveAsync(blockerUserId, blockedUserId, cancellationToken);

        await _auditLogger.LogAsync(
            new Models.AuditEntry("user.unblocked", blockerUserId, Guid.Empty, blockedUserId, DateTime.UtcNow),
            cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        // Invalidate cache when block is removed
        _cacheService?.InvalidateBlock(blockerUserId, blockedUserId);
    }
}
