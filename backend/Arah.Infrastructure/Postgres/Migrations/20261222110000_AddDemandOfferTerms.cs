using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Cooperação (FASE65): condições das ofertas — modo (vender, compartilhar, emprestar, doar, bem comum) e
    /// condições de uso. Lidas só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261222110000_AddDemandOfferTerms")]
    public partial class AddDemandOfferTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS demand_offer_terms (
                    "DemandId" uuid NOT NULL,
                    "OwnerUserId" uuid NOT NULL,
                    "Mode" smallint NOT NULL,
                    "Conditions" varchar(500) NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_demand_offer_terms" PRIMARY KEY ("DemandId")
                );
                CREATE INDEX IF NOT EXISTS "IX_demand_offer_terms_owner" ON demand_offer_terms ("OwnerUserId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS demand_offer_terms;");
        }
    }
}
