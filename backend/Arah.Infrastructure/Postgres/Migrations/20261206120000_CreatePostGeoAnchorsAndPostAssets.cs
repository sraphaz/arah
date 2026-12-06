using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// O módulo de feed (<c>FeedDbContext</c>) usa <c>post_geo_anchors</c> e <c>post_assets</c>, mas só as
    /// migrações do <c>ArahDbContext</c> rodam, e elas nunca criaram essas tabelas. No Postgres, o mapa
    /// (<c>GET map/pins</c>, que junta os posts com ponto) respondia 500 e ficava vazio. Cria as duas tabelas
    /// com as colunas do <c>FeedDbContext</c>; o modelo do <c>ArahDbContext</c> não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261206120000_CreatePostGeoAnchorsAndPostAssets")]
    public partial class CreatePostGeoAnchorsAndPostAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS post_geo_anchors (
                    "Id" uuid NOT NULL PRIMARY KEY,
                    "PostId" uuid NOT NULL,
                    "Latitude" double precision NOT NULL,
                    "Longitude" double precision NOT NULL,
                    "Type" character varying(120) NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL
                );
                """);
            migrationBuilder.Sql("""CREATE INDEX IF NOT EXISTS "IX_post_geo_anchors_PostId" ON post_geo_anchors ("PostId");""");
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS post_assets (
                    "PostId" uuid NOT NULL,
                    "AssetId" uuid NOT NULL,
                    CONSTRAINT "PK_post_assets" PRIMARY KEY ("PostId", "AssetId")
                );
                """);
            migrationBuilder.Sql("""CREATE INDEX IF NOT EXISTS "IX_post_assets_AssetId" ON post_assets ("AssetId");""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS post_assets;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS post_geo_anchors;");
        }
    }
}
