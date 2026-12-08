using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Detalhes dos lugares que vêm das fontes abertas (descrição, foto pública com crédito, endereço,
    /// telefone, site, horário), mostrados ao tocar no pin. Lidos só por SQL; o modelo do EF não muda.
    /// Os lugares já importados ganham os detalhes na próxima execução: a do OpenStreetMap é antecipada.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261209120000_AddMapPlaceDetails")]
    public partial class AddMapPlaceDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS map_place_details (
                    "MapEntityId" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "SourceCode" character varying(64) NOT NULL,
                    "Description" character varying(1000) NULL,
                    "ImageUrl" character varying(1000) NULL,
                    "ImageCredit" character varying(300) NULL,
                    "Address" character varying(300) NULL,
                    "Phone" character varying(80) NULL,
                    "Website" character varying(500) NULL,
                    "OpeningHours" character varying(300) NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_map_place_details" PRIMARY KEY ("MapEntityId"),
                    CONSTRAINT "FK_map_place_details_territories_TerritoryId" FOREIGN KEY ("TerritoryId")
                        REFERENCES territories ("Id") ON DELETE CASCADE
                );

                UPDATE territory_data_sources SET "NextRunAtUtc" = NULL WHERE "SourceCode" = 'osm';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS map_place_details;");
        }
    }
}
