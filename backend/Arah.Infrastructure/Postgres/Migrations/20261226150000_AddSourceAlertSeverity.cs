using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Grau de risco dos alertas oficiais (FASE67). Coluna nova e opcional: a revisão anterior continua
    /// funcionando durante a troca. Os avisos do INMET já publicados ganham o grau que está no título.
    /// Tabela lida só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261226150000_AddSourceAlertSeverity")]
    public partial class AddSourceAlertSeverity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE territory_source_alerts ADD COLUMN IF NOT EXISTS "Severity" character varying(16) NULL;

                UPDATE territory_source_alerts a
                SET "Severity" = CASE
                    WHEN p."Title" LIKE '%— grande perigo' THEN 'emergency'
                    WHEN p."Title" LIKE '%— perigo potencial' THEN 'watch'
                    WHEN p."Title" LIKE '%— perigo' THEN 'warning'
                    ELSE NULL END
                FROM community_posts p
                WHERE p."Id" = a."PostId" AND NOT a."Hidden" AND a."Severity" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE territory_source_alerts DROP COLUMN IF EXISTS "Severity";""");
        }
    }
}
