using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Insights do Território (FASE64): sugestões dispensadas por pessoa e regras de sugestão desligadas por
    /// território. Lidas só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261222100000_AddInsightPreferences")]
    public partial class AddInsightPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS insight_dismissals (
                    "UserId" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "Key" varchar(120) NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_insight_dismissals" PRIMARY KEY ("UserId", "TerritoryId", "Key")
                );

                CREATE TABLE IF NOT EXISTS territory_insight_rules (
                    "TerritoryId" uuid NOT NULL,
                    "Rule" varchar(60) NOT NULL,
                    "Enabled" boolean NOT NULL,
                    "UpdatedByUserId" uuid NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_territory_insight_rules" PRIMARY KEY ("TerritoryId", "Rule")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS territory_insight_rules;
                DROP TABLE IF EXISTS insight_dismissals;
                """);
        }
    }
}
