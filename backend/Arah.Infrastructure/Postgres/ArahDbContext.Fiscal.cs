using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    private static void ConfigureFiscal(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TerritoryFiscalPackBindingRecord>(entity =>
        {
            entity.ToTable("territory_fiscal_pack_bindings");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.PackId).HasMaxLength(64).IsRequired();
            entity.Property(b => b.Status).IsRequired();
            entity.Property(b => b.MunicipalityIbge).HasMaxLength(7);
            entity.Property(b => b.ActivatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(b => b.TerritoryId).IsUnique();
        });

        modelBuilder.Entity<TerritoryPaymentMethodsConfigRecord>(entity =>
        {
            entity.ToTable("territory_payment_methods_configs");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.MethodsCsv).HasMaxLength(128).IsRequired();
            entity.Property(c => c.PspProvider).HasMaxLength(64);
            entity.Property(c => c.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(c => c.TerritoryId).IsUnique();
        });

        // Cadastro fiscal da loja (FASE62.a): um por loja; a fila da conferência lê por situação.
        modelBuilder.Entity<MerchantFiscalProfileRecord>(entity =>
        {
            entity.ToTable("merchant_fiscal_profiles");
            entity.HasKey(p => p.StoreId);
            entity.Property(p => p.TaxId).HasMaxLength(14).IsRequired();
            entity.Property(p => p.LegalName).HasMaxLength(150).IsRequired();
            entity.Property(p => p.MunicipalityIbge).HasMaxLength(7).IsRequired();
            entity.Property(p => p.Cnae).HasMaxLength(7);
            entity.Property(p => p.ReviewNote).HasMaxLength(300);
            entity.Property(p => p.SubmittedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(p => p.ReviewedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(p => p.OwnerUserId);
            entity.HasIndex(p => new { p.KycStatus, p.SubmittedAtUtc });
        });
    }
}
