using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddStays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stay_listings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    HostUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    MaxGuests = table.Column<int>(type: "integer", nullable: false),
                    NightlyPriceCents = table.Column<long>(type: "bigint", nullable: false),
                    MinNights = table.Column<int>(type: "integer", nullable: false),
                    HouseRules = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stay_listings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stay_listings_users_HostUserId",
                        column: x => x.HostUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stay_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    HostUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckIn = table.Column<DateOnly>(type: "date", nullable: false),
                    CheckOut = table.Column<DateOnly>(type: "date", nullable: false),
                    Guests = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    NightlyPriceCents = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stay_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stay_requests_stay_listings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "stay_listings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stay_requests_users_GuestUserId",
                        column: x => x.GuestUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stay_listings_HostUserId",
                table: "stay_listings",
                column: "HostUserId");

            migrationBuilder.CreateIndex(
                name: "IX_stay_listings_TerritoryId_HostUserId",
                table: "stay_listings",
                columns: new[] { "TerritoryId", "HostUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_listings_TerritoryId_Status_CreatedAtUtc",
                table: "stay_listings",
                columns: new[] { "TerritoryId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_requests_GuestUserId",
                table: "stay_requests",
                column: "GuestUserId");

            migrationBuilder.CreateIndex(
                name: "IX_stay_requests_ListingId_GuestUserId",
                table: "stay_requests",
                columns: new[] { "ListingId", "GuestUserId" },
                unique: true,
                filter: "\"Status\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_stay_requests_ListingId_Status_CheckIn",
                table: "stay_requests",
                columns: new[] { "ListingId", "Status", "CheckIn" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_requests_TerritoryId_GuestUserId_CreatedAtUtc",
                table: "stay_requests",
                columns: new[] { "TerritoryId", "GuestUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_requests_TerritoryId_HostUserId_CreatedAtUtc",
                table: "stay_requests",
                columns: new[] { "TerritoryId", "HostUserId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stay_requests");

            migrationBuilder.DropTable(
                name: "stay_listings");
        }
    }
}
