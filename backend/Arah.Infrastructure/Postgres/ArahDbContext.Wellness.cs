using Arah.Infrastructure.Postgres.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arah.Infrastructure.Postgres;

public sealed partial class ArahDbContext
{
    public DbSet<WellnessSpaceRecord> WellnessSpaces => Set<WellnessSpaceRecord>();
    public DbSet<WellnessOfferingRecord> WellnessOfferings => Set<WellnessOfferingRecord>();
    public DbSet<WellnessSessionRecord> WellnessSessions => Set<WellnessSessionRecord>();
    public DbSet<WellnessBookingRecord> WellnessBookings => Set<WellnessBookingRecord>();
    public DbSet<WellnessReviewRecord> WellnessReviews => Set<WellnessReviewRecord>();

    // Bem-estar (FASE51): espaços, serviços, horários e agendamentos.
    private static void ConfigureWellness(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WellnessSpaceRecord>(entity =>
        {
            entity.ToTable("wellness_spaces");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).HasMaxLength(120).IsRequired();
            entity.Property(s => s.Description).HasMaxLength(2000).IsRequired();
            entity.Property(s => s.Address).HasMaxLength(200).IsRequired();
            entity.Property(s => s.CategoriesJson).HasColumnType("text").IsRequired();
            entity.Property(s => s.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(s => s.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(s => new { s.TerritoryId, s.Status });
            entity.HasIndex(s => s.OwnerUserId);
        });

        modelBuilder.Entity<WellnessOfferingRecord>(entity =>
        {
            entity.ToTable("wellness_offerings");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Title).HasMaxLength(120).IsRequired();
            entity.Property(o => o.Category).HasMaxLength(40).IsRequired();
            entity.Property(o => o.Description).HasMaxLength(2000).IsRequired();
            entity.Property(o => o.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(o => o.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(o => new { o.TerritoryId, o.Status, o.CreatedAtUtc });
            entity.HasIndex(o => o.ProviderUserId);
            entity.HasIndex(o => new { o.SpaceId, o.SpaceApproval });
        });

        modelBuilder.Entity<WellnessSessionRecord>(entity =>
        {
            entity.ToTable("wellness_sessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.StartsAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(s => s.EndsAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(s => s.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(s => s.CancelledAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(s => new { s.OfferingId, s.StartsAtUtc });
            entity.HasIndex(s => new { s.SpaceId, s.StartsAtUtc });
            entity.HasIndex(s => new { s.ProviderUserId, s.StartsAtUtc });
        });

        modelBuilder.Entity<WellnessBookingRecord>(entity =>
        {
            entity.ToTable("wellness_bookings");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.GatewayPaymentId).HasMaxLength(200);
            entity.Property(b => b.CancellationDeadlineUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.HoldExpiresAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.CreatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.UpdatedAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.PaidAtUtc).HasColumnType("timestamp with time zone");
            entity.Property(b => b.CancelledAtUtc).HasColumnType("timestamp with time zone");
            entity.HasIndex(b => new { b.SessionId, b.Status });
            // Garantia final: uma vaga ativa (confirmada ou esperando Pix) por pessoa e horário.
            entity.HasIndex(b => new { b.SessionId, b.UserId }).IsUnique().HasFilter("\"Status\" IN (1, 2)");
            entity.HasIndex(b => new { b.TerritoryId, b.UserId });
            entity.HasIndex(b => new { b.TerritoryId, b.ProviderUserId, b.PaidAtUtc });
            // Estornos pendentes que o worker tenta de novo.
            entity.HasIndex(b => new { b.RefundStatus, b.UpdatedAtUtc });
        });

        modelBuilder.Entity<WellnessReviewRecord>(entity =>
        {
            entity.ToTable("wellness_reviews");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Comment).HasMaxLength(1000);
            entity.Property(r => r.CreatedAtUtc).HasColumnType("timestamp with time zone");
            // Uma avaliação por agendamento.
            entity.HasIndex(r => r.BookingId).IsUnique();
            entity.HasIndex(r => new { r.OfferingId, r.CreatedAtUtc });
            entity.HasIndex(r => r.UserId);
        });
    }
}
