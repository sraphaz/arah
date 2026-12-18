using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Inteligência territorial: a política de cada território (categorias, nota mínima, prazo da
    /// curadoria, gravidade mínima para avisar e publicação automática), o registro só acrescentado das
    /// mudanças (antes e depois) e o resumo da última busca de cada provedor (TI-701, quebra de contrato).
    /// Lidas só por SQL (PostgresIntelligenceStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261218150000_AddTerritoryIntelligencePolicy")]
    public partial class AddTerritoryIntelligencePolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS territory_intelligence_policies (
                    "TerritoryId" uuid NOT NULL,
                    "EnabledCategories" text[] NOT NULL,
                    "ReviewThreshold" integer NOT NULL,
                    "ReviewSlaMinutes" integer NOT NULL,
                    "MinNotifySeverity" character varying(20) NOT NULL,
                    "AutoPublishCategories" text[] NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedByUserId" uuid NOT NULL,
                    CONSTRAINT "PK_territory_intelligence_policies" PRIMARY KEY ("TerritoryId")
                );

                CREATE TABLE IF NOT EXISTS territory_intelligence_policy_changes (
                    "Id" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "ChangedByUserId" uuid NOT NULL,
                    "ChangedAtUtc" timestamp with time zone NOT NULL,
                    "BeforeJson" text NOT NULL,
                    "AfterJson" text NOT NULL,
                    CONSTRAINT "PK_territory_intelligence_policy_changes" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_territory_intelligence_policy_changes_territory"
                    ON territory_intelligence_policy_changes ("TerritoryId", "ChangedAtUtc" DESC);

                CREATE TABLE IF NOT EXISTS signal_provider_runs (
                    "ProviderKey" character varying(64) NOT NULL,
                    "RanAtUtc" timestamp with time zone NOT NULL,
                    "Fetched" integer NOT NULL,
                    "Stored" integer NOT NULL,
                    "Duplicates" integer NOT NULL,
                    "Rejected" integer NOT NULL,
                    "ContractDrift" boolean NOT NULL,
                    "DriftDetail" character varying(500) NULL,
                    CONSTRAINT "PK_signal_provider_runs" PRIMARY KEY ("ProviderKey")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS signal_provider_runs;
                DROP TABLE IF EXISTS territory_intelligence_policy_changes;
                DROP TABLE IF EXISTS territory_intelligence_policies;
                """);
        }
    }
}
