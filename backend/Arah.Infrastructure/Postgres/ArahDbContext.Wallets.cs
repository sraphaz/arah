using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    public DbSet<CommunityLedgerEntryRecord> CommunityLedgerEntries => Set<CommunityLedgerEntryRecord>();

    /// <summary>Carteira territorial (FASE22): livro de lançamentos, só acrescenta.</summary>
    private static void ConfigureCommunityWallets(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CommunityLedgerEntryRecord>(entity =>
        {
            entity.ToTable("community_ledger_entries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Kind).HasConversion<int>();
            entity.Property(e => e.Note).HasMaxLength(140);
            entity.Property(e => e.IdempotencyKey).HasMaxLength(120);
            entity.Property(e => e.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(e => new { e.TerritoryId, e.AccountUserId, e.CreatedAtUtc });
            entity.HasIndex(e => new { e.TerritoryId, e.Kind, e.CreatedAtUtc });
            entity.HasIndex(e => new { e.AccountUserId, e.CreatedAtUtc });
            entity.HasIndex(e => e.OperationId);
            // Repetir um pedido com a mesma chave não lança de novo.
            entity.HasIndex(e => new { e.AccountUserId, e.IdempotencyKey })
                .IsUnique()
                .HasFilter("\"IdempotencyKey\" IS NOT NULL");
            // A conta excluída é anonimizada, não apagada: o livro nunca perde lançamentos.
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(e => e.AccountUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
