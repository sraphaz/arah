using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>"Produzo aqui" na loja (FASE17). Com valor padrão: a revisão anterior continua gravando durante a troca.</summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261231160000_AddStoreProducesLocally")]
    public partial class AddStoreProducesLocally : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<bool>(
                name: "ProducesLocally", table: "territory_stores", type: "boolean", nullable: false, defaultValue: false);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "ProducesLocally", table: "territory_stores");
    }
}
