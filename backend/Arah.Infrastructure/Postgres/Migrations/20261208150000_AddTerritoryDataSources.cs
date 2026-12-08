using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Fontes de dados abertos por território (território que já nasce com mapa): o que cada território
    /// mudou em relação ao padrão (ligada, frequência) e como foi a última execução; e o vínculo entre
    /// pontos do mapa e o registro da fonte de onde vieram; e os alertas oficiais publicados no feed (com prazo). Lidas só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261208150000_AddTerritoryDataSources")]
    public partial class AddTerritoryDataSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS territory_data_sources (
                    "TerritoryId" uuid NOT NULL,
                    "SourceCode" character varying(64) NOT NULL,
                    "Enabled" boolean NULL,
                    "RefreshMinutes" integer NULL,
                    "LastRunAtUtc" timestamp with time zone NULL,
                    "NextRunAtUtc" timestamp with time zone NULL,
                    "LastStatus" character varying(16) NULL,
                    "LastError" character varying(500) NULL,
                    "LastItemCount" integer NOT NULL DEFAULT 0,
                    "ConsecutiveFailures" integer NOT NULL DEFAULT 0,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedByUserId" uuid NULL,
                    CONSTRAINT "PK_territory_data_sources" PRIMARY KEY ("TerritoryId", "SourceCode"),
                    CONSTRAINT "FK_territory_data_sources_territories_TerritoryId" FOREIGN KEY ("TerritoryId")
                        REFERENCES territories ("Id") ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS seeded_map_entity_links (
                    "TerritoryId" uuid NOT NULL,
                    "SourceCode" character varying(64) NOT NULL,
                    "ExternalId" character varying(128) NOT NULL,
                    "MapEntityId" uuid NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "LastSeenAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_seeded_map_entity_links" PRIMARY KEY ("TerritoryId", "SourceCode", "ExternalId"),
                    CONSTRAINT "FK_seeded_map_entity_links_territories_TerritoryId" FOREIGN KEY ("TerritoryId")
                        REFERENCES territories ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_seeded_map_entity_links_MapEntityId" ON seeded_map_entity_links ("MapEntityId");

                CREATE TABLE IF NOT EXISTS territory_source_alerts (
                    "TerritoryId" uuid NOT NULL,
                    "SourceCode" character varying(64) NOT NULL,
                    "ExternalId" character varying(128) NOT NULL,
                    "PostId" uuid NOT NULL,
                    "ExpiresAtUtc" timestamp with time zone NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "Hidden" boolean NOT NULL DEFAULT FALSE,
                    CONSTRAINT "PK_territory_source_alerts" PRIMARY KEY ("TerritoryId", "SourceCode", "ExternalId"),
                    CONSTRAINT "FK_territory_source_alerts_territories_TerritoryId" FOREIGN KEY ("TerritoryId")
                        REFERENCES territories ("Id") ON DELETE CASCADE
                );
                -- Tipo específico do lugar (ícone e filtro do mapa): cachoeira, comida, hospedagem...
                ALTER TABLE map_entities ADD COLUMN IF NOT EXISTS "Kind" character varying(40) NULL;

                CREATE INDEX IF NOT EXISTS "IX_territory_source_alerts_open"
                    ON territory_source_alerts ("TerritoryId", "SourceCode", "ExpiresAtUtc") WHERE NOT "Hidden";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE map_entities DROP COLUMN IF EXISTS "Kind";
                DROP TABLE IF EXISTS territory_source_alerts;
                DROP TABLE IF EXISTS seeded_map_entity_links;
                DROP TABLE IF EXISTS territory_data_sources;
                """);
        }
    }
}
