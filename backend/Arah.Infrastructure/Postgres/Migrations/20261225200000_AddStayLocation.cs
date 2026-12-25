using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Hospedagem no mapa (FASE18): o ponto exato e a região aproximada que os outros veem. Colunas opcionais: a
    /// revisão anterior continua funcionando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261225200000_AddStayLocation")]
    public partial class AddStayLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(name: "Latitude", table: "stay_listings", type: "double precision", nullable: true);
            migrationBuilder.AddColumn<double>(name: "Longitude", table: "stay_listings", type: "double precision", nullable: true);
            migrationBuilder.AddColumn<int>(name: "RegionRadiusMeters", table: "stay_listings", type: "integer", nullable: true);
            migrationBuilder.AddColumn<double>(name: "RegionLatitude", table: "stay_listings", type: "double precision", nullable: true);
            migrationBuilder.AddColumn<double>(name: "RegionLongitude", table: "stay_listings", type: "double precision", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RegionLongitude", table: "stay_listings");
            migrationBuilder.DropColumn(name: "RegionLatitude", table: "stay_listings");
            migrationBuilder.DropColumn(name: "RegionRadiusMeters", table: "stay_listings");
            migrationBuilder.DropColumn(name: "Longitude", table: "stay_listings");
            migrationBuilder.DropColumn(name: "Latitude", table: "stay_listings");
        }
    }
}
