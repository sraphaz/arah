using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    /// <summary>"Receber pelo Arah" (FASE7): uma conta de recebimento por pessoa.</summary>
    private static void ConfigureReceivingAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReceivingAccountRecord>(entity =>
        {
            entity.ToTable("receiving_accounts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.DocumentType).HasConversion<int>();
            entity.Property(a => a.PixKeyType).HasConversion<int>();
            entity.Property(a => a.Status).HasConversion<int>();
            entity.Property(a => a.HolderName).HasMaxLength(120).IsRequired();
            entity.Property(a => a.Document).HasMaxLength(14).IsRequired();
            entity.Property(a => a.PixKey).HasMaxLength(77).IsRequired();
            entity.Property(a => a.ProviderAccountId).HasMaxLength(100);
            entity.Property(a => a.StatusReason).HasMaxLength(500);
            entity.Property(a => a.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(a => a.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(a => a.UserId).IsUnique();
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
