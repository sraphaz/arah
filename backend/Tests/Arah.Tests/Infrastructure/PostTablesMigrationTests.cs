using Arah.Infrastructure.Postgres.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// As tabelas do <c>FeedDbContext</c> precisam ser criadas pelas migrações do <c>ArahDbContext</c> (as únicas
/// que rodam). A CI não sobe Postgres, então confere-se o SQL da migração; a prova no banco real é o mapa
/// do piloto voltar a responder.
/// </summary>
public sealed class PostTablesMigrationTests
{
    private sealed class Exposed : CreatePostGeoAnchorsAndPostAssets
    {
        public string UpSql()
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            Up(builder);
            return string.Join("\n", builder.Operations.OfType<SqlOperation>().Select(o => o.Sql));
        }
    }

    [Theory]
    [InlineData("post_geo_anchors", new[] { "\"Id\"", "\"PostId\"", "\"Latitude\"", "\"Longitude\"", "\"Type\"", "\"CreatedAtUtc\"" })]
    [InlineData("post_assets", new[] { "\"PostId\"", "\"AssetId\"" })]
    public void Up_CreatesTheFeedTablesWithTheColumnsTheFeedContextUses(string table, string[] columns)
    {
        var sql = new Exposed().UpSql();

        Assert.Contains($"CREATE TABLE IF NOT EXISTS {table}", sql);
        foreach (var column in columns)
        {
            Assert.Contains(column, sql);
        }
    }
}
