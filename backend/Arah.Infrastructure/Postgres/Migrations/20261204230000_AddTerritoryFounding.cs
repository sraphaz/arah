using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddTerritoryFounding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fundação de territórios novos: uma por território (a chave decide quem chegou primeiro).
            migrationBuilder.CreateTable(
                name: "territory_foundings",
                columns: table => new
                {
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    FounderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FounderCapabilityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResidentGoal = table.Column<int>(type: "integer", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EstablishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_territory_foundings", x => x.TerritoryId);
                    table.ForeignKey(
                        name: "FK_territory_foundings_territories_TerritoryId",
                        column: x => x.TerritoryId,
                        principalTable: "territories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Município do IBGE ↔ território: dois cadastros ao mesmo tempo não criam dois territórios.
            migrationBuilder.CreateTable(
                name: "municipality_territories",
                columns: table => new
                {
                    IbgeCode = table.Column<int>(type: "integer", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_municipality_territories", x => x.IbgeCode);
                    table.ForeignKey(
                        name: "FK_municipality_territories_territories_TerritoryId",
                        column: x => x.TerritoryId,
                        principalTable: "territories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_territory_foundings_FounderUserId", table: "territory_foundings", column: "FounderUserId");
            migrationBuilder.CreateIndex(name: "IX_municipality_territories_TerritoryId", table: "municipality_territories", column: "TerritoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "municipality_territories");
            migrationBuilder.DropTable(name: "territory_foundings");
        }
    }
}
