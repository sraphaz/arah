using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckoutGatewayPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Mercado: a cobrança do gateway fica no pedido, para o estorno devolver o dinheiro nela.
            migrationBuilder.AddColumn<string>(
                name: "GatewayPaymentId",
                table: "checkouts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "GatewayPaymentId", table: "checkouts");
        }
    }
}
