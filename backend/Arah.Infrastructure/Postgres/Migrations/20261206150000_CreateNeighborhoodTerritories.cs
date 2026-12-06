using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Bairro ↔ território (F14-entrada-por-bairro): a chave (município, nome normalizado) garante que o
    /// mesmo bairro não vira dois territórios. Lida só por SQL no repositório; o modelo não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261206150000_CreateNeighborhoodTerritories")]
    public partial class CreateNeighborhoodTerritories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS neighborhood_territories (
                    "ParentTerritoryId" uuid NOT NULL,
                    "Slug" character varying(160) NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_neighborhood_territories" PRIMARY KEY ("ParentTerritoryId", "Slug")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS neighborhood_territories;");
        }
    }
}
