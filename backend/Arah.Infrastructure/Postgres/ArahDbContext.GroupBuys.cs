using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    /// <summary>Compras coletivas (FASE17).</summary>
    private static void ConfigureGroupBuys(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GroupBuyRecord>(entity =>
        {
            entity.ToTable("group_buys");
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Status).HasConversion<int>();
            entity.Property(g => g.Recurrence).HasConversion<int>();
            entity.Property(g => g.Title).HasMaxLength(120).IsRequired();
            entity.Property(g => g.Description).HasMaxLength(2000).IsRequired();
            entity.Property(g => g.Unit).HasMaxLength(30).IsRequired();
            entity.Property(g => g.TiersJson).IsRequired();
            entity.Property(g => g.ItemsJson).IsRequired();
            entity.Property(g => g.NextItemOptionsJson).IsRequired();
            entity.Property(g => g.Pickup).HasMaxLength(160);
            entity.Property(g => g.DeadlineUtc).HasColumnType("timestamp with time zone");
            entity.Property(g => g.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(g => g.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(g => new { g.TerritoryId, g.Status, g.DeadlineUtc });
            entity.HasIndex(g => new { g.TerritoryId, g.OrganizerUserId });
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(g => g.OrganizerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GroupBuyParticipantRecord>(entity =>
        {
            entity.ToTable("group_buy_participants");
            entity.HasKey(p => new { p.GroupBuyId, p.UserId });
            entity.Property(p => p.JoinedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(p => p.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(p => p.UserId);
            entity.HasOne<GroupBuyRecord>()
                .WithMany()
                .HasForeignKey(p => p.GroupBuyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
