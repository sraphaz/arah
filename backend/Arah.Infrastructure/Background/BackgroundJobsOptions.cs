using Microsoft.Extensions.Configuration;

namespace Arah.Infrastructure.Background;

/// <summary>
/// Configuração <c>BackgroundJobs</c>.
/// <list type="bullet">
/// <item><c>Mode=InProcess</c> (padrão): cada tarefa roda em laço dentro da API, como sempre.</item>
/// <item><c>Mode=Scheduled</c>: as tarefas não rodam sozinhas; um agendador (ex.: Cloud Scheduler)
/// chama <c>POST /api/v1/internal/jobs/run</c> com o header <c>X-Arah-Jobs-Token</c>.</item>
/// </list>
/// </summary>
public sealed class BackgroundJobsOptions
{
    public const string SectionName = "BackgroundJobs";
    public const string InProcessMode = "InProcess";
    public const string ScheduledMode = "Scheduled";

    public string Mode { get; set; } = InProcessMode;

    /// <summary>Segredo esperado no header do agendador. Vazio desliga o endpoint.</summary>
    public string? TriggerToken { get; set; }

    public bool IsScheduled => string.Equals(Mode, ScheduledMode, StringComparison.OrdinalIgnoreCase);

    public static BackgroundJobsOptions From(IConfiguration configuration) =>
        configuration.GetSection(SectionName).Get<BackgroundJobsOptions>() ?? new BackgroundJobsOptions();
}
