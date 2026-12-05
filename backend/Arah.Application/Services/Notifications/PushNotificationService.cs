using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Domain.Users;
using Microsoft.Extensions.Logging;

namespace Arah.Application.Services;

/// <summary>
/// Serviço para gerenciar notificações push.
/// </summary>
public sealed class PushNotificationService
{
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IPushNotificationProvider? _pushProvider;
    private readonly ILogger<PushNotificationService> _logger;
    private readonly IUnitOfWork? _unitOfWork;

    public PushNotificationService(
        IUserDeviceRepository deviceRepository,
        IPushNotificationProvider? pushProvider,
        ILogger<PushNotificationService> logger,
        IUnitOfWork? unitOfWork = null)
    {
        _deviceRepository = deviceRepository;
        _pushProvider = pushProvider;
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Os repositórios de aparelhos só registram a mudança; aqui ela é gravada.</summary>
    private Task CommitAsync(CancellationToken ct) => _unitOfWork is null ? Task.CompletedTask : _unitOfWork.CommitAsync(ct);

    /// <summary>
    /// Registra um dispositivo para receber notificações push.
    /// </summary>
    public async Task<Result<UserDevice>> RegisterDeviceAsync(
        Guid userId,
        string deviceToken,
        string platform,
        string? deviceName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(deviceToken))
        {
            return Result<UserDevice>.Failure("Device token is required.");
        }

        if (string.IsNullOrWhiteSpace(platform))
        {
            return Result<UserDevice>.Failure("Platform is required.");
        }

        // Verificar se dispositivo já existe
        var existing = await _deviceRepository.GetByTokenAsync(deviceToken, cancellationToken);
        // O mesmo aparelho com outra conta (saiu e entrou com outra pessoa): o token passa para quem
        // está logado agora, para os avisos de uma conta não chegarem no aparelho da outra.
        if (existing is not null && existing.UserId != userId)
        {
            await _deviceRepository.DeleteAsync(existing.Id, cancellationToken);
            existing = null;
        }

        if (existing is not null)
        {
            // Atualizar dispositivo existente
            existing.UpdateToken(deviceToken);
            if (!string.IsNullOrWhiteSpace(deviceName))
            {
                existing.UpdateDeviceName(deviceName);
            }
            existing.MarkAsActive();

            await _deviceRepository.UpdateAsync(existing, cancellationToken);
            await CommitAsync(cancellationToken);
            return Result<UserDevice>.Success(existing);
        }

        // Criar novo dispositivo
        var device = new UserDevice(
            Guid.NewGuid(),
            userId,
            deviceToken,
            platform,
            deviceName,
            DateTime.UtcNow);

        await _deviceRepository.AddAsync(device, cancellationToken);
        await CommitAsync(cancellationToken);
        return Result<UserDevice>.Success(device);
    }

    /// <summary>
    /// Lista todos os dispositivos ativos de um usuário.
    /// </summary>
    public async Task<Result<IReadOnlyList<UserDevice>>> ListDevicesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var devices = await _deviceRepository.ListActiveByUserIdAsync(userId, cancellationToken);
        return Result<IReadOnlyList<UserDevice>>.Success(devices);
    }

    /// <summary>
    /// Obtém um dispositivo específico.
    /// </summary>
    public async Task<Result<UserDevice>> GetDeviceAsync(
        Guid userId,
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return Result<UserDevice>.Failure("Device not found.");
        }

        if (device.UserId != userId)
        {
            return Result<UserDevice>.Failure("Device does not belong to user.");
        }

        return Result<UserDevice>.Success(device);
    }

    /// <summary>
    /// Remove um dispositivo.
    /// </summary>
    public async Task<Result<bool>> UnregisterDeviceAsync(
        Guid userId,
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return Result<bool>.Failure("Device not found.");
        }

        if (device.UserId != userId)
        {
            return Result<bool>.Failure("Device does not belong to user.");
        }

        await _deviceRepository.DeleteAsync(deviceId, cancellationToken);
        await CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Envia notificação push para um usuário.
    /// </summary>
    public async Task<Result<int>> SendToUserAsync(
        Guid userId,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        if (_pushProvider is null)
        {
            _logger.LogWarning("Push notification provider not configured. Skipping push notification.");
            return Result<int>.Success(0);
        }

        var devices = await _deviceRepository.ListActiveByUserIdAsync(userId, cancellationToken);
        if (devices.Count == 0)
        {
            return Result<int>.Success(0);
        }

        var deviceList = devices.Select(d => (d.DeviceToken, d.Platform)).ToList();
        var result = await _pushProvider.SendBatchDetailedAsync(deviceList, title, body, data, cancellationToken)
            ?? PushBatchResult.None;

        // Token que o provedor diz não existir mais (app desinstalado, token trocado): o aparelho
        // para de receber até o app registrar um token novo.
        var invalid = result.InvalidTokens.ToHashSet(StringComparer.Ordinal);
        foreach (var device in devices.Where(d => invalid.Contains(d.DeviceToken)))
        {
            device.MarkAsInactive();
            await _deviceRepository.UpdateAsync(device, cancellationToken);
        }

        if (invalid.Count > 0)
        {
            await CommitAsync(cancellationToken);
            _logger.LogInformation("Deactivated {Count} push device(s) with invalid tokens for user {UserId}", invalid.Count, userId);
        }

        return Result<int>.Success(result.Sent);
    }

    /// <summary>
    /// Envia notificação push para múltiplos usuários.
    /// </summary>
    public async Task<Result<int>> SendToUsersAsync(
        IReadOnlyCollection<Guid> userIds,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        if (_pushProvider is null)
        {
            _logger.LogWarning("Push notification provider not configured. Skipping push notification.");
            return Result<int>.Success(0);
        }

        var totalSent = 0;
        foreach (var userId in userIds)
        {
            var result = await SendToUserAsync(userId, title, body, data, cancellationToken);
            if (result.IsSuccess)
            {
                totalSent += result.Value;
            }
        }

        return Result<int>.Success(totalSent);
    }
}
