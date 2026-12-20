using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Projetos do território (FASE63, ADR-026): o agregado vai em <c>Document</c> (jsonb); situação, categoria,
    /// visibilidade, datas, versão e participantes ficam em colunas para filtrar. Lida só por SQL
    /// (PostgresTerritoryProjectStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261220120000_AddTerritoryProjects")]
    public partial class AddTerritoryProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS territory_projects (
                    "Id" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "Status" smallint NOT NULL,
                    "Category" smallint NOT NULL,
                    "Visibility" smallint NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NOT NULL,
                    "Version" integer NOT NULL,
                    "ParticipantIds" uuid[] NOT NULL,
                    "Document" jsonb NOT NULL,
                    CONSTRAINT "PK_territory_projects" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_territory_projects_territory_status_updated"
                    ON territory_projects ("TerritoryId", "Status", "UpdatedAtUtc" DESC);
                CREATE INDEX IF NOT EXISTS "IX_territory_projects_participants"
                    ON territory_projects USING GIN ("ParticipantIds");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TABLE IF EXISTS territory_projects;""");
        }
    }
}
