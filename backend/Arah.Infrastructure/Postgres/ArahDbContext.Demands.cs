using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    /// <summary>Demandas e ofertas (FASE19).</summary>
    private static void ConfigureDemands(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DemandRecord>(entity =>
        {
            entity.ToTable("demands");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Kind).HasConversion<int>();
            entity.Property(d => d.Direction).HasConversion<int>();
            entity.Property(d => d.Wants).HasMaxLength(200);
            entity.Property(d => d.Visibility).HasConversion<int>();
            entity.Property(d => d.Status).HasConversion<int>();
            entity.Property(d => d.Title).HasMaxLength(120).IsRequired();
            entity.Property(d => d.Description).HasMaxLength(2000).IsRequired();
            entity.Property(d => d.Category).HasMaxLength(60);
            entity.Property(d => d.NeededByUtc).HasColumnType("timestamp with time zone");
            entity.Property(d => d.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(d => d.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(d => new { d.TerritoryId, d.Status, d.CreatedAtUtc });
            entity.HasIndex(d => new { d.TerritoryId, d.CreatedByUserId });
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DemandOfferRecord>(entity =>
        {
            entity.ToTable("demand_offers");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Status).HasConversion<int>();
            entity.Property(o => o.Message).HasMaxLength(1000).IsRequired();
            entity.Property(o => o.Availability).HasMaxLength(120);
            entity.Property(o => o.CounterAvailability).HasMaxLength(120);
            entity.Property(o => o.CounterProposedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(o => o.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(o => o.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(o => new { o.DemandId, o.CreatedAtUtc });
            entity.HasIndex(o => o.OfferedByUserId);
            // Uma oferta em aberto (pendente ou escolhida) por pessoa e pedido.
            entity.HasIndex(o => new { o.DemandId, o.OfferedByUserId })
                .IsUnique()
                .HasFilter("\"Status\" IN (1, 2)");
            entity.HasOne<DemandRecord>()
                .WithMany()
                .HasForeignKey(o => o.DemandId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(o => o.OfferedByUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
