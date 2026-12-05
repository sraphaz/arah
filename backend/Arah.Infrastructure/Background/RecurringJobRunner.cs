using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Background;

/// <summary>Resultado de uma tarefa numa chamada do agendador.</summary>
public sealed record RecurringJobRunResult(string Job, bool Ran, bool Succeeded, long ElapsedMs, string? Error);

/// <summary>
/// Executa as tarefas vencidas, uma de cada vez, respeitando o intervalo de cada uma: chamar o
/// agendador a cada minuto não faz o lembrete de evento (1 h) rodar a cada minuto.
/// Uma execução por vez neste processo; uma chamada concorrente recebe <c>null</c>.
/// O horário da última execução fica em memória: num processo novo, todas rodam na primeira chamada.
/// </summary>
public sealed class RecurringJobRunner
{
    private readonly IReadOnlyList<IRecurringJob> _jobs;
    private readonly ILogger<RecurringJobRunner> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, DateTimeOffset> _lastRun = new(StringComparer.Ordinal);

    public RecurringJobRunner(IEnumerable<IRecurringJob> jobs, ILogger<RecurringJobRunner> logger)
    {
        _jobs = jobs.ToList();
        _logger = logger;
    }

    public IReadOnlyList<string> JobNames => _jobs.Select(job => job.Name).ToList();

    public async Task<IReadOnlyList<RecurringJobRunResult>?> RunDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken))
        {
            return null;
        }

        try
        {
            var results = new List<RecurringJobRunResult>(_jobs.Count);
            foreach (var job in _jobs)
            {
                if (_lastRun.TryGetValue(job.Name, out var last) && now - last < job.Interval)
                {
                    results.Add(new RecurringJobRunResult(job.Name, false, true, 0, null));
                    continue;
                }

                var stopwatch = Stopwatch.StartNew();
                try
                {
                    await job.RunOnceAsync(cancellationToken);
                    _lastRun[job.Name] = now;
                    results.Add(new RecurringJobRunResult(job.Name, true, true, stopwatch.ElapsedMilliseconds, null));
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // Falha não marca como executada: a próxima chamada tenta de novo. Mensagem genérica
                    // no resultado (sem detalhes internos); o detalhe vai para o log.
                    _logger.LogError(ex, "Recurring job {Job} failed", job.Name);
                    results.Add(new RecurringJobRunResult(job.Name, true, false, stopwatch.ElapsedMilliseconds, "failed"));
                }
            }

            return results;
        }
        finally
        {
            _gate.Release();
        }
    }
}
