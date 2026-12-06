using Arah.Infrastructure.Postgres.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// A CI não sobe Postgres (os testes de banco real ficam em Skip), então aqui se confere o que a migração
/// manda ao banco: valor padrão de RowVersion em eventos e entidades do mapa, e o caminho de volta.
/// A prova no banco real é criar evento e ponto no mapa no piloto depois do deploy.
/// </summary>
public sealed class DefaultRowVersionMigrationTests
{
    private sealed class Exposed : DefaultRowVersionEventsAndMap
    {
        public IReadOnlyList<string> UpSql()
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            Up(builder);
            return builder.Operations.OfType<SqlOperation>().Select(o => o.Sql).ToList();
        }

        public IReadOnlyList<string> DownSql()
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            Down(builder);
            return builder.Operations.OfType<SqlOperation>().Select(o => o.Sql).ToList();
        }
    }

    [Theory]
    [InlineData("territory_events")]
    [InlineData("map_entities")]
    public void Up_SetsDatabaseDefaultForRowVersion(string table)
    {
        var sql = new Exposed().UpSql();

        Assert.Contains(sql, s => s.Contains($"ALTER TABLE {table}") && s.Contains("\"RowVersion\" SET DEFAULT gen_random_bytes(8)"));
        Assert.Contains(sql, s => s.Contains("CREATE EXTENSION IF NOT EXISTS pgcrypto"));
    }

    [Theory]
    [InlineData("territory_events")]
    [InlineData("map_entities")]
    public void Down_DropsTheDefault(string table)
    {
        Assert.Contains(new Exposed().DownSql(), s => s.Contains($"ALTER TABLE {table}") && s.Contains("DROP DEFAULT"));
    }
}
