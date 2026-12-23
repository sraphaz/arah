using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Taxa em duas camadas (FASE66, ADR-027). Cria a camada da plataforma com vigência (4% a partir de agora: pedidos
    /// criados antes continuam com a divisão antiga) e converte a taxa percentual de cada território, que era a taxa
    /// total, em camada do território: tira os 4% da plataforma e limita a 0–10% (a taxa total se mantém quando
    /// possível). Lida só por SQL; o modelo do EF não muda.
    /// </summary>
    [DbContext(typeof(ArahDbContext))]
    [Migration("20261223120000_AddPlatformFeeLayer")]
    public partial class AddPlatformFeeLayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS platform_layer_rates (
                    "Id" uuid NOT NULL,
                    "Percent" numeric(5,2) NOT NULL,
                    "EffectiveFromUtc" timestamp with time zone NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "CreatedByUserId" uuid NULL,
                    CONSTRAINT "PK_platform_layer_rates" PRIMARY KEY ("Id")
                );

                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM platform_layer_rates) THEN
                        INSERT INTO platform_layer_rates ("Id", "Percent", "EffectiveFromUtc", "CreatedAtUtc", "CreatedByUserId")
                        VALUES ('a4a4a4a4-0000-4000-8000-000000000066', 4.00, now(), now(), NULL);

                        UPDATE platform_fee_configs
                        SET "FeeValue" = LEAST(GREATEST("FeeValue" - 0.04, 0), 0.10),
                            "UpdatedAtUtc" = now()
                        WHERE "FeeMode" = 1;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS platform_layer_rates;");
        }
    }
}
