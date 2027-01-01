using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Cooperação (FASE65): dias e horários das ofertas de serviço, junto das condições da oferta. Sem horários = nulo.
    /// Lidos só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20270101210000_AddOfferWeeklySlots")]
    public partial class AddOfferWeeklySlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE demand_offer_terms ADD COLUMN IF NOT EXISTS "WeeklySlots" jsonb NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE demand_offer_terms DROP COLUMN IF EXISTS "WeeklySlots";""");
        }
    }
}
