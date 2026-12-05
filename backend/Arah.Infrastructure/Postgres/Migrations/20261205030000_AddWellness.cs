using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddWellness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bem-estar (FASE51): espaços, serviços, horários e agendamentos (com pagamento e reembolso).
            migrationBuilder.CreateTable(
                name: "wellness_spaces",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CategoriesJson = table.Column<string>(type: "text", nullable: false),
                    OpenToProviders = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wellness_spaces", x => x.Id);
                });
            migrationBuilder.CreateIndex(name: "IX_wellness_spaces_OwnerUserId", table: "wellness_spaces", column: "OwnerUserId");
            migrationBuilder.CreateIndex(name: "IX_wellness_spaces_TerritoryId_Status", table: "wellness_spaces", columns: new[] { "TerritoryId", "Status" });

            migrationBuilder.CreateTable(
                name: "wellness_offerings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SpaceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Format = table.Column<int>(type: "integer", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    PriceCents = table.Column<long>(type: "bigint", nullable: false),
                    PaymentMode = table.Column<int>(type: "integer", nullable: false),
                    Audience = table.Column<int>(type: "integer", nullable: false),
                    CancellationHours = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wellness_offerings", x => x.Id);
                });
            migrationBuilder.CreateIndex(name: "IX_wellness_offerings_ProviderUserId", table: "wellness_offerings", column: "ProviderUserId");
            migrationBuilder.CreateIndex(name: "IX_wellness_offerings_SpaceId", table: "wellness_offerings", column: "SpaceId");
            migrationBuilder.CreateIndex(name: "IX_wellness_offerings_TerritoryId_Status_CreatedAtUtc", table: "wellness_offerings", columns: new[] { "TerritoryId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateTable(
                name: "wellness_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferingId = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SpaceId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wellness_sessions", x => x.Id);
                });
            migrationBuilder.CreateIndex(name: "IX_wellness_sessions_OfferingId_StartsAtUtc", table: "wellness_sessions", columns: new[] { "OfferingId", "StartsAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_wellness_sessions_ProviderUserId_StartsAtUtc", table: "wellness_sessions", columns: new[] { "ProviderUserId", "StartsAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_wellness_sessions_SpaceId_StartsAtUtc", table: "wellness_sessions", columns: new[] { "SpaceId", "StartsAtUtc" });

            migrationBuilder.CreateTable(
                name: "wellness_bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferingId = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceCents = table.Column<long>(type: "bigint", nullable: false),
                    PlatformFeeCents = table.Column<long>(type: "bigint", nullable: false),
                    PaymentMode = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CancellationDeadlineUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HoldExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GatewayPaymentId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PaidAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RefundStatus = table.Column<int>(type: "integer", nullable: false),
                    RefundCents = table.Column<long>(type: "bigint", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wellness_bookings", x => x.Id);
                });
            migrationBuilder.CreateIndex(name: "IX_wellness_bookings_SessionId_Status", table: "wellness_bookings", columns: new[] { "SessionId", "Status" });
            migrationBuilder.CreateIndex(name: "IX_wellness_bookings_SessionId_UserId", table: "wellness_bookings", columns: new[] { "SessionId", "UserId" }, unique: true, filter: "\"Status\" IN (1, 2)");
            migrationBuilder.CreateIndex(name: "IX_wellness_bookings_TerritoryId_UserId", table: "wellness_bookings", columns: new[] { "TerritoryId", "UserId" });
            migrationBuilder.CreateIndex(name: "IX_wellness_bookings_TerritoryId_ProviderUserId_PaidAtUtc", table: "wellness_bookings", columns: new[] { "TerritoryId", "ProviderUserId", "PaidAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_wellness_bookings_RefundStatus_UpdatedAtUtc", table: "wellness_bookings", columns: new[] { "RefundStatus", "UpdatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "wellness_bookings");
            migrationBuilder.DropTable(name: "wellness_sessions");
            migrationBuilder.DropTable(name: "wellness_offerings");
            migrationBuilder.DropTable(name: "wellness_spaces");
        }
    }
}
