using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddMerchantFiscalProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Cadastro fiscal da loja (FASE62.a): CPF/CNPJ, razão social, município do ISS, regime e KYC.
            migrationBuilder.CreateTable(
                name: "merchant_fiscal_profiles",
                columns: table => new
                {
                    StoreId = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxIdType = table.Column<int>(type: "integer", nullable: false),
                    TaxId = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    LegalName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MunicipalityIbge = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    TaxRegime = table.Column<int>(type: "integer", nullable: false),
                    Cnae = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    KycStatus = table.Column<int>(type: "integer", nullable: false),
                    ReviewNote = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_merchant_fiscal_profiles", x => x.StoreId);
                });

            migrationBuilder.CreateIndex(name: "IX_merchant_fiscal_profiles_OwnerUserId", table: "merchant_fiscal_profiles", column: "OwnerUserId");
            migrationBuilder.CreateIndex(name: "IX_merchant_fiscal_profiles_KycStatus_SubmittedAtUtc", table: "merchant_fiscal_profiles", columns: new[] { "KycStatus", "SubmittedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "merchant_fiscal_profiles");
        }
    }
}
