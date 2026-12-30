using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Preços da hospedagem para uma semana ou um mês (FASE18). Colunas opcionais: a revisão anterior continua gravando
    /// durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261227170000_AddStayLongStayPrices")]
    public partial class AddStayLongStayPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(name: "WeekNightlyPriceCents", table: "stay_listings", type: "bigint", nullable: true);
            migrationBuilder.AddColumn<long>(name: "MonthNightlyPriceCents", table: "stay_listings", type: "bigint", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "MonthNightlyPriceCents", table: "stay_listings");
            migrationBuilder.DropColumn(name: "WeekNightlyPriceCents", table: "stay_listings");
        }
    }
}
