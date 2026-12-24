using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Negociação dentro da oferta (FASE19): a contraproposta de quem pediu (identificador, valor e "quando consegue").
    /// Colunas opcionais: a revisão anterior continua funcionando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261224160000_AddDemandOfferCounter")]
    public partial class AddDemandOfferCounter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(name: "CounterId", table: "demand_offers", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<long>(name: "CounterPriceCents", table: "demand_offers", type: "bigint", nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "CounterAvailability", table: "demand_offers", type: "character varying(120)", maxLength: 120, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CounterAvailability", table: "demand_offers");
            migrationBuilder.DropColumn(name: "CounterPriceCents", table: "demand_offers");
            migrationBuilder.DropColumn(name: "CounterId", table: "demand_offers");
        }
    }
}
