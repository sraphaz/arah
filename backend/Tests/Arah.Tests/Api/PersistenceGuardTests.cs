using Arah.Api.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>
/// AC-TE-25 (TE-25.1): produção recusa subir com persistência em memória ou sem banco configurado.
/// </summary>
public sealed class PersistenceGuardTests
{
    private sealed class Env : IHostEnvironment
    {
        public Env(string name) => EnvironmentName = name;

        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "Arah.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static void Check(string environment, Dictionary<string, string?> settings) =>
        PersistenceGuard.EnsureDurableInProduction(
            new Env(environment),
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build());

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    [InlineData("Staging")]
    public void OutsideProduction_InMemoryIsAllowed(string environment) =>
        Check(environment, new());

    [Fact]
    public void Production_WithoutProvider_Fails() =>
        Assert.Throws<InvalidOperationException>(() => Check("Production", new()));

    [Fact]
    public void Production_WithInMemory_Fails() =>
        Assert.Throws<InvalidOperationException>(() => Check("Production", new()
        {
            ["Persistence:Provider"] = "InMemory",
            ["ConnectionStrings:Postgres"] = "Host=db;Database=arah"
        }));

    [Fact]
    public void Production_WithPostgresButNoConnectionString_Fails() =>
        Assert.Throws<InvalidOperationException>(() => Check("Production", new()
        {
            ["Persistence:Provider"] = "Postgres"
        }));

    [Fact]
    public void Production_WithPostgresAndConnectionString_Starts() =>
        Check("Production", new()
        {
            ["Persistence:Provider"] = "postgres",
            ["ConnectionStrings:Postgres"] = "Host=db;Database=arah"
        });

    [Fact]
    public void ErrorMessage_DoesNotLeakTheConnectionString()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Check("Production", new()
        {
            ["Persistence:Provider"] = "InMemory",
            ["ConnectionStrings:Postgres"] = "Host=db;Password=s3cr3t"
        }));
        Assert.DoesNotContain("s3cr3t", ex.Message);
    }
}
