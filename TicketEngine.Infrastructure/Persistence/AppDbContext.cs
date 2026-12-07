using Microsoft.EntityFrameworkCore;
using TicketEngine.Domain.Entities;

namespace TicketEngine.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<PhoneOtpVerification> PhoneOtpVerifications => Set<PhoneOtpVerification>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<BenchmarkRun> BenchmarkRuns => Set<BenchmarkRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(200).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(20).IsRequired();
            entity.HasIndex(u => u.PhoneNumber).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<PhoneOtpVerification>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(p => p.PhoneNumber);
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Venue).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.RowLabel).HasMaxLength(10).IsRequired();
            entity.Property(s => s.Price).HasPrecision(10, 2);

            entity.HasIndex(s => new { s.EventId, s.Status });
            entity.HasIndex(s => new { s.EventId, s.RowLabel, s.SeatNumber }).IsUnique();

            entity.Property(s => s.RowVersion)
                  .HasColumnName("xmin")
                  .HasColumnType("xid")
                  .ValueGeneratedOnAddOrUpdate()
                  .IsConcurrencyToken();

            entity.HasOne(s => s.Event)
                  .WithMany(e => e.Seats)
                  .HasForeignKey(s => s.EventId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.AmountPaid).HasPrecision(10, 2);
            entity.HasIndex(b => b.SeatId).IsUnique();
            entity.HasIndex(b => b.IdempotencyKey).IsUnique();
            entity.HasIndex(b => b.UserId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(i => i.Key);
            entity.Property(i => i.Key).HasMaxLength(128);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.EventType).HasMaxLength(100).IsRequired();
            entity.Property(o => o.Status).HasMaxLength(32).IsRequired();
            entity.Property(o => o.LastError).HasMaxLength(1000);
            entity.HasIndex(o => new { o.Status, o.NextRetryAtUtc, o.CreatedAtUtc });
        });

        modelBuilder.Entity<BenchmarkRun>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Label).HasMaxLength(150).IsRequired();
            entity.Property(b => b.Environment).HasMaxLength(32).IsRequired();
            entity.HasIndex(b => b.CreatedAtUtc);
        });
    }
}
