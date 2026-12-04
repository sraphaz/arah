using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupBuys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "group_buys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    GoalQuantity = table.Column<int>(type: "integer", nullable: false),
                    TiersJson = table.Column<string>(type: "text", nullable: false),
                    DeadlineUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_buys", x => x.Id);
                    table.ForeignKey(
                        name: "FK_group_buys_users_OrganizerUserId",
                        column: x => x.OrganizerUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "group_buy_participants",
                columns: table => new
                {
                    GroupBuyId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    JoinedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_buy_participants", x => new { x.GroupBuyId, x.UserId });
                    table.ForeignKey(
                        name: "FK_group_buy_participants_group_buys_GroupBuyId",
                        column: x => x.GroupBuyId,
                        principalTable: "group_buys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_group_buy_participants_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_group_buy_participants_UserId",
                table: "group_buy_participants",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_group_buys_OrganizerUserId",
                table: "group_buys",
                column: "OrganizerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_group_buys_TerritoryId_OrganizerUserId",
                table: "group_buys",
                columns: new[] { "TerritoryId", "OrganizerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_group_buys_TerritoryId_Status_DeadlineUtc",
                table: "group_buys",
                columns: new[] { "TerritoryId", "Status", "DeadlineUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "group_buy_participants");

            migrationBuilder.DropTable(
                name: "group_buys");
        }
    }
}
