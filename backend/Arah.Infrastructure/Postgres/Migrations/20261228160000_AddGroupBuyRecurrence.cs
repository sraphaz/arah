using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Repetição da compra coletiva (FASE17). Com padrão ou opcional: a revisão anterior continua gravando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261228160000_AddGroupBuyRecurrence")]
    public partial class AddGroupBuyRecurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "Recurrence", table: "group_buys", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<Guid>(name: "NextRoundId", table: "group_buys", type: "uuid", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NextRoundId", table: "group_buys");
            migrationBuilder.DropColumn(name: "Recurrence", table: "group_buys");
        }
    }
}
