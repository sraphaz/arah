using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Eventos e entidades do mapa usam <c>IsRowVersion()</c>: o EF não envia a coluna no INSERT e o Postgres,
    /// sem valor padrão, recusava a linha (NOT NULL) — criar evento ou ponto no mapa dava 500. Mesma solução já
    /// aplicada a memberships e posts: valor padrão gerado no banco. O modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261206010000_DefaultRowVersionEventsAndMap")]
    public partial class DefaultRowVersionEventsAndMap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pgcrypto;");
            migrationBuilder.Sql("ALTER TABLE territory_events ALTER COLUMN \"RowVersion\" SET DEFAULT gen_random_bytes(8);");
            migrationBuilder.Sql("ALTER TABLE map_entities ALTER COLUMN \"RowVersion\" SET DEFAULT gen_random_bytes(8);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE territory_events ALTER COLUMN \"RowVersion\" DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE map_entities ALTER COLUMN \"RowVersion\" DROP DEFAULT;");
        }
    }
}
