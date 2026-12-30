using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>Onde e quando retirar a compra coletiva (FASE17). Opcional: a revisão anterior continua gravando durante a troca.</summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261229170000_AddGroupBuyPickup")]
    public partial class AddGroupBuyPickup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<string>(
                name: "Pickup", table: "group_buys", type: "character varying(160)", maxLength: 160, nullable: true);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "Pickup", table: "group_buys");
    }
}
