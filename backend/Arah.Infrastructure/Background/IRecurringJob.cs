namespace Arah.Infrastructure.Background;

/// <summary>
/// Tarefa periódica da API (outbox, e-mails, repasses, renovações, lembretes, estornos).
/// Roda em laço dentro do processo (modo <c>InProcess</c>) ou uma vez por chamada do agendador
/// externo (modo <c>Scheduled</c>, para plataformas que escalam a zero). TE-25.4.
/// </summary>
public interface IRecurringJob
{
    /// <summary>Nome estável, usado em logs e no resultado da execução.</summary>
    string Name { get; }

    /// <summary>Intervalo mínimo entre duas execuções.</summary>
    TimeSpan Interval { get; }

    /// <summary>Executa uma passada da tarefa.</summary>
    Task RunOnceAsync(CancellationToken cancellationToken);
}
