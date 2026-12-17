using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Inteligência territorial (TI-1): sinais externos normalizados e deduplicados, cota diária por
    /// provedor, políticas (desligamento de emergência) e a última saúde de cada provedor. Lidas só por
    /// SQL (PostgresIntelligenceStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261217120000_AddIntelligenceFoundation")]
    public partial class AddIntelligenceFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS external_signals (
                    "Id" uuid NOT NULL,
                    "ProviderKey" character varying(64) NOT NULL,
                    "ExternalId" character varying(200) NOT NULL,
                    "ContentHash" character varying(64) NOT NULL,
                    "Category" character varying(40) NOT NULL,
                    "Hazard" character varying(40) NULL,
                    "Severity" character varying(20) NOT NULL,
                    "Title" character varying(200) NOT NULL,
                    "Summary" character varying(1000) NULL,
                    "SourceName" character varying(120) NULL,
                    "SourceUrl" character varying(500) NULL,
                    "Attribution" character varying(300) NOT NULL,
                    "Confidence" double precision NULL,
                    "West" double precision NOT NULL,
                    "South" double precision NOT NULL,
                    "East" double precision NOT NULL,
                    "North" double precision NOT NULL,
                    "GeometryJson" text NULL,
                    "PlaceHints" text[] NOT NULL DEFAULT '{}',
                    "PublishedAtUtc" timestamp with time zone NULL,
                    "StartsAtUtc" timestamp with time zone NULL,
                    "ExpiresAtUtc" timestamp with time zone NULL,
                    "ReceivedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_external_signals" PRIMARY KEY ("Id"),
                    CONSTRAINT "UX_external_signals_provider_external" UNIQUE ("ProviderKey", "ExternalId"),
                    CONSTRAINT "UX_external_signals_content_hash" UNIQUE ("ContentHash")
                );
                CREATE INDEX IF NOT EXISTS "IX_external_signals_ReceivedAtUtc" ON external_signals ("ReceivedAtUtc" DESC);

                CREATE TABLE IF NOT EXISTS provider_quota_ledger (
                    "ProviderKey" character varying(64) NOT NULL,
                    "Day" date NOT NULL,
                    "Calls" integer NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_provider_quota_ledger" PRIMARY KEY ("ProviderKey", "Day")
                );

                CREATE TABLE IF NOT EXISTS intelligence_policies (
                    "Key" character varying(64) NOT NULL,
                    "BoolValue" boolean NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedByUserId" uuid NULL,
                    CONSTRAINT "PK_intelligence_policies" PRIMARY KEY ("Key")
                );

                CREATE TABLE IF NOT EXISTS signal_providers (
                    "ProviderKey" character varying(64) NOT NULL,
                    "LastHealthStatus" character varying(20) NOT NULL,
                    "LastHealthDetail" character varying(500) NULL,
                    "LastCheckedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_signal_providers" PRIMARY KEY ("ProviderKey")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS signal_providers;
                DROP TABLE IF EXISTS intelligence_policies;
                DROP TABLE IF EXISTS provider_quota_ledger;
                DROP TABLE IF EXISTS external_signals;
                """);
        }
    }
}
