using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Retrato mensal dos números da Visão do território (FASE67). Só contagens. Lido por SQL
    /// (PostgresTerritoryInsightSnapshotStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261226210000_AddTerritoryInsightSnapshots")]
    public partial class AddTerritoryInsightSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS territory_insight_snapshots (
                    "TerritoryId" uuid NOT NULL,
                    "Month" date NOT NULL,
                    "Key" character varying(60) NOT NULL,
                    "Value" integer NOT NULL,
                    CONSTRAINT "PK_territory_insight_snapshots" PRIMARY KEY ("TerritoryId", "Month", "Key")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS territory_insight_snapshots;");
        }
    }
}
