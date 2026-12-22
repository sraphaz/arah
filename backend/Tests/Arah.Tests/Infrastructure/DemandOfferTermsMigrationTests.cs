using Arah.Infrastructure.Postgres.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Cooperação (FASE65): a migração cria as condições das ofertas (e desfaz).</summary>
public sealed class DemandOfferTermsMigrationTests
{
    private sealed class Exposed : AddDemandOfferTerms
    {
        public string Sql(bool up)
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            if (up) Up(builder); else Down(builder);
            return string.Join("\n", builder.Operations.OfType<SqlOperation>().Select(o => o.Sql));
        }
    }

    [Fact]
    public void Up_CreatesTheTermsTable_AndDownDropsIt()
    {
        var up = new Exposed().Sql(up: true);
        var down = new Exposed().Sql(up: false);

        Assert.Contains("CREATE TABLE IF NOT EXISTS demand_offer_terms", up);
        Assert.Contains("PRIMARY KEY (\"DemandId\")", up);
        Assert.Contains("DROP TABLE IF EXISTS demand_offer_terms", down);
    }
}
