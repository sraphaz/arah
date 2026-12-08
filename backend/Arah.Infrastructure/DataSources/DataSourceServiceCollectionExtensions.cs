using Arah.Application.Interfaces.DataSources;
using Arah.Application.Services.DataSources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arah.Infrastructure.DataSources;

public static class DataSourceServiceCollectionExtensions
{
    /// <summary>
    /// Fontes de dados abertos por território: opções (seção <c>DataSources</c>), conectores e a
    /// gravação (Postgres com <c>Persistence:Provider=Postgres</c>, senão em memória).
    /// </summary>
    public static IServiceCollection AddDataSourceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var options = (configuration.GetSection(DataSourcesOptions.SectionName).Get<DataSourcesOptions>() ?? new DataSourcesOptions()).Validate();
        services.AddSingleton(options);

        // Um cliente por conector (o nome do cliente vem do tipo concreto; com a interface, dois conectores
        // da mesma interface dividiriam o mesmo cliente e a mesma BaseAddress).
        // Foto pública e descrição dos lugares (Wikidata/Commons), usadas pelo conector do OpenStreetMap.
        services.AddHttpClient<WikimediaImageResolver>(client =>
        {
            client.DefaultRequestHeaders.Add("User-Agent", options.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<OverpassPlacesConnector>(client =>
        {
            // Sem BaseAddress: o conector tenta os servidores de DataSources:OverpassEndpoints em ordem.
            client.DefaultRequestHeaders.Add("User-Agent", options.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddHttpClient<InpeQueimadasConnector>(client =>
        {
            client.BaseAddress = new Uri(WithSlash(options.InpeQueimadasBaseUrl));
            client.DefaultRequestHeaders.Add("User-Agent", options.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddHttpClient<InmetAvisosConnector>(client =>
        {
            client.BaseAddress = new Uri(WithSlash(options.InmetAvisosBaseUrl));
            client.DefaultRequestHeaders.Add("User-Agent", options.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddTransient<IPlacesSourceConnector>(sp => sp.GetRequiredService<OverpassPlacesConnector>());
        services.AddTransient<IAlertsSourceConnector>(sp => sp.GetRequiredService<InpeQueimadasConnector>());
        services.AddTransient<IAlertsSourceConnector>(sp => sp.GetRequiredService<InmetAvisosConnector>());

        if (string.Equals(configuration.GetValue<string>("Persistence:Provider"), "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<ITerritoryDataSourceStore>(_ =>
                new PostgresTerritoryDataSourceStore(configuration.GetConnectionString("Postgres")!));
        }
        else
        {
            services.AddSingleton<ITerritoryDataSourceStore, InMemoryTerritoryDataSourceStore>();
        }

        return services;
    }

    private static string WithSlash(string url) => url.EndsWith('/') ? url : url + "/";
}
