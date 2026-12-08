using Arah.Api.Contracts.Journeys.Onboarding;

namespace Arah.Api.Services.Journeys;

public interface IOnboardingJourneyService
{
    Task<CompleteOnboardingResponse?> CompleteOnboardingAsync(
        Guid userId,
        string sessionId,
        Guid selectedTerritoryId,
        CancellationToken cancellationToken = default);

    Task<SuggestedTerritoriesResponse> GetSuggestedTerritoriesAsync(
        double latitude,
        double longitude,
        double radiusKm,
        CancellationToken cancellationToken = default);

    Task<SuggestMunicipalityResponse?> SuggestMunicipalityAsync(
        double latitude,
        double longitude,
        string? city,
        string? state,
        CancellationToken cancellationToken = default);

    Task<ProposeTerritoryResponse?> ProposeTerritoryAsync(
        Guid proposerUserId,
        ProposeTerritoryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Território do bairro onde a pessoa está (criado se preciso, sem aprovação); sem bairro, o município.</summary>
    Task<LocateTerritoryResponse?> LocateTerritoryAsync(double latitude, double longitude, CancellationToken cancellationToken = default, Guid? userId = null);

    /// <summary>Busca bairros e municípios pelo nome (entrada sem localização ou troca de território).</summary>
    Task<SearchPlacesResponse> SearchPlacesAsync(string query, CancellationToken cancellationToken = default);
}
