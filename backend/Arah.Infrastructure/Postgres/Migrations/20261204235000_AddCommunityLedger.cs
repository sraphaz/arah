using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Carteira territorial (FASE22): livro de lançamentos em Aratá, só acrescenta.
            migrationBuilder.CreateTable(
                name: "community_ledger_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CounterpartyUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Note = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_community_ledger_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_community_ledger_entries_users_AccountUserId",
                        column: x => x.AccountUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(name: "IX_community_ledger_entries_OperationId", table: "community_ledger_entries", column: "OperationId");
            migrationBuilder.CreateIndex(name: "IX_community_ledger_entries_AccountUserId_CreatedAtUtc", table: "community_ledger_entries", columns: new[] { "AccountUserId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex(
                name: "IX_community_ledger_entries_AccountUserId_IdempotencyKey",
                table: "community_ledger_entries",
                columns: new[] { "AccountUserId", "IdempotencyKey" },
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");
            migrationBuilder.CreateIndex(name: "IX_community_ledger_entries_TerritoryId_AccountUserId_CreatedAtUtc", table: "community_ledger_entries", columns: new[] { "TerritoryId", "AccountUserId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex(name: "IX_community_ledger_entries_TerritoryId_Kind_CreatedAtUtc", table: "community_ledger_entries", columns: new[] { "TerritoryId", "Kind", "CreatedAtUtc" });

            // Moeda de cada território (nome, símbolo, tetos e atalhos); sem linha, valem os padrões do deploy.
            migrationBuilder.CreateTable(
                name: "community_wallet_settings",
                columns: table => new
                {
                    TerritoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyName = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CurrencySymbol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    MonthlyCreditCap = table.Column<long>(type: "bigint", nullable: false),
                    MaxTransfer = table.Column<long>(type: "bigint", nullable: false),
                    MaxCredit = table.Column<long>(type: "bigint", nullable: false),
                    TransferPresets = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreditPresets = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_community_wallet_settings", x => x.TerritoryId);
                });

            // Saldos vêm da soma dos lançamentos: o banco recusa editar ou apagar.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION community_ledger_append_only() RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'community_ledger_entries is append-only';
                END;
                $$ LANGUAGE plpgsql;
                CREATE TRIGGER community_ledger_entries_append_only
                    BEFORE UPDATE OR DELETE ON community_ledger_entries
                    FOR EACH ROW EXECUTE FUNCTION community_ledger_append_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS community_ledger_entries_append_only ON community_ledger_entries;
                DROP FUNCTION IF EXISTS community_ledger_append_only();
                """);
            migrationBuilder.DropTable(name: "community_wallet_settings");
            migrationBuilder.DropTable(name: "community_ledger_entries");
        }
    }
}
