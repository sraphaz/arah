using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Hospedagem (FASE18): avaliações de quem se hospedou. Tabela nova: a revisão anterior continua funcionando durante a
    /// troca.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261227140000_AddStayReviews")]
    public partial class AddStayReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stay_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stay_reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stay_reviews_stay_listings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "stay_listings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stay_reviews_stay_requests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "stay_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stay_reviews_users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_stay_reviews_AuthorUserId", table: "stay_reviews", column: "AuthorUserId");
            migrationBuilder.CreateIndex(name: "IX_stay_reviews_ListingId_CreatedAtUtc", table: "stay_reviews", columns: new[] { "ListingId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_stay_reviews_RequestId", table: "stay_reviews", column: "RequestId", unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "stay_reviews");
        }
    }
}
