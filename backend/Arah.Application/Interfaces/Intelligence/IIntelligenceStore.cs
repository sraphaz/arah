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

    Task<ExternalSignal?> GetSignalAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Grava a correlação sinal-território; <c>false</c> se o par já existe.</summary>
    Task<bool> TryAddMatchAsync(SignalTerritoryMatch match, CancellationToken cancellationToken);

    Task<SignalTerritoryMatch?> GetMatchAsync(Guid id, CancellationToken cancellationToken);

    Task<SignalTerritoryMatch?> GetMatchByWorkItemAsync(Guid workItemId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava a nova situação só se a atual ainda é <paramref name="expectedStatus"/> (duas decisões ao
    /// mesmo tempo: só a primeira grava). Devolve se gravou.
    /// </summary>
    Task<bool> TryUpdateMatchAsync(SignalTerritoryMatch match, SignalMatchStatus expectedStatus, CancellationToken cancellationToken);

    /// <summary>
    /// Correlações ainda na fila da curadoria (para a varredura de validade e prazo), mais antigas
    /// primeiro, por páginas: passe a última (criação, id) da página anterior para seguir adiante.
    /// </summary>
    Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesInReviewAsync((DateTime CreatedAtUtc, Guid Id)? after, int limit, CancellationToken cancellationToken);

    /// <summary>Correlação de um sinal com um território (para reparar uma avaliação interrompida).</summary>
    Task<SignalTerritoryMatch?> GetMatchByPairAsync(Guid signalId, Guid territoryId, CancellationToken cancellationToken);

    /// <summary>Sinais recebidos depois de <paramref name="receivedAfterUtc"/> ainda sem avaliação concluída.</summary>
    Task<IReadOnlyList<ExternalSignal>> ListUnassessedSignalsAsync(DateTime receivedAfterUtc, int limit, CancellationToken cancellationToken);

    /// <summary>Marca o sinal como avaliado (correlações e itens da fila gravados).</summary>
    Task MarkSignalAssessedAsync(Guid signalId, DateTime assessedAtUtc, CancellationToken cancellationToken);

    /// <summary>Correlações do território nas situações pedidas (mais recentes primeiro).</summary>
    Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByTerritoryAsync(Guid territoryId, IReadOnlyCollection<SignalMatchStatus> statuses, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Correlações de todos os territórios nas situações pedidas, para as varreduras. Com
    /// <paramref name="validUntilAtOrBefore"/>, só as que já venceram (o filtro vem antes do limite,
    /// para que os vencidos não fiquem escondidos atrás dos que ainda valem). Mais antigas primeiro.
    /// </summary>
    Task<IReadOnlyList<SignalTerritoryMatch>> ListMatchesByStatusAsync(IReadOnlyCollection<SignalMatchStatus> statuses, DateTime? validUntilAtOrBefore, int limit, CancellationToken cancellationToken);

    /// <summary>Correlação cujo alerta virou o post informado (abre o alerta a partir do feed).</summary>
    Task<SignalTerritoryMatch?> GetMatchByPostAsync(Guid postId, CancellationToken cancellationToken);

    /// <summary>Acrescenta um registro à linha do tempo do alerta (nunca edita).</summary>
    Task AddAlertUpdateAsync(AlertUpdate update, CancellationToken cancellationToken);

    Task<IReadOnlyList<AlertUpdate>> ListAlertUpdatesAsync(Guid matchId, CancellationToken cancellationToken);

    /// <summary>Política gravada do território, ou null (usa o modelo).</summary>
    Task<TerritoryIntelligencePolicy?> GetPolicyAsync(Guid territoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Grava a política e acrescenta o registro da mudança, juntos, só se a política gravada ainda é a
    /// lida (<paramref name="expectedUpdatedAtUtc"/>; null = ainda não havia política). Devolve false se
    /// outra mudança chegou antes (nada é gravado).
    /// </summary>
    Task<bool> TryReplacePolicyAsync(TerritoryIntelligencePolicy policy, IntelligencePolicyChange change, DateTime? expectedUpdatedAtUtc, CancellationToken cancellationToken);

    /// <summary>Mudanças da política, mais recentes primeiro.</summary>
    Task<IReadOnlyList<IntelligencePolicyChange>> ListPolicyChangesAsync(Guid territoryId, int limit, CancellationToken cancellationToken);

    /// <summary>Grava o resumo da última busca do provedor (TI-701: contrato quebrado aparece aqui).</summary>
    Task RecordProviderRunAsync(ProviderRun run, CancellationToken cancellationToken);

    /// <summary>Resumo da última busca do provedor, ou null.</summary>
    Task<ProviderRun?> GetProviderRunAsync(string providerKey, CancellationToken cancellationToken);
}
