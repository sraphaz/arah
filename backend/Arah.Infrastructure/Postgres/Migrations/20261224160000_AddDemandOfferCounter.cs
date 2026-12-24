using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Negociação dentro da oferta (FASE19): a contraproposta de quem pediu (valor, "quando consegue" e quando foi feita).
    /// Colunas opcionais: a revisão anterior continua funcionando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261224160000_AddDemandOfferCounter")]
    public partial class AddDemandOfferCounter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(name: "CounterPriceCents", table: "demand_offers", type: "bigint", nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "CounterAvailability", table: "demand_offers", type: "character varying(120)", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<DateTime>(
                name: "CounterProposedAtUtc", table: "demand_offers", type: "timestamp with time zone", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CounterProposedAtUtc", table: "demand_offers");
            migrationBuilder.DropColumn(name: "CounterAvailability", table: "demand_offers");
            migrationBuilder.DropColumn(name: "CounterPriceCents", table: "demand_offers");
        }
    }
}
