namespace Arah.Api.Contracts.Journeys.Events;

public sealed record EventParticipationRequest(
    Guid EventId,
    string Status, // "INTERESTED" | "CONFIRMED"
    string? Bringing = null); // Só em feira de trocas: null mantém, vazio apaga
