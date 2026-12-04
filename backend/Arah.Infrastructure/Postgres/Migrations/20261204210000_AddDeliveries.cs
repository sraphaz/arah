using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Entregas entre vizinhos (FASE21): entregadores e pedidos de entrega.
            migrationBuilder.CreateTable(
                name: "courier_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Vehicle = table.Column<int>(type: "integer", nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_courier_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_courier_profiles_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "delivery_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourierUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Pickup = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Dropoff = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Size = table.Column<int>(type: "integer", nullable: false),
                    FeeCents = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PickedUpAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_delivery_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_delivery_requests_users_RequesterUserId",
                        column: x => x.RequesterUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_courier_profiles_UserId", table: "courier_profiles", column: "UserId");
            migrationBuilder.CreateIndex(name: "IX_courier_profiles_TerritoryId_IsAvailable", table: "courier_profiles", columns: new[] { "TerritoryId", "IsAvailable" });
            migrationBuilder.CreateIndex(name: "IX_courier_profiles_TerritoryId_UserId", table: "courier_profiles", columns: new[] { "TerritoryId", "UserId" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_delivery_requests_RequesterUserId", table: "delivery_requests", column: "RequesterUserId");
            migrationBuilder.CreateIndex(name: "IX_delivery_requests_TerritoryId_CourierUserId_Status", table: "delivery_requests", columns: new[] { "TerritoryId", "CourierUserId", "Status" });
            migrationBuilder.CreateIndex(name: "IX_delivery_requests_TerritoryId_RequesterUserId_CreatedAtUtc", table: "delivery_requests", columns: new[] { "TerritoryId", "RequesterUserId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_delivery_requests_TerritoryId_Status_CreatedAtUtc", table: "delivery_requests", columns: new[] { "TerritoryId", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "delivery_requests");
            migrationBuilder.DropTable(name: "courier_profiles");
        }
    }
}
