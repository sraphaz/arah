using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Hospedagem (FASE18): as favoritas de cada pessoa. Tabela nova: a revisão anterior continua funcionando durante a
    /// troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261226180000_AddStayFavorites")]
    public partial class AddStayFavorites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stay_favorites",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stay_favorites", x => new { x.UserId, x.ListingId });
                    table.ForeignKey(
                        name: "FK_stay_favorites_stay_listings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "stay_listings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stay_favorites_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_stay_favorites_ListingId", table: "stay_favorites", column: "ListingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "stay_favorites");
        }
    }
}
