using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>Última posição do entregador durante a corrida (FASE21). Opcional: a revisão anterior continua gravando durante a troca.</summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261231180000_AddCourierLocation")]
    public partial class AddCourierLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(name: "CourierLatitude", table: "delivery_requests", type: "double precision", nullable: true);
            migrationBuilder.AddColumn<double>(name: "CourierLongitude", table: "delivery_requests", type: "double precision", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "CourierLocatedAtUtc", table: "delivery_requests", type: "timestamp with time zone", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CourierLatitude", table: "delivery_requests");
            migrationBuilder.DropColumn(name: "CourierLongitude", table: "delivery_requests");
            migrationBuilder.DropColumn(name: "CourierLocatedAtUtc", table: "delivery_requests");
        }
    }
}
