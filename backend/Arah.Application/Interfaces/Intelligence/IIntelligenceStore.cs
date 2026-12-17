using Arah.Domain.Intelligence;

namespace Arah.Application.Interfaces.Intelligence;

/// <summary>
/// Gravação da inteligência territorial: sinais normalizados, cota diária por provedor e o
/// desligamento de emergência (que vale para todas as instâncias da API).
/// </summary>
public interface IIntelligenceStore
{
    /// <summary>
    /// Grava o sinal se ele é novo. Devolve <c>false</c> quando já existe um com o mesmo provedor e id
    /// externo ou com o mesmo hash de conteúdo (o mesmo evento chegando de novo).
    /// </summary>
    Task<bool> TryAddSignalAsync(ExternalSignal signal, CancellationToken cancellationToken);

    /// <summary>Sinais mais recentes primeiro.</summary>
    Task<IReadOnlyList<ExternalSignal>> ListSignalsAsync(int limit, CancellationToken cancellationToken);

    /// <summary>Chamadas já feitas ao provedor no dia (UTC).</summary>
    Task<int> GetQuotaUsageAsync(string providerKey, DateOnly day, CancellationToken cancellationToken);

    /// <summary>
    /// Reserva <paramref name="calls"/> chamadas no dia se o total couber em <paramref name="limit"/>,
    /// numa operação só (duas instâncias ao mesmo tempo nunca passam do teto). Devolve se reservou e o
    /// total do dia depois da tentativa.
    /// </summary>
    Task<(bool Reserved, int Used)> TryReserveQuotaAsync(string providerKey, DateOnly day, int calls, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Desligamento de emergência gravado (além do da configuração). Vale para todas as instâncias só
    /// com o Postgres; em memória, só para o processo que recebeu o pedido.
    /// </summary>
    Task<bool> IsEmergencyOffAsync(CancellationToken cancellationToken);

    Task SetEmergencyOffAsync(bool off, Guid? changedByUserId, CancellationToken cancellationToken);

    /// <summary>Última saúde conhecida de cada provedor.</summary>
    Task RecordProviderHealthAsync(string providerKey, ProviderHealth health, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, ProviderHealth>> ListProviderHealthAsync(CancellationToken cancellationToken);
}
