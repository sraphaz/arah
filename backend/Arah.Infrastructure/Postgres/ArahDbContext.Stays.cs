using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    /// <summary>Hospedagem (FASE18).</summary>
    private static void ConfigureStays(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StayListingRecord>(entity =>
        {
            entity.ToTable("stay_listings");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Kind).HasConversion<int>();
            entity.Property(l => l.Status).HasConversion<int>();
            entity.Property(l => l.Title).HasMaxLength(120).IsRequired();
            entity.Property(l => l.Description).HasMaxLength(2000).IsRequired();
            entity.Property(l => l.HouseRules).HasMaxLength(2000).IsRequired();
            entity.Property(l => l.CheckInInstructions).HasMaxLength(2000).IsRequired();
            entity.Property(l => l.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(l => l.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(l => new { l.TerritoryId, l.Status, l.CreatedAtUtc });
            entity.HasIndex(l => new { l.TerritoryId, l.HostUserId });
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(l => l.HostUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StayRequestRecord>(entity =>
        {
            entity.ToTable("stay_requests");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Status).HasConversion<int>();
            entity.Property(r => r.Message).HasMaxLength(500).IsRequired();
            entity.Property(r => r.CheckIn).HasColumnType("date");
            entity.Property(r => r.CheckOut).HasColumnType("date");
            entity.Property(r => r.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.CheckedInAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(r => r.CheckedOutAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(r => new { r.ListingId, r.Status, r.CheckIn });
            entity.HasIndex(r => new { r.TerritoryId, r.GuestUserId, r.CreatedAtUtc });
            entity.HasIndex(r => new { r.TerritoryId, r.HostUserId, r.CreatedAtUtc });
            // Um pedido esperando resposta por pessoa e hospedagem.
            entity.HasIndex(r => new { r.ListingId, r.GuestUserId })
                .IsUnique()
                .HasFilter("\"Status\" = 1");
            entity.HasOne<StayListingRecord>()
                .WithMany()
                .HasForeignKey(r => r.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(r => r.GuestUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StayBlockRecord>(entity =>
        {
            entity.ToTable("stay_blocks");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.From).HasColumnType("date");
            entity.Property(b => b.To).HasColumnType("date");
            entity.Property(b => b.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(b => new { b.ListingId, b.From });
            entity.HasOne<StayListingRecord>()
                .WithMany()
                .HasForeignKey(b => b.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StayFavoriteRecord>(entity =>
        {
            entity.ToTable("stay_favorites");
            entity.HasKey(f => new { f.UserId, f.ListingId });
            entity.Property(f => f.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(f => f.ListingId);
            entity.HasOne<StayListingRecord>()
                .WithMany()
                .HasForeignKey(f => f.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StayReviewRecord>(entity =>
        {
            entity.ToTable("stay_reviews");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Comment).HasMaxLength(1000);
            entity.Property(r => r.CreatedAtUtc).HasColumnType("timestamp with time zone");
            // Uma avaliação por estadia.
            entity.HasIndex(r => r.RequestId).IsUnique();
            entity.HasIndex(r => new { r.ListingId, r.CreatedAtUtc });
            entity.HasIndex(r => r.AuthorUserId);
            entity.HasOne<StayRequestRecord>()
                .WithMany()
                .HasForeignKey(r => r.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<StayListingRecord>()
                .WithMany()
                .HasForeignKey(r => r.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(r => r.AuthorUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
