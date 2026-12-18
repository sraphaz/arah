using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Inteligência territorial (TI-2/TI-3): o sinal correlacionado a cada território, com a nota em parcelas,
    /// a situação na revisão, a decisão da curadoria (com o retrato da política) e a linha do tempo dos
    /// alertas publicados (TI-3). Lida só por SQL
    /// (PostgresIntelligenceStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261218120000_AddSignalTerritoryMatches")]
    public partial class AddSignalTerritoryMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS signal_territory_matches (
                    "Id" uuid NOT NULL,
                    "SignalId" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "Score" integer NOT NULL,
                    "ScorePartsJson" text NOT NULL,
                    "Status" character varying(20) NOT NULL,
                    "WorkItemId" uuid NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "DecidedByUserId" uuid NULL,
                    "DecidedAtUtc" timestamp with time zone NULL,
                    "Justification" character varying(2000) NULL,
                    "AdjustedTitle" character varying(200) NULL,
                    "AdjustedSummary" character varying(1000) NULL,
                    "AdjustedSeverity" character varying(20) NULL,
                    "PolicySnapshotJson" text NULL,
                    "SlaAlertedAtUtc" timestamp with time zone NULL,
                    "PublishedPostId" uuid NULL,
                    "ValidUntilUtc" timestamp with time zone NULL,
                    CONSTRAINT "PK_signal_territory_matches" PRIMARY KEY ("Id"),
                    CONSTRAINT "UX_signal_territory_matches_pair" UNIQUE ("SignalId", "TerritoryId"),
                    CONSTRAINT "FK_signal_territory_matches_signal" FOREIGN KEY ("SignalId") REFERENCES external_signals ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_signal_territory_matches_status" ON signal_territory_matches ("Status", "CreatedAtUtc");
                CREATE UNIQUE INDEX IF NOT EXISTS "UX_signal_territory_matches_work_item" ON signal_territory_matches ("WorkItemId") WHERE "WorkItemId" IS NOT NULL;
                CREATE INDEX IF NOT EXISTS "IX_signal_territory_matches_territory" ON signal_territory_matches ("TerritoryId", "Status");
                ALTER TABLE external_signals ADD COLUMN IF NOT EXISTS "AssessedAtUtc" timestamp with time zone NULL;
                CREATE INDEX IF NOT EXISTS "IX_external_signals_unassessed" ON external_signals ("ReceivedAtUtc") WHERE "AssessedAtUtc" IS NULL;
                CREATE INDEX IF NOT EXISTS "IX_signal_territory_matches_post" ON signal_territory_matches ("PublishedPostId") WHERE "PublishedPostId" IS NOT NULL;

                -- Linha do tempo do alerta publicado (TI-3): só acrescenta, nunca edita.
                CREATE TABLE IF NOT EXISTS alert_updates (
                    "Id" uuid NOT NULL,
                    "MatchId" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "Kind" character varying(20) NOT NULL,
                    "Text" character varying(1000) NOT NULL,
                    "AuthorUserId" uuid NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_alert_updates" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_alert_updates_match" FOREIGN KEY ("MatchId") REFERENCES signal_territory_matches ("Id") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS "IX_alert_updates_match" ON alert_updates ("MatchId", "CreatedAtUtc");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS alert_updates; DROP TABLE IF EXISTS signal_territory_matches; ALTER TABLE external_signals DROP COLUMN IF EXISTS \"AssessedAtUtc\";");
        }
    }
}
