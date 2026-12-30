using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Regras da reserva automática da hospedagem (FASE18). Opcionais ou com padrão: a revisão anterior continua gravando
    /// durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261227190000_AddStayInstantRules")]
    public partial class AddStayInstantRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "InstantMaxNights", table: "stay_listings", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(name: "InstantMinNoticeDays", table: "stay_listings", type: "integer", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "InstantVerifiedGuestsOnly", table: "stay_listings", type: "boolean", nullable: false, defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "InstantVerifiedGuestsOnly", table: "stay_listings");
            migrationBuilder.DropColumn(name: "InstantMinNoticeDays", table: "stay_listings");
            migrationBuilder.DropColumn(name: "InstantMaxNights", table: "stay_listings");
        }
    }
}
