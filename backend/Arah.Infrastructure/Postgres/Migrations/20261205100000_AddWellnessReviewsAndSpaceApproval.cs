using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddWellnessReviewsAndSpaceApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bem-estar (FASE51): pedido ao espaço (aprovação de quem cuida dele) e avaliações.
            migrationBuilder.AddColumn<int>(name: "SpaceApproval", table: "wellness_offerings", type: "integer", nullable: false, defaultValue: 0);
            // Serviços que já estavam no espaço de outra pessoa entraram pela regra antiga (espaço aberto a outros
            // profissionais), então contam como aceitos (2 = Approved), não como "não precisa" (0 = NotNeeded).
            // Sem isto, um serviço de outra pessoa ficaria marcado como se fosse do próprio dono do espaço.
            migrationBuilder.Sql(
                """
                UPDATE wellness_offerings o SET "SpaceApproval" = 2
                FROM wellness_spaces s
                WHERE o."SpaceId" = s."Id" AND o."ProviderUserId" <> s."OwnerUserId";
                """);
            migrationBuilder.DropIndex(name: "IX_wellness_offerings_SpaceId", table: "wellness_offerings");
            migrationBuilder.CreateIndex(name: "IX_wellness_offerings_SpaceId_SpaceApproval", table: "wellness_offerings", columns: new[] { "SpaceId", "SpaceApproval" });

            migrationBuilder.CreateTable(
                name: "wellness_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferingId = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wellness_reviews", x => x.Id);
                });
            migrationBuilder.CreateIndex(name: "IX_wellness_reviews_BookingId", table: "wellness_reviews", column: "BookingId", unique: true);
            migrationBuilder.CreateIndex(name: "IX_wellness_reviews_OfferingId_CreatedAtUtc", table: "wellness_reviews", columns: new[] { "OfferingId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_wellness_reviews_UserId", table: "wellness_reviews", column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "wellness_reviews");
            migrationBuilder.DropIndex(name: "IX_wellness_offerings_SpaceId_SpaceApproval", table: "wellness_offerings");
            migrationBuilder.DropColumn(name: "SpaceApproval", table: "wellness_offerings");
            migrationBuilder.CreateIndex(name: "IX_wellness_offerings_SpaceId", table: "wellness_offerings", column: "SpaceId");
        }
    }
}
