using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>O produto do catálogo ligado à compra coletiva (FASE17). Opcional: a revisão anterior continua gravando durante a troca.</summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261231170000_AddGroupBuyStoreItem")]
    public partial class AddGroupBuyStoreItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<Guid>(name: "StoreItemId", table: "group_buys", type: "uuid", nullable: true);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "StoreItemId", table: "group_buys");
    }
}
