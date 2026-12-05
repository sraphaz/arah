using Arah.Infrastructure.Postgres;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Sessões (refresh tokens) no banco: só o hash, a pessoa e a validade. A tabela fica fora do modelo do EF
    /// (acessada em SQL por <see cref="PostgresRefreshTokenStore"/>), então o modelo não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261205160000_AddRefreshTokens")]
    public partial class AddRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS refresh_tokens (
                    "TokenHash" character varying(64) NOT NULL PRIMARY KEY,
                    "UserId" uuid NOT NULL,
                    "ExpiresAtUtc" timestamp with time zone NOT NULL
                );
                CREATE INDEX IF NOT EXISTS "IX_refresh_tokens_UserId" ON refresh_tokens ("UserId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS refresh_tokens;");
        }
    }
}
