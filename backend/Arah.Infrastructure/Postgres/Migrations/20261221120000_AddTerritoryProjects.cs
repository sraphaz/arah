using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Projetos do território (FASE63): projeto, participantes, seguidores, necessidades,
    /// compromissos e histórico. Lidos só por SQL (PostgresProjectRepository); o modelo do EF
    /// não muda. Uma pessoa tem no máximo um compromisso em aberto por necessidade.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261221120000_AddTerritoryProjects")]
    public partial class AddTerritoryProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS projects (
                    "Id" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "CreatedByUserId" uuid NOT NULL,
                    "Title" character varying(120) NOT NULL,
                    "Goal" character varying(2000) NOT NULL,
                    "Area" smallint NOT NULL,
                    "Status" smallint NOT NULL,
                    "Steps" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    "HiddenByModeration" boolean NOT NULL DEFAULT false,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_projects" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_projects_territory_updated"
                    ON projects ("TerritoryId", "UpdatedAtUtc" DESC) WHERE "HiddenByModeration" = false;

                CREATE TABLE IF NOT EXISTS project_participants (
                    "ProjectId" uuid NOT NULL REFERENCES projects ("Id") ON DELETE CASCADE,
                    "UserId" uuid NOT NULL,
                    "Role" smallint NOT NULL,
                    "JoinedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_project_participants" PRIMARY KEY ("ProjectId", "UserId")
                );
                CREATE INDEX IF NOT EXISTS "IX_project_participants_user" ON project_participants ("UserId");

                CREATE TABLE IF NOT EXISTS project_followers (
                    "ProjectId" uuid NOT NULL REFERENCES projects ("Id") ON DELETE CASCADE,
                    "UserId" uuid NOT NULL,
                    "FollowedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_project_followers" PRIMARY KEY ("ProjectId", "UserId")
                );
                CREATE INDEX IF NOT EXISTS "IX_project_followers_user" ON project_followers ("UserId");

                CREATE TABLE IF NOT EXISTS project_needs (
                    "Id" uuid NOT NULL,
                    "ProjectId" uuid NOT NULL REFERENCES projects ("Id") ON DELETE CASCADE,
                    "Title" character varying(120) NOT NULL,
                    "Kind" smallint NOT NULL,
                    "Requested" integer NOT NULL,
                    "Unit" character varying(30) NOT NULL,
                    "Order" integer NOT NULL,
                    CONSTRAINT "PK_project_needs" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_project_needs_project" ON project_needs ("ProjectId", "Order");

                CREATE TABLE IF NOT EXISTS project_commitments (
                    "Id" uuid NOT NULL,
                    "ProjectId" uuid NOT NULL REFERENCES projects ("Id") ON DELETE CASCADE,
                    "NeedId" uuid NOT NULL REFERENCES project_needs ("Id") ON DELETE CASCADE,
                    "UserId" uuid NOT NULL,
                    "Quantity" integer NOT NULL,
                    "Note" character varying(500) NULL,
                    "Status" smallint NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_project_commitments" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_project_commitments_project" ON project_commitments ("ProjectId", "CreatedAtUtc");
                CREATE INDEX IF NOT EXISTS "IX_project_commitments_user" ON project_commitments ("UserId");
                CREATE UNIQUE INDEX IF NOT EXISTS "UX_project_commitments_need_user_open"
                    ON project_commitments ("NeedId", "UserId") WHERE "Status" IN (1, 2);

                CREATE TABLE IF NOT EXISTS project_history (
                    "Id" uuid NOT NULL,
                    "ProjectId" uuid NOT NULL REFERENCES projects ("Id") ON DELETE CASCADE,
                    "ActorUserId" uuid NOT NULL,
                    "Change" character varying(200) NOT NULL,
                    "AtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_project_history" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_project_history_project" ON project_history ("ProjectId", "AtUtc" DESC);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS project_history;
                DROP TABLE IF EXISTS project_commitments;
                DROP TABLE IF EXISTS project_needs;
                DROP TABLE IF EXISTS project_followers;
                DROP TABLE IF EXISTS project_participants;
                DROP TABLE IF EXISTS projects;
                """);
        }
    }
}
