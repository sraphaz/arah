using Arah.Application.Interfaces;
using Arah.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Com os dois gateways registrados, a fábrica escolhe pelo nome (antes o padrão caía no último, Mercado Pago).
/// </summary>
public sealed class SubscriptionGatewayFactoryTests
{
    private static ISubscriptionGateway Gateway(string name)
    {
        var mock = new Mock<ISubscriptionGateway>();
        mock.SetupGet(g => g.GatewayName).Returns(name);
        return mock.Object;
    }

    private static SubscriptionGatewayFactory Factory(string? configured)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Gateway("Stripe"));
        services.AddSingleton(Gateway("MercadoPago"));
        var settings = new Dictionary<string, string?>();
        if (configured is not null) settings["Subscription:Gateway"] = configured;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new SubscriptionGatewayFactory(services.BuildServiceProvider(), configuration);
    }

    [Theory]
    [InlineData(null, "Stripe")]
    [InlineData("Stripe", "Stripe")]
    [InlineData("algo-desconhecido", "Stripe")]
    [InlineData("MercadoPago", "MercadoPago")]
    [InlineData("mercado-pago", "MercadoPago")]
    public void GetGateway_PicksByConfiguredName(string? configured, string expected)
    {
        Assert.Equal(expected, Factory(configured).GetGateway()!.GatewayName);
    }
}
