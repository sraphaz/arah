namespace Arah.Application.Interfaces;

/// <summary>
/// Resultado de um envio em lote: quantos chegaram ao provedor e quais tokens o provedor disse que
/// não existem mais (app desinstalado, token trocado). Esses aparelhos devem parar de receber.
/// </summary>
public sealed record PushBatchResult(int Sent, IReadOnlyList<string> InvalidTokens)
{
    public static PushBatchResult None { get; } = new(0, Array.Empty<string>());
}

/// <summary>
/// Provider para envio de notificações push.
/// </summary>
public interface IPushNotificationProvider
{
    /// <summary>
    /// Envia notificação push para um dispositivo.
    /// </summary>
    Task<bool> SendAsync(
        string deviceToken,
        string platform,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia notificação push para múltiplos dispositivos.
    /// </summary>
    Task<int> SendBatchAsync(
        IReadOnlyCollection<(string DeviceToken, string Platform)> devices,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia para vários aparelhos e diz quais tokens ficaram inválidos. Provedores que não sabem
    /// disso devolvem só a contagem.
    /// </summary>
    async Task<PushBatchResult> SendBatchDetailedAsync(
        IReadOnlyCollection<(string DeviceToken, string Platform)> devices,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default) =>
        new(await SendBatchAsync(devices, title, body, data, cancellationToken), Array.Empty<string>());
}
