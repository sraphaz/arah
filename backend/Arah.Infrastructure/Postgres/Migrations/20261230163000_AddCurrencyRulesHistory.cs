using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>Histórico das regras da moeda do território (FASE22). Tabela nova: a revisão anterior não a usa.</summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261230163000_AddCurrencyRulesHistory")]
    public partial class AddCurrencyRulesHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "community_wallet_settings_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangesJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_community_wallet_settings_revisions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_community_wallet_settings_revisions_TerritoryId_ChangedAtUtc",
                table: "community_wallet_settings_revisions",
                columns: new[] { "TerritoryId", "ChangedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "community_wallet_settings_revisions");
        }
    }
}
