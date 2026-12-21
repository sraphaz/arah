using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Local do projeto (FASE63): onde acontece, para o mapa. Opcional; latitude e longitude vêm
    /// juntas. Lido só por SQL (PostgresProjectRepository); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261221180000_AddProjectLocation")]
    public partial class AddProjectLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE projects ADD COLUMN IF NOT EXISTS "Latitude" double precision NULL;
                ALTER TABLE projects ADD COLUMN IF NOT EXISTS "Longitude" double precision NULL;
                ALTER TABLE projects ADD COLUMN IF NOT EXISTS "LocationLabel" character varying(120) NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE projects DROP COLUMN IF EXISTS "LocationLabel";
                ALTER TABLE projects DROP COLUMN IF EXISTS "Longitude";
                ALTER TABLE projects DROP COLUMN IF EXISTS "Latitude";
                """);
        }
    }
}
