using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Comodidades da hospedagem (FASE18), uma por bit. O padrão 0 (nenhuma) deixa a revisão anterior gravar durante a
    /// troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261226170000_AddStayAmenities")]
    public partial class AddStayAmenities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "Amenities", table: "stay_listings", type: "integer", nullable: false, defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Amenities", table: "stay_listings");
        }
    }
}
