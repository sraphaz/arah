using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Quem fez o bairro passar a existir: limita quantos bairros novos uma pessoa cria por dia
    /// (contra criação em massa pela entrada automática). Lida só por SQL no repositório.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261208120000_AddNeighborhoodCreator")]
    public partial class AddNeighborhoodCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE neighborhood_territories ADD COLUMN IF NOT EXISTS "CreatedByUserId" uuid NULL;
                CREATE INDEX IF NOT EXISTS "IX_neighborhood_territories_CreatedByUserId_CreatedAtUtc"
                    ON neighborhood_territories ("CreatedByUserId", "CreatedAtUtc");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS "IX_neighborhood_territories_CreatedByUserId_CreatedAtUtc";
                ALTER TABLE neighborhood_territories DROP COLUMN IF EXISTS "CreatedByUserId";
                """);
        }
    }
}
