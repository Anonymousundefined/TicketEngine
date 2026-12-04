using Microsoft.EntityFrameworkCore;
using TicketEngine.Domain.Entities;

namespace TicketEngine.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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

            // Composite index for fast seat-map availability queries
            entity.HasIndex(s => new { s.EventId, s.Status });
            entity.HasIndex(s => new { s.EventId, s.RowLabel, s.SeatNumber }).IsUnique();

            // Map RowVersion to PostgreSQL's built-in xmin transaction ID column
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
            entity.HasIndex(b => b.SeatId).IsUnique(); // Hard DB-level guard against double booking
            entity.HasIndex(b => b.IdempotencyKey).IsUnique();
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(i => i.Key);
            entity.Property(i => i.Key).HasMaxLength(128);
        });
    }
}
