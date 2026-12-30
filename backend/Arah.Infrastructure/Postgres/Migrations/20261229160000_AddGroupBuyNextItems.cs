using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Votação do que vem na próxima rodada da compra coletiva (FASE17). Com padrão ou opcional: a revisão anterior
    /// continua gravando durante a troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261229160000_AddGroupBuyNextItems")]
    public partial class AddGroupBuyNextItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "ItemsJson", table: "group_buys", type: "text", nullable: false, defaultValue: "[]");
            migrationBuilder.AddColumn<string>(name: "NextItemOptionsJson", table: "group_buys", type: "text", nullable: false, defaultValue: "[]");
            migrationBuilder.AddColumn<string>(name: "NextItemVotesJson", table: "group_buy_participants", type: "text", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NextItemVotesJson", table: "group_buy_participants");
            migrationBuilder.DropColumn(name: "NextItemOptionsJson", table: "group_buys");
            migrationBuilder.DropColumn(name: "ItemsJson", table: "group_buys");
        }
    }
}
