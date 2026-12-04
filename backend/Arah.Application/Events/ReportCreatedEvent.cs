namespace Arah.Application.Events;

/// <summary>
/// Denúncia criada. Alvo, motivo e um rótulo curto (título do conteúdo ou nome da pessoa) vão para a
/// fila da curadoria, para quem decide saber o que está olhando.
/// </summary>
public sealed record ReportCreatedEvent(
    Guid ReportId,
    Guid TerritoryId,
    Guid ReporterUserId,
    DateTime OccurredAtUtc,
    string? TargetType = null,
    Guid? TargetId = null,
    string? Reason = null,
    string? TargetLabel = null) : IAppEvent;
