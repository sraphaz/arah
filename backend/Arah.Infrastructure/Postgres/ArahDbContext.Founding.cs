using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    public DbSet<TerritoryFoundingRecord> TerritoryFoundings => Set<TerritoryFoundingRecord>();
    public DbSet<MunicipalityTerritoryRecord> MunicipalityTerritories => Set<MunicipalityTerritoryRecord>();

    /// <summary>Fundação de territórios novos e município do IBGE ↔ território.</summary>
    private static void ConfigureTerritoryFounding(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TerritoryFoundingRecord>(entity =>
        {
            entity.ToTable("territory_foundings");
            entity.HasKey(f => f.TerritoryId);
            entity.Property(f => f.StartedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(f => f.EndsAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(f => f.EstablishedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(f => f.FounderUserId);
            entity.HasOne<TerritoryRecord>()
                .WithMany()
                .HasForeignKey(f => f.TerritoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MunicipalityTerritoryRecord>(entity =>
        {
            entity.ToTable("municipality_territories");
            entity.HasKey(m => m.IbgeCode);
            entity.Property(m => m.IbgeCode).ValueGeneratedNever();
            entity.Property(m => m.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(m => m.TerritoryId);
            entity.HasOne<TerritoryRecord>()
                .WithMany()
                .HasForeignKey(m => m.TerritoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
