namespace Arah.Api.Contracts.Territories;

/// <summary>
/// Fundação do território. <c>phase</c>: Open (ninguém fundou), Founding (fundadora com curadoria
/// provisória), ElectionDue (falta eleger a curadoria) ou Established.
/// </summary>
public sealed record TerritoryFoundingResponse(
    Guid TerritoryId,
    string Phase,
    bool Enabled,
    int ResidentCount,
    int ResidentGoal,
    DateTime? StartedAtUtc,
    DateTime? EndsAtUtc,
    Guid? FounderUserId,
    string? FounderName,
    bool IsFounder,
    bool CanFound,
    int FoundingDays);

/// <summary>
/// Localização de quem funda (precisa estar dentro do território). Os dois campos são obrigatórios:
/// anuláveis para que um campo ausente seja recusado (400) em vez de virar 0.
/// </summary>
public sealed record FoundTerritoryRequest(double? Latitude, double? Longitude);
