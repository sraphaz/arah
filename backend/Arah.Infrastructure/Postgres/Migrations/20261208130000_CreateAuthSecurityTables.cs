using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Segurança de login (auditoria 08/12): desafios de 2FA fora da memória do processo, e-mail confirmado,
    /// revogação de tokens de acesso por pessoa e tentativas de senha por conta. Lidas só por SQL; o modelo do EF não muda.
    /// Contas que já existiam contam como e-mail confirmado (a exigência vale para cadastros novos).
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261208130000_CreateAuthSecurityTables")]
    public partial class CreateAuthSecurityTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS two_factor_challenges (
                    "Id" character varying(64) NOT NULL,
                    "UserId" uuid NOT NULL,
                    "ExpiresAtUtc" timestamp with time zone NOT NULL,
                    "FailedAttempts" integer NOT NULL DEFAULT 0,
                    CONSTRAINT "PK_two_factor_challenges" PRIMARY KEY ("Id")
                );
                CREATE INDEX IF NOT EXISTS "IX_two_factor_challenges_ExpiresAtUtc" ON two_factor_challenges ("ExpiresAtUtc");

                CREATE TABLE IF NOT EXISTS user_security_state (
                    "UserId" uuid NOT NULL,
                    "EmailConfirmedAtUtc" timestamp with time zone NULL,
                    "SessionsRevokedAtUtc" timestamp with time zone NULL,
                    CONSTRAINT "PK_user_security_state" PRIMARY KEY ("UserId")
                );

                CREATE TABLE IF NOT EXISTS login_attempts (
                    "Key" character varying(128) NOT NULL,
                    "Count" integer NOT NULL,
                    "WindowStartUtc" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_login_attempts" PRIMARY KEY ("Key")
                );

                INSERT INTO user_security_state ("UserId", "EmailConfirmedAtUtc")
                SELECT "Id", "CreatedAtUtc" FROM users
                ON CONFLICT ("UserId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS login_attempts;
                DROP TABLE IF EXISTS user_security_state;
                DROP TABLE IF EXISTS two_factor_challenges;
                """);
        }
    }
}
