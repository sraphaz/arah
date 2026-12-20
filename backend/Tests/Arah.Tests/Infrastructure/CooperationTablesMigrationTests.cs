using Arah.Infrastructure.Postgres.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Onda 3: a migração cria as condições das ofertas, as dispensas e as regras por território (e desfaz).</summary>
public sealed class CooperationTablesMigrationTests
{
    private sealed class Exposed : AddCooperationTables
    {
        public string Sql(bool up)
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            if (up) Up(builder); else Down(builder);
            return string.Join("\n", builder.Operations.OfType<SqlOperation>().Select(o => o.Sql));
        }
    }

    [Fact]
    public void Up_CreatesTheThreeTables_AndDownDropsThem()
    {
        var up = new Exposed().Sql(up: true);
        var down = new Exposed().Sql(up: false);

        Assert.Contains("CREATE TABLE IF NOT EXISTS demand_offer_terms", up);
        Assert.Contains("CREATE TABLE IF NOT EXISTS insight_dismissals", up);
        Assert.Contains("CREATE TABLE IF NOT EXISTS territory_insight_rules", up);
        Assert.Contains("PRIMARY KEY (\"UserId\", \"TerritoryId\", \"Key\")", up);
        Assert.Contains("DROP TABLE IF EXISTS demand_offer_terms", down);
        Assert.Contains("DROP TABLE IF EXISTS insight_dismissals", down);
        Assert.Contains("DROP TABLE IF EXISTS territory_insight_rules", down);
    }
}
