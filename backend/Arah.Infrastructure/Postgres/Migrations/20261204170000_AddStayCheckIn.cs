using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddStayCheckIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CheckInInstructions",
                table: "stay_listings",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "CleaningFeeCents",
                table: "stay_listings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "InstantBook",
                table: "stay_listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedInAtUtc",
                table: "stay_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedOutAtUtc",
                table: "stay_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CleaningFeeCents",
                table: "stay_requests",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CheckInInstructions", table: "stay_listings");
            migrationBuilder.DropColumn(name: "CleaningFeeCents", table: "stay_listings");
            migrationBuilder.DropColumn(name: "InstantBook", table: "stay_listings");
            migrationBuilder.DropColumn(name: "CheckedInAtUtc", table: "stay_requests");
            migrationBuilder.DropColumn(name: "CheckedOutAtUtc", table: "stay_requests");
            migrationBuilder.DropColumn(name: "CleaningFeeCents", table: "stay_requests");
        }
    }
}
