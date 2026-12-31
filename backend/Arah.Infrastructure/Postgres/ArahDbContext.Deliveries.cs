using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    /// <summary>Entregas entre vizinhos (FASE21).</summary>
    private static void ConfigureDeliveries(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CourierProfileRecord>(entity =>
        {
            entity.ToTable("courier_profiles");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Vehicle).HasConversion<int>();
            entity.Property(c => c.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(c => c.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(c => new { c.TerritoryId, c.UserId }).IsUnique();
            entity.HasIndex(c => new { c.TerritoryId, c.IsAvailable });
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DeliveryRequestRecord>(entity =>
        {
            entity.ToTable("delivery_requests");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Size).HasConversion<int>();
            entity.Property(r => r.Status).HasConversion<int>();
            entity.Property(r => r.Pickup).HasMaxLength(160).IsRequired();
            entity.Property(r => r.Dropoff).HasMaxLength(160).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(500).IsRequired();
            entity.Property(r => r.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.AcceptedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.PickedUpAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.DeliveredAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.CourierLocatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(r => new { r.TerritoryId, r.Status, r.CreatedAtUtc });
            entity.HasIndex(r => new { r.TerritoryId, r.RequesterUserId, r.CreatedAtUtc });
            entity.HasIndex(r => new { r.TerritoryId, r.CourierUserId, r.Status });
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(r => r.RequesterUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
