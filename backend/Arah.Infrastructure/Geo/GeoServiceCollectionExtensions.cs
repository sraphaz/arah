using Arah.Application.Interfaces.Geo;
using Arah.Infrastructure.Geo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arah.Infrastructure.Geo;

/// <summary>
/// Serviços externos de geolocalização (seção <c>GeoServices</c>). O Nominatim público pede um
/// contato real no User-Agent e no máximo 1 consulta por segundo: em produção, aponte para uma
/// instância própria ou um provedor e informe o contato.
/// </summary>
public sealed class GeoServicesOptions
{
    public const string SectionName = "GeoServices";

    public string NominatimBaseUrl { get; set; } = "https://nominatim.openstreetmap.org/";
    public string NominatimUserAgent { get; set; } = "ArahPlatform/1.0 (territory-onboarding; contact@arah.local)";
    public int NominatimTimeoutSeconds { get; set; } = 30;
    public string IbgeLocalidadesBaseUrl { get; set; } = "https://servicodados.ibge.gov.br/api/v1/localidades/";
    public string IbgeMalhasBaseUrl { get; set; } = "https://servicodados.ibge.gov.br/api/v3/malhas/municipios/";
    public int IbgeTimeoutSeconds { get; set; } = 60;
}

public static class GeoServiceCollectionExtensions
{
    public static IServiceCollection AddGeoIntegrationServices(this IServiceCollection services, IConfiguration? configuration = null)
    {
        var options = configuration?.GetSection(GeoServicesOptions.SectionName).Get<GeoServicesOptions>() ?? new GeoServicesOptions();
        services.AddSingleton(options);

        services.AddHttpClient<IIbgeBoundaryResolver, IbgeBoundaryResolver>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(options.IbgeTimeoutSeconds);
        });

        services.AddHttpClient<IReverseGeocodingService, NominatimReverseGeocodingService>(client =>
        {
            client.BaseAddress = new Uri(options.NominatimBaseUrl.EndsWith('/') ? options.NominatimBaseUrl : options.NominatimBaseUrl + "/");
            client.DefaultRequestHeaders.Add("User-Agent", options.NominatimUserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.NominatimTimeoutSeconds);
        });

        services.AddHttpClient<INeighborhoodResolver, NominatimNeighborhoodResolver>(client =>
        {
            client.BaseAddress = new Uri(options.NominatimBaseUrl.EndsWith('/') ? options.NominatimBaseUrl : options.NominatimBaseUrl + "/");
            client.DefaultRequestHeaders.Add("User-Agent", options.NominatimUserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.NominatimTimeoutSeconds);
        });

        services.AddHttpClient<IIbgeMunicipalityDirectory, IbgeMunicipalityDirectory>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(options.IbgeTimeoutSeconds);
        });

        return services;
    }
}
