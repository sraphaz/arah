using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Página pública do projeto (FASE67): só existe quando a organização liga. Lido só por SQL
    /// (PostgresProjectRepository); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261226190000_AddProjectIsPublic")]
    public partial class AddProjectIsPublic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE projects ADD COLUMN IF NOT EXISTS "IsPublic" boolean NOT NULL DEFAULT false;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE projects DROP COLUMN IF EXISTS "IsPublic";""");
        }
    }
}
