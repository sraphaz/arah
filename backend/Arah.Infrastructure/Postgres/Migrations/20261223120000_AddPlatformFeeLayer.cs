using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arah.Infrastructure.Postgres.Migrations
{
    /// <summary>
    /// Taxa em duas camadas (FASE66, ADR-027). Cria a camada da plataforma com vigência: 4% a partir da migração (pedidos
    /// criados antes continuam no modelo antigo, na taxa e na divisão). Durante a troca de revisão, um pedido criado pela
    /// revisão anterior usa a taxa antiga sobre o valor convertido; a divisão em camadas sempre soma a taxa gravada.
    /// Aceitável enquanto o piloto não movimenta dinheiro real (FASE66, D2). Converte a taxa de cada território, que era a total, em camada do território: percentual
    /// perde os 4% da plataforma e fica entre 0 e 10% (a taxa total se mantém quando possível); fixa vira o padrão de 3%
    /// (a camada do território é percentual). Os valores antigos ficam guardados para o Down. Só SQL; o EF não muda.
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

                        CREATE TABLE IF NOT EXISTS platform_fee_configs_pre_fase66 AS
                            SELECT "Id", "FeeMode", "FeeValue", "UpdatedAtUtc" FROM platform_fee_configs;

                        UPDATE platform_fee_configs
                        SET "FeeValue" = LEAST(GREATEST("FeeValue" - 0.04, 0), 0.10),
                            "UpdatedAtUtc" = now()
                        WHERE "FeeMode" = 1;

                        UPDATE platform_fee_configs
                        SET "FeeMode" = 1, "FeeValue" = 0.03, "UpdatedAtUtc" = now()
                        WHERE "FeeMode" = 2;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF to_regclass('platform_fee_configs_pre_fase66') IS NOT NULL THEN
                        UPDATE platform_fee_configs c
                        SET "FeeMode" = p."FeeMode", "FeeValue" = p."FeeValue", "UpdatedAtUtc" = p."UpdatedAtUtc"
                        FROM platform_fee_configs_pre_fase66 p
                        WHERE c."Id" = p."Id";
                        DROP TABLE platform_fee_configs_pre_fase66;
                    END IF;
                END $$;
                DROP TABLE IF EXISTS platform_layer_rates;
                """);
        }
    }
}
