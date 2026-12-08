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

        services.AddHttpClient<IPlacesSourceConnector, OverpassPlacesConnector>(client =>
        {
            client.BaseAddress = new Uri(options.OverpassBaseUrl.EndsWith('/') ? options.OverpassBaseUrl : options.OverpassBaseUrl + "/");
            client.DefaultRequestHeaders.Add("User-Agent", options.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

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
}
