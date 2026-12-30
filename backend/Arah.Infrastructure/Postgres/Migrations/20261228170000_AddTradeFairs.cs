using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Feira de trocas (FASE20): tipo do evento e o que cada pessoa vai levar. Com padrão ou opcional: a revisão
    /// anterior continua gravando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261228170000_AddTradeFairs")]
    public partial class AddTradeFairs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind", table: "territory_events", type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "General");
            migrationBuilder.AddColumn<string>(
                name: "Bringing", table: "event_participations", type: "character varying(200)", maxLength: 200, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Bringing", table: "event_participations");
            migrationBuilder.DropColumn(name: "Kind", table: "territory_events");
        }
    }
}
