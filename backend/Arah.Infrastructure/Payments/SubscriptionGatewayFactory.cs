using Arah.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arah.Infrastructure.Payments;

/// <summary>
/// Factory para criar instâncias de gateways de assinatura baseado na configuração.
/// </summary>
public sealed class SubscriptionGatewayFactory : ISubscriptionGatewayFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    public SubscriptionGatewayFactory(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    /// <summary>
    /// Obtém o gateway de assinatura configurado.
    /// </summary>
    public ISubscriptionGateway? GetGateway()
    {
        var gatewayName = _configuration["Subscription:Gateway"] ?? "Stripe";

        // Os dois gateways são registrados como ISubscriptionGateway: GetService devolveria o
        // último registrado (Mercado Pago). A escolha é sempre pelo nome.
        return gatewayName.ToLowerInvariant() switch
        {
            "mercadopago" or "mercado-pago" or "mercado_pago" => GetGateway("MercadoPago"),
            _ => GetGateway("Stripe") // "stripe" e padrão
        };
    }

    /// <summary>
    /// Obtém um gateway específico pelo nome.
    /// </summary>
    public ISubscriptionGateway? GetGateway(string gatewayName)
    {
        return _serviceProvider.GetServices<ISubscriptionGateway>()
            .FirstOrDefault(g => g.GatewayName.Equals(gatewayName, StringComparison.OrdinalIgnoreCase));
    }
}
