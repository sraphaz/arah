using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Salvos do Mercado: cada pessoa guarda itens para ver depois (aba Mercado de Salvos).
    /// Lida só por SQL (PostgresSavedStoreItemStore); o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261219120000_AddSavedStoreItems")]
    public partial class AddSavedStoreItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS saved_store_items (
                    "UserId" uuid NOT NULL,
                    "ItemId" uuid NOT NULL,
                    "TerritoryId" uuid NOT NULL,
                    "SavedAtUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_saved_store_items" PRIMARY KEY ("UserId", "ItemId")
                );
                CREATE INDEX IF NOT EXISTS "IX_saved_store_items_user_saved"
                    ON saved_store_items ("UserId", "SavedAtUtc" DESC);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TABLE IF EXISTS saved_store_items;""");
        }
    }
}
