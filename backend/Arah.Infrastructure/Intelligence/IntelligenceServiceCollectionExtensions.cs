using Arah.Application.Interfaces.Intelligence;
using Arah.Application.Services.Intelligence;
using Arah.Infrastructure.Intelligence.Providers.WorldMonitor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arah.Infrastructure.Intelligence;

public static class IntelligenceServiceCollectionExtensions
{
    /// <summary>Pasta das respostas gravadas do World Monitor dentro da saída do build.</summary>
    public static string DefaultWorldMonitorFixtures =>
        Path.Combine(AppContext.BaseDirectory, "Intelligence", "Providers", "WorldMonitor", "Fixtures");

    /// <summary>
    /// Inteligência territorial (seção <c>Intelligence</c>): opções, gravação (Postgres com
    /// <c>Persistence:Provider=Postgres</c>, senão em memória), provedores e o serviço de ingestão.
    /// O World Monitor entra pelas respostas gravadas, a menos que <c>Mode=rest</c> com URL e chave.
    /// </summary>
    public static IServiceCollection AddIntelligenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(IntelligenceOptions.SectionName).Get<IntelligenceOptions>() ?? new IntelligenceOptions();
        // O binder cria o dicionário sem o comparador; refaz para chaves sem diferença de maiúsculas.
        options.Providers = new Dictionary<string, IntelligenceProviderOptions>(options.Providers, StringComparer.OrdinalIgnoreCase);
        services.AddSingleton(options);

        options.Providers.TryGetValue(WorldMonitorApi.Key, out var wm);
        if (wm is { Mode: var mode, BaseUrl: { Length: > 0 } baseUrl, ApiKey: { Length: > 0 } apiKey } &&
            string.Equals(mode, "rest", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<WorldMonitorRestProvider>(client => WorldMonitorRestProvider.Configure(client, baseUrl, apiKey));
            services.AddTransient<ISignalProvider>(sp => sp.GetRequiredService<WorldMonitorRestProvider>());
        }
        else
        {
            var path = string.IsNullOrWhiteSpace(wm?.FixturesPath) ? DefaultWorldMonitorFixtures : wm!.FixturesPath!;
            services.AddSingleton<ISignalProvider>(_ => new WorldMonitorFixtureProvider(path));
        }

        if (string.Equals(configuration.GetValue<string>("Persistence:Provider"), "Postgres", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IIntelligenceStore>(_ => new PostgresIntelligenceStore(configuration.GetConnectionString("Postgres")!));
        else
            services.AddSingleton<IIntelligenceStore, InMemoryIntelligenceStore>();

        services.AddScoped<IntelligencePolicyService>();
        services.AddScoped<IntelligenceScenarioService>();
        services.AddScoped<IntelligencePublisher>();
        services.AddScoped<ISignalPublisher>(sp => sp.GetRequiredService<IntelligencePublisher>());
        services.AddScoped<SignalAssessmentService>();
        services.AddScoped<SignalReviewService>();
        services.AddScoped<SignalReviewSweepService>();
        services.AddScoped<SignalIngestionService>();
        return services;
    }
}
