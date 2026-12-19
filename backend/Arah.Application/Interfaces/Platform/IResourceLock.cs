namespace Arah.Application.Interfaces;

/// <summary>
/// Trava exclusiva por chave entre requisições e instâncias da API (ex.: <c>charge:{id}</c>, <c>checkout:{id}</c>).
/// Usada onde dinheiro se move por fora do banco (estorno, repasse): duas operações sobre a mesma cobrança ou o
/// mesmo pedido nunca correm juntas. Várias chaves são travadas em ordem, sem risco de impasse entre chamadas.
/// </summary>
public interface IResourceLock
{
    /// <summary>Espera até travar todas as chaves; liberar = descartar o retorno.</summary>
    Task<IAsyncDisposable> AcquireAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken);
}

/// <summary>Sem trava (composição sem banco, testes antigos): cada chamada segue direto.</summary>
public sealed class NoResourceLock : IResourceLock
{
    public static readonly NoResourceLock Instance = new();

    public Task<IAsyncDisposable> AcquireAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken) =>
        Task.FromResult<IAsyncDisposable>(Released.Instance);

    private sealed class Released : IAsyncDisposable
    {
        public static readonly Released Instance = new();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

public static class ResourceLockKeys
{
    public static string Charge(string providerChargeId) => $"charge:{providerChargeId}";
    public static string Checkout(Guid checkoutId) => $"checkout:{checkoutId}";
    public static string PasswordReset(Guid userId) => $"password-reset:{userId}";
    public static string FeeSplit(Guid territoryId) => $"fee-split:{territoryId}";
}
