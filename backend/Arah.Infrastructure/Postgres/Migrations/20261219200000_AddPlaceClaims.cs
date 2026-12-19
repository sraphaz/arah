using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// "Esta loja é minha": quem tem loja pede para ligar a loja a um lugar já no mapa; a curadoria confirma.
    /// Lida só por SQL (PostgresPlaceClaimStore); o modelo do EF não muda. Um lugar tem no máximo um dono
    /// confirmado e cada pessoa no máximo um pedido aberto por lugar.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261219200000_AddPlaceClaims")]
    public partial class AddPlaceClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS place_claims (
                    "Id" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "MapEntityId" uuid NOT NULL,
                    "ClaimantUserId" uuid NOT NULL,
                    "StoreId" uuid NOT NULL,
                    "Status" smallint NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "DecidedAtUtc" timestamp with time zone NULL,
                    "DecidedByUserId" uuid NULL,
                    CONSTRAINT "PK_place_claims" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_place_claims_territory_status"
                    ON place_claims ("TerritoryId", "Status", "CreatedAtUtc");
                CREATE INDEX IF NOT EXISTS "IX_place_claims_place" ON place_claims ("MapEntityId");
                CREATE UNIQUE INDEX IF NOT EXISTS "UX_place_claims_place_approved"
                    ON place_claims ("MapEntityId") WHERE "Status" = 2;
                CREATE UNIQUE INDEX IF NOT EXISTS "UX_place_claims_place_claimant_pending"
                    ON place_claims ("MapEntityId", "ClaimantUserId") WHERE "Status" = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TABLE IF EXISTS place_claims;""");
        }
    }
}
