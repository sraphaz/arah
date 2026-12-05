using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Arah.Api.Extensions;

/// <summary>
/// Em produção, a API só sobe com banco durável. Sem esta trava, a configuração padrão
/// (<c>Persistence:Provider = InMemory</c>) faria a instância aceitar dados e perdê-los no
/// próximo reinício, sem nenhum aviso. Spec: FASE54-iac; item TE-25.1 do piloto gratuito.
/// </summary>
public static class PersistenceGuard
{
    public const string ProviderKey = "Persistence:Provider";
    public const string ConnectionStringName = "Postgres";

    public static void EnsureDurableInProduction(IHostEnvironment environment, IConfiguration configuration)
    {
        if (!environment.IsProduction())
        {
            return;
        }

        var provider = configuration.GetValue<string>(ProviderKey);
        if (!string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Em produção, Persistence:Provider precisa ser Postgres (variável Persistence__Provider). " +
                $"Valor atual: '{provider ?? "(vazio, padrão InMemory)"}'. InMemory perde todos os dados no reinício.");
        }

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName)))
        {
            throw new InvalidOperationException(
                "Em produção, ConnectionStrings:Postgres precisa estar definida (variável ConnectionStrings__Postgres).");
        }
    }
}
