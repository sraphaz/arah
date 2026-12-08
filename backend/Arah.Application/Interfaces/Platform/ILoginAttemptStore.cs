namespace Arah.Application.Interfaces;

/// <summary>
/// Tentativas de login com senha por conta (chave derivada do e-mail), contadas de forma atômica: pedidos
/// simultâneos, de qualquer IP ou instância, recebem números diferentes.
/// </summary>
public interface ILoginAttemptStore
{
    /// <summary>Conta mais uma tentativa e devolve quantas houve na janela (a janela recomeça quando vence).</summary>
    Task<int> RegisterAttemptAsync(string key, DateTime nowUtc, TimeSpan window, CancellationToken cancellationToken);

    /// <summary>Login certo: zera as tentativas.</summary>
    Task ResetAsync(string key, CancellationToken cancellationToken);
}
