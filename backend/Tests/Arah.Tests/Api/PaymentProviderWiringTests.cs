using Arah.Api.Controllers;
using Arah.Api.Extensions;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Infrastructure.Payments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// O provedor é escolhido só pela configuração, e nada fora da pasta do Asaas conhece o Asaas.
/// Também a regra de quando o webhook pede para o provedor reenviar.
/// </summary>
public sealed class PaymentProviderWiringTests
{
    private sealed class Env : IWebHostEnvironment
    {
        public Env(string name) => EnvironmentName = name;

        public string WebRootPath { get; set; } = string.Empty;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Arah.Api";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; }
    }

    private static Type? GatewayFor(string environment, Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        services.AddArahPaymentGateway(new Env(environment), configuration);
        return services.LastOrDefault(d => d.ServiceType == typeof(IPaymentGateway))?.ImplementationType;
    }

    [Fact]
    public void WithoutProvider_KeepsTheMockOutsideProduction_AndUnavailableInProduction()
    {
        Assert.Equal(typeof(MockPaymentGateway), GatewayFor("Development", new()));
        Assert.Equal(typeof(UnavailablePaymentGateway), GatewayFor("Production", new()));
    }

    [Fact]
    public void Asaas_IsChosenByConfiguration_AndRequiresItsSecrets()
    {
        Assert.Throws<InvalidOperationException>(() => GatewayFor("Production", new() { ["Payments:Provider"] = "asaas" }));

        var gateway = GatewayFor("Production", new()
        {
            ["Payments:Provider"] = "Asaas",
            ["Payments:Asaas:ApiKey"] = "key",
            ["Payments:Asaas:WebhookToken"] = "token"
        });
        Assert.Equal(typeof(ProviderPaymentGateway), gateway);
    }

    [Fact]
    public void ApplicationLayer_KnowsNothingAboutAsaas()
    {
        var leaks = typeof(IPaymentProvider).Assembly.GetTypes()
            .Where(t => (t.FullName ?? string.Empty).Contains("Asaas", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.Empty(leaks);
    }

    [Theory]
    [InlineData("Transaction not found.", false)]
    [InlineData("Payment not found.", false)]
    [InlineData("Cannot confirm payment for transaction in status Refunded.", false)]
    [InlineData("Payment does not belong to this transaction.", false)]
    [InlineData("Payment not approved. Gateway status: Pending.", false)]
    [InlineData(PaymentProviderErrors.Unavailable, true)]
    [InlineData("Failed to process paid checkout.", true)]
    [InlineData(null, true)]
    public void Webhook_RetriesEverythingThatIsNotPermanent(string? error, bool retry) =>
        Assert.Equal(retry, PaymentProviderWebhookController.ShouldRetry(error));
}
